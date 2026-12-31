using GESI.CORE.API.BO.V3.API;
using GESI.ERP.Ventas.V3.BO.Reportes;

namespace GESI.CORE.API.BO.V3.ERP.Ventas
{
    /// <summary>
    /// NUEVO respecto de la V2: resumen de ventas por producto (api/Ventas/Reportes/VentasPorProducto)
    /// </summary>
    public class cResponseVentasPorProducto : cResponse, IRespuestaPaginada
    {
        /// <summary>
        /// Una fila por producto y proveedor, con lo vendido (facturas y notas de débito), las notas de crédito
        /// y el neto (vendido menos notas de crédito)
        /// </summary>
        public List<cVentaResumenPorProducto>? ventasPorProducto { get; set; }

        /// <summary>
        /// Paginacion del resultado
        /// </summary>
        public cPaginacion? paginacion { get; set; }
    }
}
