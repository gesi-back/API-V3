using GESI.CORE.API.BLL.V3.ERP.Ventas;
using GESI.CORE.API.BO.V3.ERP.Ventas;
using Microsoft.AspNetCore.Mvc;

namespace GESI.CORE.API.Web.V3.Controllers
{
    /// <summary>
    /// NUEVO respecto de la V2: consulta de comprobantes de venta y cobros por código de importación
    /// </summary>
    [ApiController]
    [Route("api/Ventas/Comprobantes/[controller]")]
    [Produces("application/json")]
    public class GetByCodigosDeImportacionController(IMovimientosDeClientesServicio MovimientosDeClientesMgr) : ApiControllerBase
    {
        /// <summary>
        /// Indica qué códigos de importación están grabados en el ERP y en qué comprobante
        /// </summary>
        /// <remarks>
        /// Sirve para conciliar lo enviado (pedidos, cobros u otros comprobantes de venta) con lo grabado en el ERP:
        /// por cada código devuelve `encontrado` y las claves de los comprobantes (comprobanteID, serie, puntoDeVentaID, numero).
        /// Un código con `encontrado = false` no está en el ERP y se puede volver a enviar.
        ///
        /// Hasta 100 códigos por llamada. Se busca en la empresa de la sesión.
        ///
        /// Ejemplo de body:
        ///
        ///     ["PED-000123", "PED-000124", "COB-000045"]
        /// </remarks>
        [HttpPost]
        public ActionResult<cResponseComprobantesPorCodigoDeImportacion> GetByCodigosDeImportacion([FromBody] List<string>? codigos)
            => Responder(() => MovimientosDeClientesMgr.GetByCodigosDeImportacion(codigos));
    }
}
