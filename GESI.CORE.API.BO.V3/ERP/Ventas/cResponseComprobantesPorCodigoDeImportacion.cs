using GESI.CORE.API.BO.V3.API;
using GESI.ERP.Ventas.V3.BO;

namespace GESI.CORE.API.BO.V3.ERP.Ventas
{
    /// <summary>
    /// Respuesta de la consulta de comprobantes por código de importación
    /// </summary>
    public class cResponseComprobantesPorCodigoDeImportacion : cResponse
    {
        /// <summary>
        /// Un resultado por cada código de importación consultado
        /// </summary>
        public List<dComprobantesPorCodigoDeImportacion>? resultados { get; set; }
    }

    /// <summary>
    /// Resultado de un código de importación
    /// </summary>
    public class dComprobantesPorCodigoDeImportacion
    {
        /// <summary>
        /// Código de importación consultado (tal como se envió)
        /// </summary>
        public string? codigoDeImportacion { get; set; }

        /// <summary>
        /// true si hay al menos un comprobante grabado en el ERP con ese código
        /// </summary>
        public bool encontrado { get; set; }

        /// <summary>
        /// Claves de los comprobantes grabados con ese código (vacío si no se encontró)
        /// </summary>
        public List<dClaveComprobanteDeVenta>? comprobantes { get; set; }
    }
}
