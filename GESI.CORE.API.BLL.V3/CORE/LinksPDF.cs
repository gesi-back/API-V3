using System.Security.Cryptography;
using System.Text;

namespace GESI.CORE.API.BLL.V3.CORE
{
    /// <summary>
    /// NUEVO respecto de la V2: links firmados y con vencimiento para descargar los PDF de comprobantes.
    ///
    /// La V2 devolvía la URL pública del servidor web de PDFs: cualquiera con el link (o que adivinara el nombre del
    /// archivo) abría el comprobante, sin vencimiento. Ahora Getpdf devuelve un link a la API:
    ///   {urlAPI}/api/Pdf/Descargar?e={empresaID}&amp;a={archivo}&amp;v={vencimiento}&amp;f={firma}
    /// La firma es un HMAC-SHA256 de "e|a|v": sin la clave no se puede armar ni modificar un link.
    /// Cada pedido genera un link nuevo; los anteriores siguen valiendo hasta su propio vencimiento.
    /// Con Api:VencimientoLinksPDFMinutos = 0 los links no vencen (v=0). El 0 también va firmado:
    /// no se puede sacar el vencimiento de un link que lo tiene.
    ///
    /// La clave se deriva de la SigningKey de los JWT (appsettings.json): si se cambia, dejan de valer
    /// todos los links emitidos (y los tokens).
    /// </summary>
    public static class LinksPDF
    {
        public const string RutaDescarga = "/api/Pdf/Descargar";

        private static byte[] clave = [];
        private static int minutosDeVigencia = 60;   // 0 = sin vencimiento
        private static string urlPublica = "";

        /// <summary>Se llama una vez al arrancar la API (Program.cs).</summary>
        public static void Configurar(string signingKey, int minutos, string? urlPublicaAPI)
        {
            // Clave propia para los links, derivada de la SigningKey (no se usa la misma clave para dos cosas)
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(signingKey));
            clave = hmac.ComputeHash(Encoding.UTF8.GetBytes("GESI-API-LinksPDF-v1"));

            // 0 = los links no vencen; un valor negativo vuelve a los 60 minutos por defecto
            minutosDeVigencia = minutos >= 0 ? minutos : 60;
            urlPublica = (urlPublicaAPI ?? "").Trim().TrimEnd('/');
        }

        /// <summary>
        /// Arma el link de descarga. urlAPI es la dirección con la que llegó el pedido (ej. https://servidor/API);
        /// si en appsettings.json está "Api:UrlPublica" (API detrás de un proxy), se usa esa.
        /// </summary>
        public static string ArmarUrl(string urlAPI, int empresaID, string archivo)
        {
            if (clave.Length == 0)
                throw new InvalidOperationException("Los links de PDF no están configurados (LinksPDF.Configurar).");

            // v=0 → sin vencimiento
            long vence = minutosDeVigencia == 0 ? 0 : DateTimeOffset.UtcNow.AddMinutes(minutosDeVigencia).ToUnixTimeSeconds();
            string baseUrl = urlPublica != "" ? urlPublica : urlAPI.TrimEnd('/');

            return baseUrl + RutaDescarga +
                   "?e=" + empresaID +
                   "&a=" + Uri.EscapeDataString(archivo) +
                   "&v=" + vence +
                   "&f=" + Firmar(empresaID, archivo, vence);
        }

        /// <summary>Resultado de validar un link.</summary>
        public enum Validacion { Valido, FirmaInvalida, Vencido }

        public static Validacion Validar(int empresaID, string archivo, long vence, string firma)
        {
            if (clave.Length == 0 || string.IsNullOrEmpty(firma))
                return Validacion.FirmaInvalida;

            byte[] esperada = Encoding.ASCII.GetBytes(Firmar(empresaID, archivo, vence));
            byte[] recibida = Encoding.ASCII.GetBytes(firma);

            // Comparación de tiempo constante: no deja adivinar la firma de a un carácter midiendo la demora
            if (!CryptographicOperations.FixedTimeEquals(esperada, recibida))
                return Validacion.FirmaInvalida;

            // La firma se valida primero: un vencimiento modificado ya da firma inválida.
            // v=0 es un link emitido sin vencimiento (Api:VencimientoLinksPDFMinutos = 0)
            if (vence != 0 && DateTimeOffset.UtcNow.ToUnixTimeSeconds() > vence)
                return Validacion.Vencido;

            return Validacion.Valido;
        }

        /// <summary>
        /// Solo un nombre de archivo .pdf, sin carpetas: el link no puede servir para pedir otro archivo del FTP.
        /// </summary>
        public static bool NombreDeArchivoValido(string? archivo) =>
            !string.IsNullOrWhiteSpace(archivo) &&
            archivo.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) &&
            archivo.IndexOfAny(['/', '\\', ':']) < 0 &&
            !archivo.Contains("..");

        private static string Firmar(int empresaID, string archivo, long vence)
        {
            using var hmac = new HMACSHA256(clave);
            byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(empresaID + "|" + archivo + "|" + vence));

            // Base64 apto para URL (sin + / =)
            return Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
    }
}
