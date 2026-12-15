using GESI.CORE.API.BO.V3.API;
using GESI.ERP.Core.V3.BO;

namespace GESI.CORE.API.BO.V3.ERP.Maestros
{
    /// <summary>
    /// Respuesta con colores
    /// </summary>
    public class cResponseColores : cResponse, IRespuestaPaginada
    {
        /// <summary>
        /// Listado de colores
        /// </summary>
        public List<cColor>? colores { get; set; }

        /// <summary>
        /// Paginacion del resultado
        /// </summary>
        public cPaginacion? paginacion { get; set; }
    }

    /// <summary>
    /// Respuesta con un color
    /// </summary>
    public class cResponseColor : cResponse
    {
        /// <summary>
        /// Objeto de color
        /// </summary>
        public cColor? color { get; set; }

        /// <summary>
        /// Paginacion del resultado
        /// </summary>
        public cPaginacion? paginacion { get; set; }
    }
}
