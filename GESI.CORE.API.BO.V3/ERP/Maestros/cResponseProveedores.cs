using GESI.CORE.API.BO.V3.API;
using GESI.ERP.Core.V3.BO;

namespace GESI.CORE.API.BO.V3.ERP.Maestros
{
    /// <summary>
    /// Respuesta con proveedores
    /// </summary>
    public class cResponseProveedores : cResponse, IRespuestaPaginada
    {
        /// <summary>
        /// Listado de proveedores
        /// </summary>
        public List<cProveedor>? proveedores { get; set; }

        /// <summary>
        /// Paginacion del resultado
        /// </summary>
        public cPaginacion? paginacion { get; set; }
    }

    /// <summary>
    /// Respuesta con un proveedor
    /// </summary>
    public class cResponseProveedor : cResponse
    {
        /// <summary>
        /// Objeto de proveedor
        /// </summary>
        public cProveedor? proveedor { get; set; }

        /// <summary>
        /// Paginacion del resultado
        /// </summary>
        public cPaginacion? paginacion { get; set; }
    }

    /// <summary>
    /// Respuesta con los saldos de proveedores (NUEVO respecto de la V2)
    /// </summary>
    public class cResponseSaldosProveedores : cResponse, IRespuestaPaginada
    {
        /// <summary>
        /// Saldos por proveedor y divisa
        /// </summary>
        public List<GESI.ERP.Compras.V3.BO.Dinamicos.dSaldoProveedor>? saldos { get; set; }

        /// <summary>
        /// Paginacion del resultado
        /// </summary>
        public cPaginacion? paginacion { get; set; }
    }
}
