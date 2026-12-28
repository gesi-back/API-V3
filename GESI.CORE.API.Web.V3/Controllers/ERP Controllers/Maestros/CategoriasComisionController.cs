using GESI.CORE.API.BLL.V3;
using GESI.CORE.API.BLL.V3.ERP.Maestros;
using GESI.CORE.API.BO.V3.ERP.Maestros;
using Microsoft.AspNetCore.Mvc;

namespace GESI.CORE.API.Web.V3.Controllers
{
    /// <summary>
    /// Controlador de categorias de comision
    /// Documentación: https://docs.google.com/document/d/1a_tZH2rsi8OHt-MgiClgPHHjHaBnimFLW9g2cImfOJk/edit
    /// </summary>
    [ApiController]
    [Route("api/Maestros/[controller]")]
    [Produces("application/json")]
    public class CategoriasComisionController(ICategoriasComisionServicio categoriasComision) : ApiControllerBase
    {
        /// <summary>
        /// Obtiene el listado de categorias de comision
        /// </summary>
        /// <param name="pageNumber">Numero de pagina</param>
        /// <param name="pageSize">Cantidad de elementos por pagina</param>
        [HttpGet("GetList")]
        public ActionResult<cResponseCategoriasComision> GetList(
            int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
            int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize)
            => Responder(() => categoriasComision.GetList(pageNumber, pageSize));

        /// <summary>
        /// Obtiene las categorias de comision de cada vendedor, por canal de venta
        /// </summary>
        /// <remarks>
        /// Devuelve, por cada vendedor y canal de venta, la categoria de comision asignada con su porcentaje
        /// y su importe fijo por unidad. Sin filtros devuelve las de todos los vendedores de la empresa.
        /// </remarks>
        /// <param name="vendedorID">Filtra por vendedor (0 = todos)</param>
        /// <param name="canalDeVentaID">Filtra por canal de venta (0 = todos)</param>
        /// <param name="pageNumber">Numero de pagina</param>
        /// <param name="pageSize">Cantidad de elementos por pagina</param>
        [HttpGet("GetListPorVendedor")]
        public ActionResult<cResponseCategoriasComisionXVendedor> GetListPorVendedor(
            int vendedorID = 0,
            int canalDeVentaID = 0,
            int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
            int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize)
            => Responder(() => categoriasComision.GetListPorVendedor(vendedorID, canalDeVentaID, pageNumber, pageSize));
    }
}
