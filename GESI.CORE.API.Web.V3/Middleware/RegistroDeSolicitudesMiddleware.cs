using GESI.CORE.API.BLL.V3;
using GESI.CORE.API.BLL.V3.CORE;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace GESI.CORE.API.Web.V3.Middleware
{
    /// <summary>
    /// NUEVO respecto de la V2. Es el primer middleware de la API:
    /// - Le asigna a cada solicitud la referencia que vuelve en el encabezado X-Request-ID y va en cada línea del log.
    /// - Al terminar, escribe una línea en logs\requests con método, ruta, status y duración total.
    /// - Si hubo un error (status 500, excepción o un error logueado por un Mgr), escribe en logs\errors\detalle
    ///   la excepción completa (con el stack trace) y el body recibido.
    /// </summary>
    public sealed class RegistroDeSolicitudesMiddleware(RequestDelegate next)
    {
        // Body que se guarda en el detalle de un error. Alcanza para el JSON completo de un comprobante con muchos ítems
        // (ej. un ingreso de stock rechazado); solo se lee cuando hubo un error.
        private const int MaximoBody = 256 * 1024;

        // Lo que no se registra: Swagger, archivos del navegador y api/Health (un monitor lo consulta cada pocos segundos;
        // sus fallas se registran igual en el log de errores, desde HealthController)
        private static readonly string[] RutasSinRegistro = ["/swagger", "/favicon.ico", Controllers.HealthController.Ruta];

        // Contraseñas y claves que puedan venir en el body no quedan en el log
        private static readonly Regex CamposSensibles = new(
            "(\"(?:password|pass|contrase(?:ñ|n)a|clave|apikey|token|refresh_token|secret)\"\\s*:\\s*)\"[^\"]*\"",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly string VersionAPI =
            (typeof(RegistroDeSolicitudesMiddleware).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "").Split('+')[0];

        public async Task InvokeAsync(HttpContext context, IApiLogger apiLogger, IApiSessionManager sesion)
        {
            string requestID = Guid.NewGuid().ToString("N").Substring(0, 12);
            context.TraceIdentifier = requestID;
            context.Response.Headers["X-Request-ID"] = requestID;
            context.Items["CorrelationId"] = requestID;   // lo toma la sesión del ERP (IApiSessionManager.CorrelationId)
            apiLogger.Referencia = requestID;              // el logger es uno por request: todas sus líneas llevan la referencia

            var req = context.Request;
            bool registrar = !HttpMethods.IsOptions(req.Method)
                             && !RutasSinRegistro.Any(r => req.Path.StartsWithSegments(r, StringComparison.OrdinalIgnoreCase));

            // El body se puede leer de nuevo al final solo si se pide ahora (queda en memoria o en un temporal)
            bool guardarBody = registrar && (req.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) ?? false);
            if (guardarBody)
                req.EnableBuffering();

            var reloj = Stopwatch.StartNew();
            Exception? excepcionNoControlada = null;

            try
            {
                await next(context);
            }
            catch (Exception ex)
            {
                excepcionNoControlada = ex;
                throw;
            }
            finally
            {
                reloj.Stop();
                if (registrar)
                    await RegistrarAsync(context, apiLogger, sesion, reloj.ElapsedMilliseconds, excepcionNoControlada, guardarBody);
            }
        }

        private static async Task RegistrarAsync(HttpContext context, IApiLogger apiLogger, IApiSessionManager sesion,
                                                 long milisegundos, Exception? excepcionNoControlada, bool guardarBody)
        {
            try
            {
                var req = context.Request;
                int status = excepcionNoControlada != null ? 500 : context.Response.StatusCode;

                string usuario = sesion.Iniciada ? sesion.Usuario : (context.User.FindFirst("sub")?.Value ?? "");
                int empresaID = sesion.Iniciada ? sesion.EmpresaID : 0;
                int sucursalID = sesion.Iniciada ? sesion.SucursalID : 0;
                string autenticacion = sesion.Iniciada ? sesion.MetodoAutenticacion : "";
                string ip = req.Headers["X-Forwarded-For"].FirstOrDefault() ?? "";
                if (ip == "") ip = context.Connection.RemoteIpAddress?.ToString() ?? "";
                string agente = req.Headers.UserAgent.ToString();
                string ruta = req.Path.Value ?? "";

                // Descripción: método de autenticación y el error que recibió el cliente (lo anota ErrorDevueltoFilter
                // o ERPSessionMiddleware), aunque el status sea 200. Ej: "[Bearer] Error 4025 DATA_NOT_FOUND: ..."
                string errorDevuelto = context.Items[ErrorDevueltoFilter.Clave] as string ?? "";
                string descripcion = (autenticacion != "" ? "[" + autenticacion + "] " : "") + errorDevuelto;

                apiLogger.LoguearSolicitud(req.Method, ruta, req.QueryString.Value ?? "", status, milisegundos,
                                           usuario, empresaID, sucursalID, descripcion, ip, agente);

                // ApiControllerBase deja la excepción que atrapó; si no, puede venir una no controlada
                Exception? excepcion = excepcionNoControlada ?? context.Items["ExcepcionAPI"] as Exception;

                // Los rechazos de autenticación, permisos y límite de solicitudes no son errores a corregir: sin detalle.
                // Sí se guarda un error del Mgr aunque la respuesta sea 200 (ej. un ítem que no se pudo grabar en un Create).
                bool rechazo = status is 401 or 403 or 429;

                if (status >= 500 || excepcion != null || (apiLogger.HuboError && !rechazo))
                {
                    var detalle = new StringBuilder();
                    detalle.AppendLine("Parámetros: " + (req.QueryString.HasValue ? req.QueryString.Value : "(ninguno)"));

                    if (excepcion != null)
                    {
                        detalle.AppendLine("Excepción:");
                        detalle.AppendLine(excepcion.ToString());   // incluye las InnerException y el stack trace
                    }
                    else
                    {
                        detalle.AppendLine("Excepción: (ninguna; el error lo registró el Mgr, ver el log de errores con esta referencia)");
                    }

                    if (guardarBody)
                    {
                        detalle.AppendLine("Body:");
                        detalle.AppendLine(await LeerBodyAsync(req));
                    }

                    string encabezado = req.Method + " " + ruta + " | status " + status + " | " + milisegundos + " ms | " +
                                        usuario + " | Emp " + empresaID + "/" + sucursalID + " | API " + VersionAPI +
                                        " | " + Environment.MachineName;

                    apiLogger.LoguearDetalleError(encabezado, detalle.ToString());
                }
            }
            catch
            {
                // el registro nunca tiene que romper la respuesta
            }
        }

        private static async Task<string> LeerBodyAsync(HttpRequest req)
        {
            try
            {
                req.Body.Position = 0;
                using var lector = new StreamReader(req.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false,
                                                    bufferSize: 4096, leaveOpen: true);
                var buffer = new char[MaximoBody];
                int leidos = await lector.ReadBlockAsync(buffer, 0, MaximoBody);
                string body = new string(buffer, 0, leidos);

                if (leidos == MaximoBody && lector.Peek() >= 0)
                    body += Environment.NewLine + "... (cortado: se guardan los primeros " + (MaximoBody / 1024) + " KB)";

                return body.Length == 0 ? "(vacío)" : CamposSensibles.Replace(body, "$1\"***\"");
            }
            catch (Exception ex)
            {
                return "(no se pudo leer: " + ex.Message + ")";
            }
        }
    }
}
