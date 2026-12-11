using GESI.CORE.API.BO.V3.API;
using GESI.ERP.Core.V3.BO;

namespace GESI.CORE.API.BO.V3.ERP.Maestros
{
    /// <summary>
    /// Respuesta con promociones
    /// </summary>
    public class cResponsePromociones : cResponse, IRespuestaPaginada
    {
        /// <summary>
        /// Listado de promociones
        /// </summary>
        public List<cPromocion>? promociones { get; set; }

        /// <summary>
        /// Paginacion del resultado
        /// </summary>
        public cPaginacion? paginacion { get; set; }
    }

    /// <summary>
    /// Respuesta con una promoción
    /// </summary>
    public class cResponsePromocion : cResponse
    {
        /// <summary>
        /// Objeto de promoción
        /// </summary>
        public cPromocion? promocion { get; set; }

        /// <summary>
        /// Paginacion del resultado
        /// </summary>
        public cPaginacion? paginacion { get; set; }
    }
}
