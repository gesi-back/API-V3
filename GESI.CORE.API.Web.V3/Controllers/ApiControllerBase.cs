using GESI.CORE.API.BLL.V3;
using GESI.CORE.API.BLL.V3.CORE;
using GESI.CORE.API.BO.V3.API;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Net;
using System.Runtime.CompilerServices;

namespace GESI.CORE.API.Web.V3.Controllers
{
    public abstract class ApiControllerBase : ControllerBase
    {
        /// <summary>
        /// Ejecuta la acción y, si falla, devuelve el mismo tipo de respuesta con el error cargado.
        /// </summary>
        protected ActionResult<T> Responder<T>(Func<T> accion, [CallerMemberName] string endpoint = "")
            where T : cResponse, new()
        {
            try
            {
                return Ok(accion());
            }
            catch (Exception ex)
            {
                var (status, error) = ArmarError(ex, endpoint);
                return StatusCode((int)status, new T { success = false, error = error });
            }
        }

        /// <summary>Versión async, para servicios que devuelven Task.</summary>
        protected async Task<ActionResult<T>> ResponderAsync<T>(Func<Task<T>> accion, [CallerMemberName] string endpoint = "")
            where T : cResponse, new()
        {
            try
            {
                return Ok(await accion());
            }
            catch (Exception ex)
            {
                var (status, error) = ArmarError(ex, endpoint);
                return StatusCode((int)status, new T { success = false, error = error });
            }
        }

        /// <summary>
        /// Para endpoints que devuelven una lista de resultados por ítem (ej. Create/Update en lote).
        /// Si falla todo el request, devuelve una lista con un único ítem armado por <paramref name="itemDeError"/>.
        /// </summary>
        protected ActionResult<List<TItem>> ResponderLista<TItem>(Func<List<TItem>> accion,
                                                                  Func<cError, TItem> itemDeError,
                                                                  [CallerMemberName] string endpoint = "")
        {
            try
            {
                return Ok(accion());
            }
            catch (Exception ex)
            {
                var (status, error) = ArmarError(ex, endpoint);
                return StatusCode((int)status, new List<TItem> { itemDeError(error) });
            }
        }

        /// <summary>Versión async de ResponderLista, para servicios que devuelven Task (ej. los PDF).</summary>
        protected async Task<ActionResult<List<TItem>>> ResponderListaAsync<TItem>(Func<Task<List<TItem>>> accion,
                                                                               Func<cError, TItem> itemDeError,
                                                                               [CallerMemberName] string endpoint = "")
        {
            try
            {
                return Ok(await accion());
            }
            catch (Exception ex)
            {
                var (status, error) = ArmarError(ex, endpoint);
                return StatusCode((int)status, new List<TItem> { itemDeError(error) });
            }
        }

