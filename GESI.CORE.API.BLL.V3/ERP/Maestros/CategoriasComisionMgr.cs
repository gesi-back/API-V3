using GESI.CORE.API.BLL.V3.CORE;
using GESI.CORE.API.BO.V3.ERP.Maestros;
using GESI.ERP.Core.V3.BLL;

namespace GESI.CORE.API.BLL.V3.ERP.Maestros
{
    public interface ICategoriasComisionServicio
    {
        cResponseCategoriasComision GetList(int pageNumber, int pageSize);

        cResponseCategoriasComisionXVendedor GetListPorVendedor(int vendedorID, int canalDeVentaID, int pageNumber, int pageSize);
    }

    /// <summary>
    /// Migrado de la V2 (Ventas.BLL.CategoriasComisionMgr estático con _MIAPISessionMgr estático).
    /// La sesión, el BLL del Core y el logger llegan por inyección de dependencias.
    /// </summary>
    internal sealed class CategoriasComisionServicio(
        ICategoriaComisionBLL categoriaComisionBLL,
        IAPIHelper apiHelper,
        IApiSessionManager sesion,
        IApiLogger apiLogger) : ServicioBase(apiHelper, sesion, apiLogger), ICategoriasComisionServicio
    {
        public cResponseCategoriasComision GetList(int pageNumber, int pageSize)
            => Paginar(new cResponseCategoriasComision(),
                       () => categoriaComisionBLL.GetList(),
                       pageNumber, pageSize,
                       endpoint: Endpoint.Maestros.CategoriasComision("GetList"),
                       nombreLog: "Categorias Comision GetList",
                       mensajeNoEncontrado: "No se encontraron categorias de comision",
                       asignarItems: (r, items) => r.categoriasComision = items);

        /// <summary>
        /// NUEVO respecto de la V2: categorias de comision por vendedor y canal de venta.
        /// El Core devuelve todas las de la empresa; los filtros (0 = todos) se aplican acá.
        /// </summary>
        public cResponseCategoriasComisionXVendedor GetListPorVendedor(int vendedorID, int canalDeVentaID, int pageNumber, int pageSize)
            => Paginar(new cResponseCategoriasComisionXVendedor(),
                       () => categoriaComisionBLL.GetListCategoriaComisionXVendedor()?
                                                 .Where(x => (vendedorID == 0 || x.VendedorID == vendedorID) &&
                                                             (canalDeVentaID == 0 || x.CanalDeVentaID == canalDeVentaID))
                                                 .ToList(),
                       pageNumber, pageSize,
                       endpoint: Endpoint.Maestros.CategoriasComision("GetListPorVendedor"),
                       nombreLog: "Categorias Comision GetListPorVendedor VendedorID:" + vendedorID + " CanalDeVentaID:" + canalDeVentaID,
                       mensajeNoEncontrado: "No se encontraron categorias de comision para el vendedor",
                       asignarItems: (r, items) => r.categoriasComisionXVendedor = items);
    }
}
