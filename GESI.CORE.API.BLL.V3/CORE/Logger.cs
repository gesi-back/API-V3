using GESI.CORE.API.BO.V3;
using GESI.ERP.Core.V3.BO;
using System;
using System.Collections.Generic;
using System.Text;

namespace GESI.CORE.API.BLL.V3.CORE
{
    /// <summary>
    /// Log de la API. NUEVO respecto de la V2: formato de columnas fijas, un archivo por semana y borrado a los 30 días.
    ///
    /// Archivos (en la carpeta logs de la API; {lunes} es la fecha del lunes de la semana, AAAA-MM-DD):
    ///   requests\logAPI-RequestsSemana{lunes}.txt          una línea por solicitud: método, ruta, status y duración total
    ///   info\logAPI-InfoSemana{lunes}.txt                   líneas informativas de los Mgr
    ///   errors\logAPI-ErrorSemana{lunes}.txt                errores
    ///   errors\timeout\logAPI-TimeoutSemana{lunes}.txt      timeouts
    ///   errors\detalle\logAPI-DetalleSemana{lunes}.txt      detalle de cada solicitud con error: excepción completa y body
    ///   notificaciones\logAPI-NotificacionesSemana{lunes}.txt  cada aviso de error 500 por notificación remota: ENVIADA o FALLO
    ///
    /// Columnas de requests / info / errors / timeout (separadas por " | "):
    ///   fecha y hora | tipo | referencia | usuario | empresa/sucursal | endpoint | código | duración | descripción | parámetros | IP | agente
    /// Para verlos con filtros: Herramientas\VisorDeLogs.html
    /// </summary>
    public interface IApiLogger
    {
        /// <summary>
        /// NUEVO respecto de la V2: referencia del request (encabezado X-Request-ID). La asigna el middleware
        /// RegistroDeSolicitudes al empezar cada request y va en cada línea del log.
        /// </summary>
        string Referencia { get; set; }

        /// <summary>True si durante este request se logueó algún error (lo usa el middleware para guardar el detalle).</summary>
        bool HuboError { get; }

        void LoguearSucesosAPI(string? strDescripcionError,
                               string? strTipo,
                               string? usuario,
                               string? Endpoint,
                               int empresaID,
                               int sucursalID,
                               int codigoErrorInterno = 200,
                               string TiempoEjecucion = "",
                               int cantidadDeElementos = 0,
                               int numeroPagina = 0,
                               string parametros = "",
                               int tamanoPagina = 0,
                               string IPRemoteDesktop = "",
                               string IPPublica = "",
                               string Agent = "");

        /// <summary>NUEVO respecto de la V2: una línea por solicitud con su duración total.</summary>
        void LoguearSolicitud(string metodo, string ruta, string parametros, int status, long milisegundos,
                              string usuario, int empresaID, int sucursalID, string autenticacion, string ip, string agente);

        /// <summary>NUEVO respecto de la V2: bloque con la excepción completa y el body de una solicitud con error.</summary>
        void LoguearDetalleError(string encabezado, string detalle);

        /// <summary>
        /// NUEVO respecto de la V2: una línea por cada intento de notificación remota de error (enviada o fallida),
        /// en notificaciones\logAPI-NotificacionesSemana{lunes}.txt, para revisar si los avisos están saliendo.
        /// </summary>
        /// <param name="resultado">ENVIADA, FALLO o PRUEBA</param>
        void LoguearNotificacionRemota(string resultado, string descripcion, string? usuario, string? endpoint, int empresaID, int codigo = 0);
    }

    internal sealed class ApiLogger : IApiLogger
    {
        private const int MaxIntentos = 3;
        private static readonly object Lock = new();

        // Carpeta de la aplicación (más confiable que GetCurrentDirectory cuando corre en IIS o como servicio)
        private static readonly string CarpetaLogs = Path.Combine(AppContext.BaseDirectory, "logs");

        public string Referencia { get; set; } = "";
        public bool HuboError { get; private set; }

