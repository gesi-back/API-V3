using GESI.CORE.API.BLL.V3;
using GESI.CORE.API.BLL.V3.CORE;
using GESI.CORE.API.BO.V3.API;
using GESI.CORE.V3.BLL;
using GESI.CORE.V3.DAL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Diagnostics;
using System.Reflection;

namespace GESI.CORE.API.Web.V3.Controllers
{
    /// <summary>
    /// Estado de la API, para monitoreo
    /// </summary>
    // NUEVO respecto de la V2: la V2 no tenía endpoints de estado.
    // No piden token, API Key ni el encabezado GrupoESI, para que cualquier monitor (IIS, UptimeRobot, Zabbix, etc.)
    // los pueda consultar. No devuelven datos de la instalación (servidor, base, usuario): el detalle de una falla va al log.
    [AllowAnonymous]
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class HealthController(IConnectionStringProvider conexion, IAPILoginBLL apiLogin, IApiLogger apiLogger) : ControllerBase
    {
        public const string Ruta = "/api/Health";

        // Hora de arranque del proceso (en IIS, la del último reciclado del pool)
        private static readonly DateTime Inicio = Process.GetCurrentProcess().StartTime;

        private static readonly string VersionAPI =
            (typeof(HealthController).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "").Split('+')[0];

        // Tiempo máximo de cada verificación contra SQL Server
        private const int SegundosMaximoSql = 5;

        // El resultado de Dependencias se reutiliza unos segundos: como el endpoint es anónimo,
        // muchas consultas seguidas no se convierten en muchas conexiones a la base
        private static readonly TimeSpan DuracionCache = TimeSpan.FromSeconds(10);
        private static readonly object Bloqueo = new();
        private static cResponseHealth? UltimoResultado;
        private static DateTime FechaUltimoResultado;

        // Último servidor/base informado en el log al conectar bien: se vuelve a loguear solo si cambia,
        // para no llenar el log con una línea por cada consulta de Dependencias
        private static string? UltimoDestinoLogueado;

        /// <summary>
        /// Indica si la API está funcionando (no consulta la base de datos)
        /// </summary>
        /// <remarks>
        /// Responde 200 mientras el sitio esté levantado. Si no responde, o responde otra cosa, la API está caída.
        /// Sirve para el monitoreo frecuente (cada 30 o 60 segundos). Acepta GET y HEAD.
        /// </remarks>
        [HttpGet]
        [HttpHead]
        [ProducesResponseType(typeof(cResponseHealth), StatusCodes.Status200OK)]
        public ActionResult<cResponseHealth> GetHealth()
        {
            Response.Headers.CacheControl = "no-store";

            cResponseHealth respuesta = new cResponseHealth
            {
                success = true,
                estado = "OK",
                version = VersionAPI,
                fecha = DateTime.Now,
                inicio = Inicio
            };

            return Ok(respuesta);
        }

        /// <summary>
        /// Verifica que la API puede usar lo que necesita para trabajar: SQL Server, sus tablas y la carpeta de logs
        /// </summary>
        /// <remarks>
        /// Responde 200 si todas las verificaciones dan OK y 503 si alguna falla; en "verificaciones" está el resultado de cada una.
        /// Cada verificación contra SQL Server espera como máximo 5 segundos.
        /// El resultado se reutiliza durante 10 segundos.
        /// </remarks>
        [HttpGet("Dependencias")]
        [ProducesResponseType(typeof(cResponseHealth), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(cResponseHealth), StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<cResponseHealth>> GetDependencias()
        {
            Response.Headers.CacheControl = "no-store";

            cResponseHealth? respuesta;
            lock (Bloqueo)
            {
                respuesta = DateTime.Now - FechaUltimoResultado < DuracionCache ? UltimoResultado : null;
            }

            if (respuesta == null)
            {
                List<cVerificacionHealth> verificaciones = new List<cVerificacionHealth>();

                cVerificacionHealth sqlServer = await VerificarSqlServer();
                verificaciones.Add(sqlServer);

                // Las tablas de la API se consultan solo si hay conexión; si no, darían el mismo error dos veces
                if (sqlServer.estado == "OK")
                    verificaciones.Add(VerificarTablasDeLaAPI());

                verificaciones.Add(VerificarCarpetaDeLogs());

                bool todoOK = verificaciones.All(v => v.estado == "OK");

                respuesta = new cResponseHealth
                {
                    success = todoOK,
                    estado = todoOK ? "OK" : "ERROR",
                    version = VersionAPI,
                    fecha = DateTime.Now,
                    inicio = Inicio,
                    verificaciones = verificaciones
                };

                lock (Bloqueo)
                {
                    UltimoResultado = respuesta;
                    FechaUltimoResultado = DateTime.Now;
                }
            }

            if (respuesta.success)
                return Ok(respuesta);

            return StatusCode(StatusCodes.Status503ServiceUnavailable, respuesta);
        }

        /// <summary>
        /// Abre una conexión con la misma cadena de conexión que usa el Core y ejecuta SELECT 1.
        /// El servidor y la base van solo al log (nunca a la respuesta, que es anónima).
        /// </summary>
        private async Task<cVerificacionHealth> VerificarSqlServer()
        {
            cVerificacionHealth verificacion = new cVerificacionHealth { nombre = "SqlServer" };
            Stopwatch reloj = Stopwatch.StartNew();
            string destino = "";

            try
            {
                SqlConnectionStringBuilder cadena = new SqlConnectionStringBuilder(conexion.GetConnectionString());
                cadena.ConnectTimeout = SegundosMaximoSql;
                cadena.Pooling = false;   // conexión nueva: así se prueba de verdad el acceso al servidor

                // Lo que dice la cadena de conexión (sirve aunque la conexión falle)
                destino = " Servidor: " + cadena.DataSource + ", base: " + cadena.InitialCatalog + ".";

                using CancellationTokenSource limite = new CancellationTokenSource(TimeSpan.FromSeconds(SegundosMaximoSql * 2));
                await using SqlConnection cnn = new SqlConnection(cadena.ConnectionString);
                await cnn.OpenAsync(limite.Token);

                await using SqlCommand cmd = new SqlCommand("SELECT @@SERVERNAME", cnn);
                cmd.CommandTimeout = SegundosMaximoSql;
                object? nombreServidor = await cmd.ExecuteScalarAsync(limite.Token);

                // Lo que respondió SQL Server: el nombre real de la instancia (resuelve alias, IP, "." o localhost)
                destino += " Instancia que respondió: " + (nombreServidor is DBNull or null ? "(sin nombre)" : nombreServidor) +
                           ", base: " + cnn.Database + ".";

                bool loguear;
                lock (Bloqueo)
                {
                    loguear = destino != UltimoDestinoLogueado;
                    UltimoDestinoLogueado = destino;
                }

                if (loguear)
                    apiLogger.LoguearSucesosAPI("Health SqlServer: conexión OK." + destino,
                                                tTiposDeError.tInformativo, "", Ruta + "/Dependencias", 0, 0);
            }
            catch (Exception ex)
            {
                RegistrarFalla(verificacion, "No se pudo conectar con SQL Server.", ex, destino);
            }

            verificacion.duracionMs = reloj.ElapsedMilliseconds;
            return verificacion;
        }

        /// <summary>
        /// Consulta la tabla de tokens de la API por medio del Core, igual que en cada solicitud con token
        /// (prueba que la base es la correcta y que el usuario de la conexión tiene permiso sobre las tablas de la API)
        /// </summary>
        private cVerificacionHealth VerificarTablasDeLaAPI()
        {
            cVerificacionHealth verificacion = new cVerificacionHealth { nombre = "TablasDeLaAPI" };
            Stopwatch reloj = Stopwatch.StartNew();

            try
            {
                // Token inventado: la consulta no encuentra nada, solo interesa que no falle
                apiLogin.GetItem("health-" + Guid.NewGuid().ToString("N"));
            }
            catch (Exception ex)
            {
                RegistrarFalla(verificacion, "No se pudieron consultar las tablas de la API.", ex);
            }

            verificacion.duracionMs = reloj.ElapsedMilliseconds;
            return verificacion;
        }

        /// <summary>
        /// Crea y borra un archivo en la carpeta de logs (si no se puede escribir, los errores no quedan registrados)
        /// </summary>
        private cVerificacionHealth VerificarCarpetaDeLogs()
        {
            cVerificacionHealth verificacion = new cVerificacionHealth { nombre = "CarpetaDeLogs" };
            Stopwatch reloj = Stopwatch.StartNew();

            try
            {
                string carpeta = Path.Combine(AppContext.BaseDirectory, "logs");
                Directory.CreateDirectory(carpeta);

                string archivo = Path.Combine(carpeta, "health-" + Guid.NewGuid().ToString("N") + ".tmp");
                System.IO.File.WriteAllText(archivo, "ok");
                System.IO.File.Delete(archivo);
            }
            catch (Exception ex)
            {
                // Si la carpeta no se puede escribir, esta línea tampoco se va a grabar; queda igual el 503
                RegistrarFalla(verificacion, "No se puede escribir en la carpeta de logs.", ex);
            }

            verificacion.duracionMs = reloj.ElapsedMilliseconds;
            return verificacion;
        }

        private void RegistrarFalla(cVerificacionHealth verificacion, string mensaje, Exception ex, string detalleLog = "")
        {
            verificacion.estado = "ERROR";
            verificacion.mensaje = mensaje;   // va a la respuesta: sin datos de la instalación

            if (verificacion.nombre == "SqlServer")
            {
                // Tras una falla, la próxima conexión buena se vuelve a loguear con su servidor
                lock (Bloqueo) { UltimoDestinoLogueado = null; }
            }

            apiLogger.LoguearSucesosAPI("Health " + verificacion.nombre + ": " + mensaje + detalleLog + " " + ex.GetType().Name + ": " + ex.Message,
                                        tTiposDeError.tError, "", Ruta + "/Dependencias", 0, 0);
        }
    }
}
