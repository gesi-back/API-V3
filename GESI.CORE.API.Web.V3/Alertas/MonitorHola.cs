using GESI.CORE.API.BLL.V3;
using GESI.CORE.API.BLL.V3.CORE;
using Microsoft.Extensions.Options;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GESI.CORE.API.Web.V3.Alertas
{
    /// <summary>Sección "MonitorHola" de appsettings.</summary>
    public sealed class MonitorHolaOptions
    {
        /// <summary>false = no manda nada. Se puede cambiar sin reiniciar la API.</summary>
        public bool Habilitado { get; set; } = true;

        /// <summary>https://gesi-erp-api-status.id-177.workers.dev/hola</summary>
        public string Url { get; set; } = "";

        /// <summary>Dirección pública de ESTA instalación, sin /api. Ej.: https://ricart.grupoesi.com.ar</summary>
        public string BaseUrlPublica { get; set; } = "";

        /// <summary>Opcional. Por defecto el Worker usa la primera parte del host (ricart.grupoesi.com.ar → ricart).</summary>
        public string? Nombre { get; set; }

        /// <summary>Opcional. Vacío = se usa AlertRelay:SharedSecret (el mismo de las alertas). NO va en appsettings.</summary>
        public string? SharedSecret { get; set; }
    }

    /// <summary>
    /// Da de alta esta instancia en el monitor del Worker (POST /hola) y la mantiene al día.
    /// Totalmente aislado: nunca lanza excepciones hacia afuera, no bloquea el arranque ni el apagado,
    /// y si el Worker no está disponible reintenta en segundo plano sin afectar a la API.
    /// Además del ILogger (Visor de eventos), deja registro en los logs de la API con el endpoint "MonitorHola":
    /// fallas y rechazos en logs\errors (como máximo uno cada 6 h), registro exitoso y configuración en logs\info.
    /// </summary>
    public sealed class MonitorHola(
        IHttpClientFactory httpFactory,
        IOptionsMonitor<MonitorHolaOptions> options,
        IConfiguration configuration,
        IServiceScopeFactory scopeFactory,
        ILogger<MonitorHola> log) : BackgroundService
    {
        public const string HttpClientName = "MonitorHola";
        const string EndpointLog = "MonitorHola";

        static readonly TimeSpan EsperaInicial = TimeSpan.FromSeconds(30);
        static readonly TimeSpan Refresco = TimeSpan.FromHours(6);            // con éxito, o rechazos que no se arreglan reintentando
        static readonly TimeSpan RevisarConfig = TimeSpan.FromMinutes(15);    // deshabilitado o sin configurar
        static readonly TimeSpan TimeoutIntento = TimeSpan.FromSeconds(15);
        static readonly TimeSpan AvisoCada = TimeSpan.FromHours(6);           // como máximo una advertencia por período
        static readonly TimeSpan[] Reintentos =
            [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(5),
         TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60)];
        const int MaxRespuesta = 2048;

        static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };

        int fallasSeguidas;
        bool registrada;
        string? ultimoAvisoConfig;
        DateTimeOffset ultimoAviso = DateTimeOffset.MinValue;

        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            try
            {
                if (!await EsperarAsync(EsperaInicial, ct)) return;
                while (!ct.IsCancellationRequested)
                {
                    TimeSpan espera;
                    try
                    {
                        espera = await CicloAsync(ct);
                    }
                    catch (Exception e) when (!ct.IsCancellationRequested)
                    {
                        // No debería pasar (CicloAsync captura todo), pero si pasa, se reintenta más tarde.
                        espera = Fallo($"error inesperado: {e.GetType().Name}: {e.Message}");
                    }
                    if (!await EsperarAsync(ConVariacion(espera), ct)) return;
                }
            }
            catch (Exception e)
            {
                // Último resguardo: nada de este servicio puede llegar a detener la API.
                if (!ct.IsCancellationRequested)
                {
                    log.LogError(e, "MonitorHola se detuvo por un error inesperado. La API sigue funcionando normalmente.");
                    Registrar(tTiposDeError.tError, $"MonitorHola se detuvo por un error inesperado ({e.GetType().Name}: {e.Message}). " +
                                                    "No se vuelve a enviar el hola hasta reiniciar la API; la API sigue funcionando normalmente.");
                }
            }
        }

        /// <returns>Cuánto esperar hasta el próximo intento.</returns>
        async Task<TimeSpan> CicloAsync(CancellationToken ct)
        {
            var o = options.CurrentValue;
            if (!o.Habilitado)
            {
                AvisarConfig("MonitorHola deshabilitado (MonitorHola:Habilitado = false).");
                return RevisarConfig;
            }

            var secreto = string.IsNullOrWhiteSpace(o.SharedSecret) ? configuration["AlertRelay:SharedSecret"] : o.SharedSecret;
            var baseUrl = (o.BaseUrlPublica ?? "").Trim().TrimEnd('/');
            if (!EsHttps(o.Url) || !EsHttps(baseUrl) || string.IsNullOrWhiteSpace(secreto))
            {
                AvisarConfig("MonitorHola sin configurar: falta MonitorHola:Url, MonitorHola:BaseUrlPublica (https) " +
                             "o el SharedSecret. No se envía el hola; la instancia se puede agregar a mano al monitor.");
                return RevisarConfig;
            }
            ultimoAvisoConfig = null;

            // Se serializa una vez: la firma se calcula sobre exactamente estos caracteres.
            var body = JsonSerializer.Serialize(new
            {
                baseUrl,
                nombre = string.IsNullOrWhiteSpace(o.Nombre) ? null : o.Nombre.Trim().ToLowerInvariant(),
                version = Version(),
            }, Json);
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
            var firma = Convert.ToHexStringLower(HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(secreto), Encoding.UTF8.GetBytes($"{timestamp}.{body}")));

            // Tope propio por intento, aunque el HttpClient se haya registrado sin Timeout.
            using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limite.CancelAfter(TimeoutIntento);

            int status;
            string respuesta;
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, o.Url.Trim())
                {
                    Content = new StringContent(body, Encoding.UTF8, "application/json"),
                };
                request.Headers.Add("X-Timestamp", timestamp);
                request.Headers.Add("X-Signature", firma);

                using var response = await httpFactory.CreateClient(HttpClientName)
                    .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limite.Token);
                status = (int)response.StatusCode;
                respuesta = await LeerAsync(response, limite.Token);
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                var motivo = e is OperationCanceledException ? $"sin respuesta en {TimeoutIntento.TotalSeconds:0} s" : e.Message;
                return Fallo($"no se pudo contactar al monitor ({motivo})");
            }

            if (status is 200 or 201)
            {
                if (!registrada || fallasSeguidas > 0)
                {
                    log.LogInformation("MonitorHola: instancia registrada en el monitor (HTTP {Status}) {Respuesta}", status, respuesta);
                    Registrar(tTiposDeError.tInformativo,
                              (fallasSeguidas > 0 ? "MonitorHola: se recuperó y registró la instancia en el monitor" : "MonitorHola: instancia registrada en el monitor") +
                              $" ({baseUrl}) {respuesta}".TrimEnd(), status);
                }
                registrada = true;
                fallasSeguidas = 0;
                ultimoAviso = DateTimeOffset.MinValue;
                return Refresco;
            }

            // 400 datos inválidos, 401 firma o reloj, 403, 404/405 Url mal escrita, 409 nombre/URL ya registrados
            // con otros datos, 507 tope de instancias: reintentar enseguida no lo arregla. Hay que corregir algo.
            if (status is 400 or 401 or 403 or 404 or 405 or 409 or 413 or 507)
            {
                fallasSeguidas = 0;
                if (Toca())
                {
                    log.LogError("MonitorHola: el monitor rechazó el hola (HTTP {Status}) {Respuesta}. " +
                                 "Se vuelve a intentar en {Horas} h.", status, respuesta, Refresco.TotalHours);
                    Registrar(tTiposDeError.tError, $"MonitorHola: el monitor rechazó el hola ({baseUrl}): {respuesta}. " +
                                                    $"Hay que corregir la configuración; se vuelve a intentar en {Refresco.TotalHours:0} h.", status);
                }
                return Refresco;
            }

            // 422 (todavía no ve /api/Health desde internet), 408, 429, 5xx, redirecciones u otros: transitorio.
            return Fallo($"HTTP {status} {respuesta}", status);
        }

        /// <summary>Registra la falla (sin llenar el log) y devuelve la espera hasta el próximo intento.</summary>
        TimeSpan Fallo(string motivo, int status = 0)
        {
            fallasSeguidas++;
            var espera = Reintentos[Math.Min(fallasSeguidas, Reintentos.Length) - 1];
            if (Toca())
            {
                log.LogWarning("MonitorHola: {Motivo}. Se reintenta en segundo plano (próximo intento en {Min} min). " +
                               "No afecta el funcionamiento de la API.", motivo, espera.TotalMinutes);
                Registrar(tTiposDeError.tError, $"MonitorHola: {motivo}. Se reintenta en segundo plano (próximo intento en {espera.TotalMinutes:0} min; " +
                                                "no se vuelve a registrar otra falla por 6 h). No afecta el funcionamiento de la API.",
                          status > 0 ? status : 200);
            }
            else
                log.LogDebug("MonitorHola: {Motivo}. Reintento en {Min} min.", motivo, espera.TotalMinutes);
            return espera;
        }

        bool Toca()
        {
            var ahora = DateTimeOffset.UtcNow;
            if (ahora - ultimoAviso < AvisoCada) return false;
            ultimoAviso = ahora;
            return true;
        }

        void AvisarConfig(string mensaje)
        {
            if (ultimoAvisoConfig == mensaje) return;
            ultimoAvisoConfig = mensaje;
            log.LogInformation("{Mensaje}", mensaje);
            Registrar(tTiposDeError.tInformativo, mensaje);
        }

        /// <summary>
        /// Escribe en los logs de la API (logs\info o logs\errors). ApiLogger es scoped y este servicio vive toda la vida
        /// de la API, por eso se pide en un scope propio. Nunca lanza excepciones.
        /// codigo 200 en un error = sin código HTTP (el logger lo deja vacío).
        /// </summary>
        void Registrar(string tipo, string mensaje, int codigo = 200)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                scope.ServiceProvider.GetRequiredService<IApiLogger>()
                     .LoguearSucesosAPI(mensaje, tipo, "", EndpointLog, 0, 0, codigoErrorInterno: codigo);
            }
            catch (Exception e)
            {
                log.LogDebug(e, "MonitorHola: no se pudo escribir en los logs de la API.");
            }
        }

        static bool EsHttps(string? url) =>
            Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps;

        static string? Version()
        {
            try
            {
                var asm = Assembly.GetEntryAssembly();
                var v = asm?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                        ?? asm?.GetName().Version?.ToString();
                return v is { Length: > 100 } ? v[..100] : v;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Lee como máximo 2 KB de la respuesta (solo para el log).</summary>
        static async Task<string> LeerAsync(HttpResponseMessage response, CancellationToken ct)
        {
            try
            {
                await using var stream = await response.Content.ReadAsStreamAsync(ct);
                var buffer = new byte[MaxRespuesta];
                int total = 0, leidos;
                while (total < buffer.Length && (leidos = await stream.ReadAsync(buffer.AsMemory(total), ct)) > 0)
                    total += leidos;
                return Encoding.UTF8.GetString(buffer, 0, total).ReplaceLineEndings(" ");
            }
            catch (Exception) when (!ct.IsCancellationRequested)
            {
                return "";
            }
        }

        static TimeSpan ConVariacion(TimeSpan t) =>
            TimeSpan.FromMilliseconds(t.TotalMilliseconds * (0.8 + Random.Shared.NextDouble() * 0.4));

        static async Task<bool> EsperarAsync(TimeSpan t, CancellationToken ct)
        {
            try
            {
                await Task.Delay(t, ct);
                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }
    }
}
