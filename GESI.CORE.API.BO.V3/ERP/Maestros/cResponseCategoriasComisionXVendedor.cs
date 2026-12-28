using GESI.CORE.API.BO.V3.API;
using GESI.ERP.Core.V3.BO;

namespace GESI.CORE.API.BO.V3.ERP.Maestros
{
    /// <summary>
    /// Respuesta con las categorias de comision por vendedor
    /// </summary>
    public class cResponseCategoriasComisionXVendedor : cResponse, IRespuestaPaginada
    {
        /// <summary>
        /// Listado de categorias de comision por vendedor y canal de venta
        /// </summary>
        public List<cCategoriaComisionXVendedor>? categoriasComisionXVendedor { get; set; }

        /// <summary>
        /// Paginacion del resultado
        /// </summary>
        public cPaginacion? paginacion { get; set; }
    }
}
