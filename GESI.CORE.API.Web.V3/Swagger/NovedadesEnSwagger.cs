using System.Text.RegularExpressions;

namespace GESI.CORE.API.Web.V3.Swagger
{
    /// <summary>
    /// NUEVO respecto de la V2: agrega NOVEDADES.md (raíz del repo, se copia a Documentacion\ al compilar)
    /// al final de la descripción de Swagger, debajo de la guía del programador.
    /// Cada instalación muestra las novedades de su propia versión.
    /// </summary>
    public static class NovedadesEnSwagger
    {
        /// <summary>
        /// Adapta NOVEDADES.md para mostrarlo dentro de la guía:
        /// - el título pasa a ser la sección 12 de la guía y los títulos de fecha quedan un nivel abajo;
        /// - se saca la "Referencia rápida" (encabezados, errores y paginación ya están en la guía);
        /// - los links internos del archivo (#...) quedan como texto en negrita, porque en Swagger no llevan a ningún lado.
        /// </summary>
        public static string Adaptar(string novedades)
        {
            string texto = novedades.Replace("\r\n", "\n");

            int referencia = texto.IndexOf("\n## Referencia rápida", StringComparison.Ordinal);
            if (referencia >= 0)
                texto = texto.Substring(0, referencia);

            texto = texto.TrimEnd();
            if (texto.EndsWith("---"))
                texto = texto.Substring(0, texto.Length - 3).TrimEnd();

            texto = Regex.Replace(texto, @"^# [^\n]*", "### 12. Novedades de la API", RegexOptions.Multiline);
            texto = Regex.Replace(texto, @"^## ", "#### ", RegexOptions.Multiline);
            texto = Regex.Replace(texto, @"\[([^\]]+)\]\(#[^)]*\)", "**$1**");

            return texto;
        }
    }
}
