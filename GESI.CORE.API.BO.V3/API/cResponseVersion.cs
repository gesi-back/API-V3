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

        /// <summary>
        /// Fecha y hora de compilación de la API instalada
        /// </summary>
        public DateTime fechaCompilacion { get; set; }

        /// <summary>
        /// Versión de .NET con la que corre la API
        /// </summary>
        public string framework { get; set; } = "";
    }
}
