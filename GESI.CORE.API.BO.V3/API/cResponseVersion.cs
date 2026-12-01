namespace GESI.CORE.API.BO.V3.API
{
    /// <summary>
    /// Respuesta del endpoint de versión de la API
    /// </summary>
    public class cResponseVersion : cResponse
    {
        /// <summary>
        /// Número de versión de la API (ej. 3.0.0)
        /// </summary>
        public string version { get; set; } = "";

       
    }
}
