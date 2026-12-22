using GESI.CORE.API.BLL.V3;
using GESI.CORE.API.BLL.V3.CORE;
using GESI.CORE.API.BLL.V3.ERP.Ventas;
using GESI.CORE.API.BO.V3.API;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace GESI.CORE.API.Web.V3.Controllers
{
    /// <summary>
    /// Descarga de los PDF de comprobantes con el link que devuelve Getpdf
    /// </summary>
    // NUEVO respecto de la V2: la V2 devolvía la URL pública del servidor web de PDFs.
    // Ahora Getpdf devuelve un link a este endpoint, firmado y con vencimiento (ver LinksPDF).
    // No pide token, API Key ni GrupoESI, porque el link se abre desde un navegador: la seguridad la da la firma.
    [AllowAnonymous]
    [ApiController]
    [Route("api/[controller]")]
    public class PdfController(IMovimientosDeClientesServicio MovimientosDeClientesMgr, IApiLogger apiLogger) : ControllerBase
    {
        /// <summary>
        /// Devuelve el PDF de un comprobante. El link lo arma Getpdf y vence a los 60 minutos
        /// (configurable en appsettings.json → Api:VencimientoLinksPDFMinutos; con 0 no vence).
        /// </summary>
        /// <param name="e">Empresa</param>
        /// <param name="a">Nombre del archivo</param>
        /// <param name="v">Vencimiento (segundos Unix; 0 = sin vencimiento)</param>
        /// <param name="f">Firma</param>
        [HttpGet("Descargar")]
        [ApiExplorerSettings(IgnoreApi = true)]   // no se muestra en Swagger: se usa solo con los links de Getpdf
        public async Task<IActionResult> Descargar(int e, string? a, long v, string? f)
        {
            string archivo = a ?? "";

            if (!LinksPDF.NombreDeArchivoValido(archivo))
                return Error(StatusCodes.Status403Forbidden, (int)cCodigosError.cURLNoPermitida,
                             "El link no es válido.", ApiErrors.errNoAutorizado);

            switch (LinksPDF.Validar(e, archivo, v, f ?? ""))
            {
                case LinksPDF.Validacion.FirmaInvalida:
                    return Error(StatusCodes.Status403Forbidden, (int)cCodigosError.cURLNoPermitida,
                                 "El link no es válido.", ApiErrors.errNoAutorizado);

                case LinksPDF.Validacion.Vencido:
                    return Error(StatusCodes.Status410Gone, (int)cCodigosError.cLinkVencido,
                                 "El link venció. Vuelva a pedir el PDF.", ApiErrors.errLinkVencido);
            }

            byte[]? contenido;
            try
            {
                contenido = await MovimientosDeClientesMgr.DescargarPDF(e, archivo);
            }
            catch (Exception ex)
            {
                // El detalle (con el stack trace) queda en errors\detalle con la referencia del request
                HttpContext.Items["ExcepcionAPI"] = ex;
                apiLogger.LoguearSucesosAPI("Pdf Descargar: " + ex.Message, tTiposDeError.tError, "", Request.Path.Value, e, 0,
                                            codigoErrorInterno: (int)cCodigosError.cErrorInternoAplicacion,
                                            parametros: "a=" + archivo);

                return Error(StatusCodes.Status500InternalServerError, (int)cCodigosError.cErrorInternoAplicacion,
                             "No se pudo obtener el PDF. Informe esta referencia a soporte: " + HttpContext.TraceIdentifier,
                             ApiErrors.errInternalServerError);
            }

            if (contenido == null)
                return Error(StatusCodes.Status404NotFound, (int)cCodigosError.cDatosNoEncontrados,
                             "No se encontró el PDF en el servidor.", ApiErrors.errDatosNoEncontrados);

            // inline: el navegador lo muestra en lugar de descargarlo. El nombre admite acentos y ñ (filename*).
            var disposicion = new ContentDispositionHeaderValue("inline");
            disposicion.SetHttpFileName(archivo);
            Response.Headers.ContentDisposition = disposicion.ToString();

            // Datos personales: que no quede guardado en proxies ni en la caché del navegador, ni lo indexen
            Response.Headers.CacheControl = "no-store";
            Response.Headers["X-Robots-Tag"] = "noindex";

            return File(contenido, "application/pdf");
        }

        private ObjectResult Error(int status, int codigo, string mensaje, string error) =>
            StatusCode(status, new cResponse { success = false, error = new cError(codigo, mensaje, error) });
    }
}
