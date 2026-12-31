using GESI.CORE.API.BLL.V3.CORE;
using GESI.CORE.API.BO.V3.API;
using GESI.CORE.API.BO.V3.ERP.Ventas;
using GESI.ERP.Ventas.V3.BLL.Reportes;

namespace GESI.CORE.API.BLL.V3.ERP.Ventas
{
    public interface IReportesVentasServicio
    {
        cResponseVentasPorProducto GetVentasPorProducto(DateTime? fechaDesde, DateTime? fechaHasta, int proveedorID, int pageNumber, int pageSize);
    }

    /// <summary>
    /// NUEVO respecto de la V2: reportes de ventas.
    /// </summary>
    internal sealed class ReportesVentasServicio(
        IVentaResumenPorProductoManager ventaResumenPorProductoManager,
        IAPIHelper apiHelper,
        IApiSessionManager sesion,
        IApiLogger apiLogger) : ServicioBase(apiHelper, sesion, apiLogger), IReportesVentasServicio
    {
        /// <summary>
        /// Resumen de ventas por producto de la empresa de la sesión entre dos fechas (inclusive).
        /// El Core devuelve la lista completa; se pagina acá.
        /// </summary>
        public cResponseVentasPorProducto GetVentasPorProducto(DateTime? fechaDesde, DateTime? fechaHasta, int proveedorID, int pageNumber, int pageSize)
        {
            if (fechaDesde == null || fechaHasta == null)
                throw new cCodigoNoDetalladoException("Los parametros fechaDesde y fechaHasta son obligatorios");   // → 400

            if (fechaHasta.Value.Date < fechaDesde.Value.Date)
                throw new ArgumentException("La fechaHasta no puede ser menor a la fechaDesde");                    // → 400

            if (proveedorID < 0)
                throw new ArgumentException("El proveedorID no es valido");                                         // → 400

            return Paginar(new cResponseVentasPorProducto(),
                           () => ventaResumenPorProductoManager.GetList((short)Sesion.EmpresaID,
                                                                        fechaDesde.Value.Date,
                                                                        fechaHasta.Value.Date,
                                                                        proveedorID > 0 ? proveedorID : null),
                           pageNumber, pageSize,
                           endpoint: Endpoint.Ventas.Reportes("VentasPorProducto"),
                           nombreLog: "Reportes VentasPorProducto Desde:" + fechaDesde.Value.ToString("yyyy-MM-dd") +
                                      " Hasta:" + fechaHasta.Value.ToString("yyyy-MM-dd") + " ProveedorID:" + proveedorID,
                           mensajeNoEncontrado: "No se encontraron ventas para los parametros seleccionados",
                           asignarItems: (r, items) => r.ventasPorProducto = items);
        }
    }
}