        /// <summary>
        /// Traduce la excepción a status HTTP + cError y la loguea.
        /// </summary>
        private (HttpStatusCode status, cError error) ArmarError(Exception ex, string endpoint)
        {
            // Las BLL envuelven todo en ApplicationException: el error real está en InnerException
            var real = ex is ApplicationException { InnerException: not null } ? ex.InnerException! : ex;

            // El middleware RegistroDeSolicitudes guarda la excepción completa (con el stack trace) en el detalle del log
            HttpContext.Items["ExcepcionAPI"] = ex;

            var (status, codigo, apiError) = real switch
            {
                _ when EsFaltaDePermisos(ex)
                    => (HttpStatusCode.Forbidden, (int)cCodigosError.cPermisoDenegadoCostos, ApiErrors.errNoAutorizado),
                cCodigoNoDetalladoException
                    => (HttpStatusCode.BadRequest, (int)cCodigosError.cCodigoDetalladoEnLaSolicitud, ApiErrors.errParametroInvalido),
                cFormatoInvalidoException
                    => (HttpStatusCode.BadRequest, (int)cCodigosError.cErrorConversionDato, ApiErrors.errParametroInvalido),
                ArgumentException or FormatException
                    => (HttpStatusCode.BadRequest, (int)cCodigosError.cModeloNoValido, ApiErrors.errJsonInvalido),
                cDatosNoEncontradosException or KeyNotFoundException
                    => (HttpStatusCode.NotFound, (int)cCodigosError.cDatosNoEncontrados, ApiErrors.errDatosNoEncontrados),
                SqlException
                    => (HttpStatusCode.InternalServerError, (int)cCodigosError.cErrorInternoAplicacion, ApiErrors.errInternalServerError),
                _ => (HttpStatusCode.InternalServerError, (int)cCodigosError.cErrorInternoAplicacion, ApiErrors.errInternalServerError),
            };

            var esDesarrollo = HttpContext.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment();
            string requestID = HttpContext.TraceIdentifier;   // lo asigna el middleware de Program.cs (encabezado X-Request-ID)
            var mensaje = real.Message;

            // En el 403 por permisos del Core, el cliente recibe el detalle sin el código interno ("10xxx|No tiene permisos...")
            if (status == HttpStatusCode.Forbidden && real is GESI.CORE.V3.BLL.ErrorDeUsoException errorDeUso)
                mensaje = errorDeUso.Detalle;

            // NUEVO respecto de la V2: en los 500 el cliente recibe la referencia del request para ubicarlo en el log.
            // Fuera de Development no se muestra el error interno (puede traer nombres de bases, tablas o SQL);
            // el detalle completo queda solo en el log, con la misma referencia.
            // Los 400/404/403 no cambian: su mensaje le sirve al cliente para corregir el pedido.
            if (status == HttpStatusCode.InternalServerError)
                mensaje = esDesarrollo
                    ? real.Message + " (Referencia: " + requestID + ")"
                    : "Error interno de la API. Informe esta referencia a soporte: " + requestID;

            var sesion = HttpContext.RequestServices.GetRequiredService<IApiSessionManager>();
            var apiLogger = HttpContext.RequestServices.GetRequiredService<IApiLogger>();

            string usuario = sesion.Iniciada ? sesion.Usuario : "";
            int empresaID = sesion.Iniciada ? sesion.EmpresaID : 0;
            string ruta = Request.Path.Value ?? endpoint;
            string parametros = Request.QueryString.ToString();

            apiLogger.LoguearSucesosAPI(
                $"{endpoint}: {real.Message}", tTiposDeError.tError,   // la referencia la agrega el logger
                usuario, ruta,
                empresaID, sesion.Iniciada ? sesion.SucursalID : 0,
                codigoErrorInterno: codigo,
                parametros: parametros,
                IPRemoteDesktop: HttpContext.Connection.RemoteIpAddress?.ToString() ?? "",
                IPPublica: Request.Headers["X-Forwarded-For"].FirstOrDefault() ?? "",
                Agent: Request.Headers.UserAgent.ToString());

            // Solo los errores 500 (errores internos, no los de datos del cliente) avisan por notificación remota, como la V2.
            // No se espera el envío: la respuesta al cliente no se demora aunque el servidor de notificaciones tarde o esté caído.
            // Igual que la V2: los errores de permisos (mensaje con "10100") no avisan aunque lleguen como error genérico.
            if (status == HttpStatusCode.InternalServerError && !real.Message.Contains("10100"))
            {
                // NUEVO respecto de la V2: se agregan la razón social de la empresa y la URL donde corre la API
                string razonSocial = sesion.RazonSocial;
                string urlAPI = Request.Scheme + "://" + Request.Host + Request.PathBase;

                string titulo = "Error API EmpresaID:" + empresaID + (razonSocial != "" ? " (" + razonSocial + ")" : "") + " Fecha:" + DateTime.Now;
                string mensajeNotificacion = real.Message + " Endpoint:" + ruta + " Parametros: " + parametros + " Usuario: " + usuario +
                                             " Empresa: " + razonSocial + " URL API: " + urlAPI + " Referencia: " + requestID;

                _ = Task.Run(() => EnviarNotificacionRemotaAsync(titulo, mensajeNotificacion, usuario, ruta, empresaID, apiLogger));
            }

            return (status, new cError(codigo, mensaje, apiError));
        }

