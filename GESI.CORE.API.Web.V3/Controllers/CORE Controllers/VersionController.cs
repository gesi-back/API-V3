using GESI.CORE.API.BO.V3.API;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Reflection;
using System.Runtime.InteropServices;

namespace GESI.CORE.API.Web.V3.Controllers
{
    /// <summary>
    /// Versión de la API instalada
    /// </summary>
    // NUEVO respecto de la V2: la V2 no tenía endpoint de versión.
    // No requiere token ni API Key (solo el encabezado GrupoESI), para que el cliente o el MCP
    // puedan verificar la versión antes de autenticarse.
    [AllowAnonymous]
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class VersionController : ControllerBase
    {
        /// <summary>
        /// Devuelve el número de versión de la API instalada.
        /// La versión se define en el GESI.CORE.API.Web.V3.csproj (etiqueta Version).
        /// </summary>
        [HttpGet]
        public ActionResult<cResponseVersion> GetVersion()
        {
            Assembly ensamblado = typeof(VersionController).Assembly;

            // InformationalVersion puede traer "+hashDelCommit" al final: se deja solo el número
            string version = ensamblado.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                             ?? ensamblado.GetName().Version?.ToString()
                             ?? "";
            int posicionMas = version.IndexOf('+');
            if (posicionMas >= 0)
                version = version.Substring(0, posicionMas);

            cResponseVersion respuesta = new cResponseVersion
            {
                success = true,
                version = version,
                fechaCompilacion = System.IO.File.GetLastWriteTime(ensamblado.Location),
                framework = RuntimeInformation.FrameworkDescription
            };

            return Ok(respuesta);
        }
    }
}
