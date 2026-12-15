using GESI.CORE.API.BLL.V3;
using GESI.CORE.API.BLL.V3.ERP.Maestros;
using GESI.CORE.API.BO.V3.ERP.Maestros;
using Microsoft.AspNetCore.Mvc;

namespace GESI.CORE.API.Web.V3.Controllers
{
    /// <summary>
    /// Controlador de talles
    /// </summary>
    // NUEVO respecto de la V2: la V2 no tenía endpoint de talles
    [ApiController]
    [Route("api/Maestros/[controller]")]
    [Produces("application/json")]
    public class TallesController(ITallesServicio talles) : ApiControllerBase
    {
        /// <summary>
        /// Obtiene un listado de talles dentro del ERP
        /// </summary>
        /// <remarks>
        /// El filtro es opcional; si no se envía, devuelve todos los talles.
        ///
        /// | Campo | Descripción |
        /// |---|---|
        /// | `TalleID` | Código del talle. |
        /// | `Descripcion`, `Comentario` | Nombre y comentario del talle. |
        /// </remarks>
        /// <param name="expresion">Busca el texto en la descripción y el comentario del talle (hasta 40 caracteres)</param>
        /// <param name="pageNumber">Número de página, empezando en 1</param>
        /// <param name="pageSize">Cantidad de talles por página</param>
        [HttpGet("GetList")]
        public ActionResult<cResponseTalles> GetList(
            string? expresion = null,
            int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
            int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize)
            => Responder(() => talles.GetList(expresion, pageNumber, pageSize));

        /// <summary>
        /// Obtiene un talle del ERP
        /// </summary>
        /// <param name="talleID">Código de talle (obligatorio)</param>
        [HttpGet("GetItem")]
        public ActionResult<cResponseTalle> GetItem(int talleID = 0)
            => Responder(() => talles.GetItem(talleID));
    }
}