        /// <summary>
        /// NUEVO respecto de la V2: el Core avisa la falta de permisos (ej. ver el historial de costos) con
        /// AccesoDenegadoException, que es un ApplicationException, o con un ApplicationException cuyo mensaje dice
        /// "permiso". Antes salía como 500 y mandaba la notificación remota; ahora es 403, igual que UnauthorizedAccessException.
        /// Se revisa toda la cadena de InnerException porque el Core puede envolverla más de una vez.
        /// </summary>
        private static bool EsFaltaDePermisos(Exception ex)
        {
            for (Exception? e = ex; e != null; e = e.InnerException)
            {
                if (e is UnauthorizedAccessException or GESI.CORE.V3.BLL.AccesoDenegadoException)
                    return true;

                if (e is ApplicationException && e.Message.Contains("permiso", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Envía el aviso de error al servicio de notificaciones (Url y SharedSecret salen del archivo de secretos).
        /// Recibe el logger ya resuelto porque corre después de que el request terminó: no puede usar HttpContext.
        /// Nunca lanza excepciones: si algo falla, solo queda en el log.
        /// </summary>
        private static async Task EnviarNotificacionRemotaAsync(string titulo, string mensaje,
                                                                string usuario, string endpoint, int empresaID,
                                                                IApiLogger apiLogger)
        {
            string? ruta = null;

            try
            {
                ruta = RutaSecrets.Value;
                string? url = null;
                string? sharedSecret = null;

                // Las claves secretas del Core solo existen en Windows (la API corre en IIS).
                // En otra plataforma quedan vacías y se registra en el log, igual que si faltaran.
                if (OperatingSystem.IsWindows())
                {
                    url = GESI.CORE.V3.SEC.Seguridad.UserSecretGet("Url", ruta);
                    sharedSecret = GESI.CORE.V3.SEC.Seguridad.UserSecretGet("SharedSecret", ruta);
                }

                // PRUEBA (quitar cuando se confirme que los secretos se leen bien): qué claves y valores levantó.
                // El SharedSecret no se escribe completo: largo, primer/último carácter y huella SHA-256 para compararla.
                apiLogger.LoguearNotificacionRemota("PRUEBA",
                    "Claves leídas | Ruta: " + (ruta ?? GESI.CORE.V3.SEC.Seguridad.UserSecretsRutaPorDefecto) +
                    " | Usuario del proceso: " + Environment.UserName +
                    " | Url: " + (string.IsNullOrEmpty(url) ? "(vacía)" : url) +
                    " | SharedSecret: " + DescribirSecreto(sharedSecret),
                    usuario, endpoint, empresaID);

                if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(sharedSecret))
                {
                    // NUEVO respecto de la V2: queda como error (antes era info y se perdía entre las demás líneas)
                    RegistrarFalloDeNotificacion(apiLogger, titulo,
                        "No se encontraron claves secretas. Ruta: " + (ruta ?? GESI.CORE.V3.SEC.Seguridad.UserSecretsRutaPorDefecto) +
                        " | Usuario: " + Environment.UserName +
                        " | Url: " + (string.IsNullOrEmpty(url) ? "NO" : "SI") +
                        " | SharedSecret: " + (string.IsNullOrEmpty(sharedSecret) ? "NO" : "SI"),
                        usuario, endpoint, empresaID);
                    return;
                }

                var respuesta = await GESI.CORE.V3.Utilidades.NotificacionRemota
                       .SendAsync(url, sharedSecret, titulo, mensaje, new Dictionary<string, object?>())
                       .ConfigureAwait(false);
                //ReportoErrroAGrupoESI-2553

                // NUEVO respecto de la V2: si el servicio de notificaciones no devolvió 200, queda como error en el log.
                // Status 0 = no se pudo conectar (timeout, sin red, URL inválida); el motivo viene en Body.
                if (respuesta.StatusCode != 200)
                {
                    string cuerpo = respuesta.Body ?? "";
                    if (cuerpo.Length > 500)
                        cuerpo = cuerpo.Substring(0, 500) + "…";

                    RegistrarFalloDeNotificacion(apiLogger, titulo,
                        "Rechazada por " + url + ": status " + respuesta.StatusCode + (cuerpo != "" ? " | Respuesta: " + cuerpo : ""),
                        usuario, endpoint, empresaID, respuesta.StatusCode);
                    return;
                }

                // Igual que la V2: queda registrado que el aviso salió
                apiLogger.LoguearSucesosAPI("Notificación remota enviada a: " + url,
                    tTiposDeError.tInformativo, usuario, endpoint, empresaID, 0);
                apiLogger.LoguearNotificacionRemota("ENVIADA", titulo + " | Enviada a: " + url, usuario, endpoint, empresaID, 200);
            }
            catch (Exception exw)
            {
                // NUEVO respecto de la V2: queda como error y con los mensajes de las excepciones internas
                // (el envío suele fallar con un HttpRequestException que trae el motivo real adentro)
                string motivo = exw.Message;
                for (Exception? interna = exw.InnerException; interna != null; interna = interna.InnerException)
                    motivo += " -> " + interna.Message;

                RegistrarFalloDeNotificacion(apiLogger, titulo,
                    "Excepción al enviar: " + motivo + " | Ruta secretos: " + (ruta ?? GESI.CORE.V3.SEC.Seguridad.UserSecretsRutaPorDefecto),
                    usuario, endpoint, empresaID);
            }
        }

        /// <summary>
        /// PRUEBA: describe un secreto sin escribirlo. Ej: "largo 32, empieza con 'a', termina con 'z', SHA-256 1A2B3C4D".
        /// La huella son los primeros 8 caracteres hexadecimales del SHA-256 del valor en UTF-8.
        /// </summary>
        private static string DescribirSecreto(string? valor)
        {
            if (string.IsNullOrEmpty(valor))
                return "(vacío)";

            string huella = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(valor))).Substring(0, 8);
            return "largo " + valor.Length + ", empieza con '" + valor[0] + "', termina con '" + valor[^1] + "', SHA-256 " + huella +
                   (valor != valor.Trim() ? " (ATENCIÓN: tiene espacios al principio o al final)" : "");
        }

        /// <summary>
        /// NUEVO respecto de la V2: un aviso que no salió queda en el log de errores y en el de notificaciones,
        /// con el título del aviso para saber de qué error 500 era (el detalle está en el log de errores con la misma referencia).
        /// </summary>
        private static void RegistrarFalloDeNotificacion(IApiLogger apiLogger, string titulo, string motivo,
                                                         string usuario, string endpoint, int empresaID, int codigo = 0)
        {
            apiLogger.LoguearSucesosAPI("Falló la notificación remota: " + motivo, tTiposDeError.tError,
                usuario, endpoint, empresaID, 0, codigoErrorInterno: codigo != 0 ? codigo : 200);
            apiLogger.LoguearNotificacionRemota("FALLO", titulo + " | " + motivo, usuario, endpoint, empresaID, codigo);
        }

        private static readonly Lazy<string?> RutaSecrets = new(() =>
        {
            try
            {
                return new ConfigurationBuilder()
                    .SetBasePath(AppContext.BaseDirectory)
                    .AddJsonFile("appsettings.json", optional: true)
                    .Build()
                    .GetSection("AppSettings")["RutaSecrets"];
            }
            catch
            {
                return null;   // usa la ruta por defecto de UserSecretGet
            }
        });
    }
}
