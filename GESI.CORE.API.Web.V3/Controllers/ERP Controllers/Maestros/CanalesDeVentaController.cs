using GESI.CORE.API.BLL.V3;
using GESI.CORE.API.BLL.V3.ERP.Maestros;
using GESI.CORE.API.BO.V3.ERP.Maestros;
using GESI.CORE.V3.BLL;
using GESI.ERP.Core.V3.BLL;
using GESI.ERP.Core.V3.BO;
using Microsoft.AspNetCore.Mvc;

namespace GESI.CORE.API.Web.V3.Controllers
{
    [ApiController]
    [Route("api/Maestros/[controller]")]
    public class CanalesDeVentaController(ICanalesDeVentaServicio canalesDeVenta) : ApiControllerBase
    {

        /// <summary>
        /// Obtiene el listado de canales de venta
        /// </summary>
        /// <param name="pageNumber">Número de página, empezando en 1</param>
        /// <param name="pageSize">Cantidad de canales por página</param>
        [HttpGet("GetList")]
        public ActionResult<cResponseCanalesDeVenta> Get(
        int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
        int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize)
        => Responder(() => canalesDeVenta.GetList(pageNumber, pageSize));

        /// <summary>
        /// Obtiene un canal de venta
        /// </summary>
        /// <param name="canalDeVentaID">Codigo de canal de venta</param>
        [HttpGet("GetItem")]
        public ActionResult<cResponseCanalDeVenta> GetItem(int canalDeVentaID = 0)
            => Responder(() => canalesDeVenta.GetItem(canalDeVentaID));
    }
}
