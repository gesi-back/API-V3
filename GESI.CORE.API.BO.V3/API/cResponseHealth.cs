namespace GESI.CORE.API.BO.V3.API
{
    /// <summary>
    /// Respuesta de los endpoints de estado de la API (api/Health)
    /// </summary>
    public class cResponseHealth : cResponse
    {
        /// <summary>
        /// OK = todo funciona; ERROR = alguna verificación falló
        /// </summary>
        public string estado { get; set; } = "OK";

        /// <summary>
        /// Número de versión de la API instalada
        /// </summary>
        public string version { get; set; } = "";

        /// <summary>
        /// Fecha y hora del servidor en que se generó la respuesta
        /// </summary>
        public DateTime fecha { get; set; }

        /// <summary>
        /// Fecha y hora en que arrancó la API
        /// </summary>
        public DateTime inicio { get; set; }

        /// <summary>
        /// Resultado de cada verificación (solo en api/Health/Dependencias)
        /// </summary>
        public List<cVerificacionHealth>? verificaciones { get; set; }
    }

    /// <summary>
    /// Resultado de una verificación de api/Health/Dependencias
    /// </summary>
    public class cVerificacionHealth
    {
        /// <summary>
        /// Qué se verificó (ej. SqlServer, CarpetaDeLogs)
        /// </summary>
        public string nombre { get; set; } = "";

        /// <summary>
        /// OK o ERROR
        /// </summary>
        public string estado { get; set; } = "OK";

        /// <summary>
        /// Lo que demoró la verificación, en milisegundos
        /// </summary>
        public long duracionMs { get; set; }

        /// <summary>
        /// Descripción del problema cuando falla (sin datos de la instalación; el detalle técnico queda en el log)
        /// </summary>
        public string? mensaje { get; set; }
    }
}
