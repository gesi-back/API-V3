using GESI.CORE.API.BLL.V3;
using GESI.CORE.API.BLL.V3.ERP.Ventas;
using GESI.CORE.API.BO.V3.ERP.Ventas;
using Microsoft.AspNetCore.Mvc;

namespace GESI.CORE.API.Web.V3.Controllers
{
    /// <summary>
    /// NUEVO respecto de la V2: reportes de ventas
    /// </summary>
    [ApiController]
    [Route("api/Ventas/Reportes")]
    [Produces("application/json")]
    public class ReportesVentasController(IReportesVentasServicio ReportesVentasMgr) : ApiControllerBase
    {
        /// <summary>
        /// Resumen de ventas por producto entre dos fechas
        /// </summary>
        /// <remarks>
        /// NUEVO respecto de la V2. Devuelve una fila por producto y proveedor con lo vendido en la empresa de la sesión
        /// entre `fechaDesde` y `fechaHasta` (inclusive).
        ///
        /// | Campo | Descripción |
        /// |---|---|
        /// | productoID / proveedorID | Producto y proveedor |
        /// | vendidoU1 / vendidoU2 | Cantidad vendida (facturas y notas de débito) en la unidad 1 y 2 |
        /// | vendidoImporteNeto / vendidoImporteTotal | Importe vendido sin y con impuestos |
        /// | notaCreditoU1 / notaCreditoU2 | Cantidad de las notas de crédito en la unidad 1 y 2 |
        /// | notaCreditoImporteNeto / notaCreditoImporteTotal | Importe de las notas de crédito sin y con impuestos |
        /// | cantidadNetaU1 / cantidadNetaU2 | Cantidad neta: vendido menos notas de crédito |
        /// | importeNetoNeto / importeTotalNeto | Importe neto (sin impuestos) y total, vendido menos notas de crédito |
        ///
        /// Para las ventas con las notas de crédito **descontadas** usá los campos netos; para verlas **aparte**,
        /// los campos `vendido...` y `notaCredito...`.
        ///
        /// Las fechas son obligatorias; si falta alguna, o la fecha hasta es menor a la desde, responde `400`.
        /// </remarks>
        /// <param name="fechaDesde">Fecha desde, formato AAAA-MM-DD (obligatoria)</param>
        /// <param name="fechaHasta">Fecha hasta, formato AAAA-MM-DD (obligatoria)</param>
        /// <param name="proveedorID">Filtra por proveedor. 0 = todos</param>
        /// <param name="pageNumber">Numero de pagina</param>
        /// <param name="pageSize">Cantidad de elementos por pagina</param>
        [HttpGet("VentasPorProducto")]
        public ActionResult<cResponseVentasPorProducto> GetVentasPorProducto(DateTime? fechaDesde = null,
                                                                             DateTime? fechaHasta = null,
                                                                             int proveedorID = 0,
                                                                             int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
                                                                             int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize)
            => Responder(() => ReportesVentasMgr.GetVentasPorProducto(fechaDesde, fechaHasta, proveedorID, pageNumber, pageSize));
    }
}