        // NUEVO respecto de la V2: se borran los logs de más de 30 días. La limpieza corre una vez por día,
        // con la primera línea que se loguea ese día (también al arrancar la API).
        private const int DiasDeLogs = 30;
        private static string ultimaLimpieza = "";

        public void LoguearSucesosAPI(string? strDescripcionError,
                                      string? strTipo,
                                      string? usuario,
                                      string? Endpoint,
                                      int empresaID,
                                      int sucursalID,
                                      int codigoErrorInterno = 200,
                                      string TiempoEjecucion = "",
                                      int cantidadDeElementos = 0,
                                      int numeroPagina = 0,
                                      string parametros = "",
                                      int tamanoPagina = 0,
                                      string IPRemoteDesktop = "",
                                      string IPPublica = "",
                                      string Agent = "")
        {
            (string carpeta, string prefijo, string tipo)? destino = strTipo switch
            {
                tTiposDeError.tInformativo => ("info", "logAPI-Info", "INFO"),
                tTiposDeError.tError => ("errors", "logAPI-Error", "ERROR"),
                "T" => (Path.Combine("errors", "timeout"), "logAPI-Timeout", "TIMEOUT"),
                _ => null,
            };
            if (destino is null) return;   // tipo desconocido: igual que antes, no se loguea

            if (strTipo != tTiposDeError.tInformativo)
                HuboError = true;

            // Los Mgr loguean sus errores con el código por defecto (200): se deja vacío para no confundir
            string codigo = strTipo != tTiposDeError.tInformativo && codigoErrorInterno == 200 ? "" : codigoErrorInterno.ToString();

            // La paginación va junto con los parámetros, solo si hay datos
            string paginacion = "";
            if (numeroPagina > 0 || tamanoPagina > 0 || cantidadDeElementos > 0)
                paginacion = $"[pág {numeroPagina} x {tamanoPagina}, {cantidadDeElementos} elementos]";

            string ip = !string.IsNullOrEmpty(IPPublica) ? IPPublica : IPRemoteDesktop;

            EscribirLinea(destino.Value.carpeta, destino.Value.prefijo,
                destino.Value.tipo, usuario, EmpresaSucursal(empresaID, sucursalID), Endpoint, codigo,
                Duracion(TiempoEjecucion), strDescripcionError, Unir(parametros, paginacion), ip, Agent);
        }

        public void LoguearSolicitud(string metodo, string ruta, string parametros, int status, long milisegundos,
                                     string usuario, int empresaID, int sucursalID, string autenticacion, string ip, string agente)
        {
            EscribirLinea("requests", "logAPI-Requests",
                "SOLICITUD", usuario, EmpresaSucursal(empresaID, sucursalID), metodo + " " + ruta, status.ToString(),
                milisegundos + " ms", autenticacion, parametros, ip, agente);
        }

        public void LoguearDetalleError(string encabezado, string detalle)
        {
            string bloque = "===== " + Referencia + " | " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " | " + encabezado +
                            Environment.NewLine + detalle.TrimEnd() + Environment.NewLine + Environment.NewLine;
            Escribir(Path.Combine("errors", "detalle"), "logAPI-Detalle", bloque);
        }

        public void LoguearNotificacionRemota(string resultado, string descripcion, string? usuario, string? endpoint, int empresaID, int codigo = 0)
        {
            EscribirLinea("notificaciones", "logAPI-Notificaciones",
                resultado, usuario, EmpresaSucursal(empresaID, 0), endpoint,
                codigo != 0 ? codigo.ToString() : "", "", descripcion, "", "", "");
        }

        /// <summary>Arma la línea con las columnas fijas y la escribe.</summary>
        private void EscribirLinea(string carpeta, string prefijo, string tipo, string? usuario, string empresaSucursal,
                                   string? endpoint, string codigo, string duracion, string? descripcion,
                                   string? parametros, string? ip, string? agente)
        {
            string[] columnas =
            [
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), tipo, Referencia, usuario?.Trim() ?? "", empresaSucursal,
                endpoint ?? "", codigo, duracion, descripcion ?? "", parametros ?? "", ip ?? "", agente ?? ""
            ];

