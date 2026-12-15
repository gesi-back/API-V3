using GESI.CORE.API.BLL.V3;
using GESI.CORE.API.BLL.V3.ERP.Maestros;
using GESI.CORE.API.BO.V3.ERP.Maestros;
using Microsoft.AspNetCore.Mvc;

namespace GESI.CORE.API.Web.V3.Controllers
{
    /// <summary>
    /// Controlador de colores
    /// </summary>
    // NUEVO respecto de la V2: la V2 no tenía endpoint de colores
    [ApiController]
    [Route("api/Maestros/[controller]")]
    [Produces("application/json")]
    public class ColoresController(IColoresServicio colores) : ApiControllerBase
    {
        /// <summary>
        /// Obtiene un listado de colores dentro del ERP
        /// </summary>
        /// <remarks>
        /// Todos los filtros son opcionales; el que no se envía no filtra.
        ///
        /// | Campo | Descripción |
        /// |---|---|
        /// | `ColorID` | Código del color. |
        /// | `Descripcion`, `Comentario` | Nombre y comentario del color. |
        /// | `ProductoID` | Producto asociado al color. |
        /// </remarks>
        /// <param name="expresion">Busca el texto en la descripción y el comentario del color (hasta 40 caracteres)</param>
        /// <param name="productoID">Filtra los colores asociados a un producto (hasta 14 caracteres)</param>
        /// <param name="pageNumber">Número de página, empezando en 1</param>
        /// <param name="pageSize">Cantidad de colores por página</param>
        [HttpGet("GetList")]
        public ActionResult<cResponseColores> GetList(
            string? expresion = null,
            string? productoID = null,
            int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
            int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize)
            => Responder(() => colores.GetList(expresion, productoID, pageNumber, pageSize));

        /// <summary>
        /// Obtiene un color del ERP
        /// </summary>
        /// <param name="colorID">Código de color (obligatorio)</param>
        [HttpGet("GetItem")]
        public ActionResult<cResponseColor> GetItem(int colorID = 0)
            => Responder(() => colores.GetItem(colorID));
    }
}
