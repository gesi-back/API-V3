using GESI.CORE.API.BO.V3.API;
using GESI.ERP.Core.V3.BO;

namespace GESI.CORE.API.BO.V3.ERP.Maestros
{
    /// <summary>
    /// Respuesta con talles
    /// </summary>
    public class cResponseTalles : cResponse, IRespuestaPaginada
    {
        /// <summary>
        /// Listado de talles
        /// </summary>
        public List<cTalle>? talles { get; set; }

        /// <summary>
        /// Paginacion del resultado
        /// </summary>
        public cPaginacion? paginacion { get; set; }
    }

    /// <summary>
    /// Respuesta con un talle
    /// </summary>
    public class cResponseTalle : cResponse
    {
        /// <summary>
        /// Objeto de talle
        /// </summary>
        public cTalle? talle { get; set; }

        /// <summary>
        /// Paginacion del resultado
        /// </summary>
        public cPaginacion? paginacion { get; set; }
    }
}