            Escribir(carpeta, prefijo, string.Join(" | ", columnas.Select(Limpiar)) + Environment.NewLine);
        }

        /// <summary>Escribe en el archivo de la semana, con reintentos si otra instancia lo tiene tomado.</summary>
        private static void Escribir(string carpetaRelativa, string prefijo, string texto)
        {
            var hoy = DateTime.Today;
            var dia = hoy.ToString("yyyy-MM-dd");

            if (ultimaLimpieza != dia)
            {
                ultimaLimpieza = dia;
                _ = Task.Run(BorrarLogsViejos);   // en segundo plano: no demora el request
            }

            // NUEVO respecto de la V2: un archivo por semana, con la fecha del lunes (ej. logAPI-ErrorSemana2026-12-07.txt).
            // El mensual quedaba muy pesado y el diario obligaba a abrir muchos archivos para buscar un error.
            var lunes = hoy.AddDays(-(((int)hoy.DayOfWeek + 6) % 7)).ToString("yyyy-MM-dd");

            var carpeta = Path.Combine(CarpetaLogs, carpetaRelativa);
            var ruta = Path.Combine(carpeta, $"{prefijo}Semana{lunes}.txt");

            for (int intento = 1; intento <= MaxIntentos; intento++)
            {
                try
                {
                    lock (Lock)   // un solo hilo escribe a la vez
                    {
                        Directory.CreateDirectory(carpeta);       // no hace nada si ya existe
                        File.AppendAllText(ruta, texto);
                    }
                    return;
                }
                catch (IOException) when (intento < MaxIntentos)
                {
                    Thread.Sleep(50);   // otro proceso (otra instancia de la API) tiene el archivo
                }
                catch
                {
                    return;   // el log nunca tiene que romper el request
                }
            }
        }

        /// <summary>Una columna no puede tener saltos de línea ni el separador.</summary>
        private static string Limpiar(string valor) =>
            valor.Replace("\r", " ").Replace("\n", " ").Replace("|", "¦").Trim();

        private static string EmpresaSucursal(int empresaID, int sucursalID) =>
            empresaID > 0 ? empresaID + "/" + sucursalID : "";

        private static string Unir(string? a, string b) =>
            string.IsNullOrEmpty(a) ? b : (b == "" ? a : a + " " + b);

        /// <summary>Los Mgr mandan el tiempo como "hh:mm:ss.cc": se pasa a milisegundos, igual que en requests.</summary>
        private static string Duracion(string tiempo)
        {
            if (string.IsNullOrWhiteSpace(tiempo)) return "";
            return TimeSpan.TryParse(tiempo, out var ts) ? (long)ts.TotalMilliseconds + " ms" : tiempo;
        }

        /// <summary>
        /// Borra los archivos logAPI-*.txt (de todas las carpetas) que no se modificaron en los últimos 30 días.
        /// Incluye los mensuales y diarios que quedaron de antes del cambio a un archivo por semana.
        /// Un archivo semanal se borra 30 días después de su última línea (el domingo de esa semana).
        /// </summary>
        private static void BorrarLogsViejos()
        {
            try
            {
                if (!Directory.Exists(CarpetaLogs)) return;

                DateTime limite = DateTime.Now.AddDays(-DiasDeLogs);

                foreach (string archivo in Directory.GetFiles(CarpetaLogs, "logAPI-*.txt", SearchOption.AllDirectories))
                {
                    try
                    {
                        if (File.GetLastWriteTime(archivo) < limite)
                            File.Delete(archivo);
                    }
                    catch
                    {
                        // archivo en uso o sin permisos: se intenta de nuevo al día siguiente
                    }
                }
            }
            catch
            {
                // la limpieza nunca tiene que afectar a la API
            }
        }
    }
}
