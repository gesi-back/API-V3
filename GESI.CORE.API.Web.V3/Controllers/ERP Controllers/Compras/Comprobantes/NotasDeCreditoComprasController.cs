using GESI.CORE.API.BLL.V3;
using GESI.CORE.API.BLL.V3.ERP.Compras;
using GESI.CORE.API.BO.V3.ERP.Compras;
using GESI.CORE.V3.BLL;
using GESI.ERP.Core.V3.BO.Dinamicos;
using Microsoft.AspNetCore.Mvc;

namespace GESI.CORE.API.Web.V3.Controllers
{
    /// <summary>
    /// Controlador de notas de credito de compra.
    /// La clase se llama NotasDeCreditoComprasController para no chocar con el de Ventas; la ruta es la misma de la V2.
    /// </summary>
    [ApiController]
    [Route("api/Compras/Comprobantes/NotasDeCredito")]
    [Produces("application/json")]
    public class NotasDeCreditoComprasController(IMovimientosDeProveedoresServicio MovimientosDeProveedoresMgr) : ApiControllerBase
    {
        /// <summary>
        /// Obtiene un listado de notas de credito de compra
        /// </summary>
        [HttpPost("GetList")]
        public ActionResult<cResponseMovimientoProveedores> GetList([FromBody] dParametrosConsultaComprobantesCompra? parametros,
                                                                    int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
                                                                    int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize)
            => Responder(() => MovimientosDeProveedoresMgr.GetList(parametros,
                                                                   (int)ClaseDeComprobante.Compras_NotaDeCredito,
                                                                   pageNumber,
                                                                   pageSize));

        /// <summary>
        /// Obtiene notas de credito de compra por clave, con su detalle
        /// </summary>
        [HttpPost("GetItem")]
        public ActionResult<cResponseMovimientoProveedores> GetItem([FromBody] List<dClavesComprobante>? claves,
                                                                    string incluirDetalle = "N",
                                                                    string incluirRelacionesItems = "N",
                                                                    string incluirPagosProveedores = "N",
                                                                    string incluirMediosDePago = "N",
                                                                    string incluirDetalleDeImpuestos = "N",
                                                                    int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
                                                                    int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize,
                                                                    string incluirVencimientos = "N")
            => Responder(() => MovimientosDeProveedoresMgr.GetItem(claves,
                                                                   (int)ClaseDeComprobante.Compras_NotaDeCredito,
                                                                   incluirDetalle.Equals("S"),
                                                                   incluirRelacionesItems.Equals("S"),
                                                                   incluirPagosProveedores.Equals("S"),
                                                                   incluirMediosDePago.Equals("S"),
                                                                   incluirVencimientos.Equals("S"),
                                                                   incluirDetalleDeImpuestos.Equals("S"),
                                                                   pageNumber,
                                                                   pageSize));
    }
}
