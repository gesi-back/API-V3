using GESI.CORE.API.BLL.V3;
using GESI.CORE.API.BLL.V3.ERP.Maestros;
using GESI.CORE.API.BO.V3.ERP.Maestros;
using Microsoft.AspNetCore.Mvc;

namespace GESI.CORE.API.Web.V3.Controllers
{
    /// <summary>
    /// Controlador de promociones
    /// </summary>
    // NUEVO respecto de la V2: la V2 no tenía endpoint de promociones
    [ApiController]
    [Route("api/Maestros/[controller]")]
    [Produces("application/json")]
    public class PromocionesController(IPromocionesServicio promociones) : ApiControllerBase
    {
        /// <summary>
        /// Obtiene un listado de promociones dentro del ERP
        /// </summary>
        /// <remarks>
        /// Todos los filtros son opcionales; el que no se envía no filtra.
        ///
        /// **Tipo de promoción** (`TipoDePromocion`): cuándo se aplica el descuento en el comprobante de venta.
        ///
        /// | Valor | Significado |
        /// |---|---|
        /// | 1 | Sobre el ítem: el descuento se aplica en el renglón del producto al facturarlo. |
        /// | 2 | Al cerrar el comprobante: el descuento se agrega al final del comprobante de venta como una referencia contable adicional (`ReferenciaContableID`) con el importe del descuento. |
        ///
        /// **Tipo de beneficio** (`TipoDeBeneficio`): a qué unidades se aplica.
        ///
        /// | Valor | Significado |
        /// |---|---|
        /// | 1 | A todas las unidades que participan de la promoción. |
        /// | 2 | Solo a las unidades más baratas. |
        ///
        /// **Campos principales de cada promoción:**
        ///
        /// | Campo | Descripción |
        /// |---|---|
        /// | `PromocionID`, `Descripcion`, `Comentario` | Código, nombre y comentario de la promoción. |
        /// | `TipoDePromocion`, `TipoDeBeneficio` | Ver las tablas de arriba. |
        /// | `VigenteDesde`, `VigenteHasta` | Período de vigencia. |
        /// | `ProductoID`, `RubroID`, `SubrubroID`, `SubSubRubroID`, `FiltroArticulos1ID` a `FiltroArticulos3ID` | Productos que participan de la promoción. `null` = aplica a todos (ej. `RubroID` en `null`: todos los rubros). |
        /// | `CantidadNecesaria` | Cantidad que hay que comprar para acceder a la promoción. |
        /// | `PorcentajeBeneficio`, `PrecioFijo` | Beneficio: porcentaje de descuento o precio fijo. |
        /// | `ReferenciaContableID` | Referencia contable con la que se registra el descuento (promociones de tipo 2). |
        /// | `CanalDeVentaID`, `ZonaID`, `TipoDeClienteID`, `VendedorID`, `AgrupacionID`, `ClienteID`, `SucursalID`, `FormaDePagoID`, `SoloEfectivo` | Condiciones de la venta para que aplique. `null` = aplica a todos (ej. `ZonaID` en `null`: todas las zonas; `ClienteID` en `null`: todos los clientes). |
        ///
        /// En las promociones, un campo de producto o de condición en `null` significa **"para todos"**, no "sin dato".
        /// </remarks>
        /// <param name="descripcion">Filtra por descripción (hasta 40 caracteres)</param>
        /// <param name="tipoDePromocion">Filtra por tipo de promoción: 1 = sobre el ítem, 2 = al cerrar el comprobante (referencia contable adicional con el importe del descuento)</param>
        /// <param name="tipoDeBeneficio">Filtra por tipo de beneficio: 1 = a todas las unidades, 2 = solo a las unidades más baratas</param>
        /// <param name="rubroID">Filtra por rubro</param>
        /// <param name="subrubroID">Filtra por subrubro</param>
        /// <param name="subSubRubroID">Filtra por subsubrubro</param>
        /// <param name="productoID">Filtra por código de producto (hasta 14 caracteres)</param>
        /// <param name="canalDeVentaID">Filtra por canal de venta</param>
        /// <param name="zonaID">Filtra por zona</param>
        /// <param name="tipoDeClienteID">Filtra por tipo de cliente</param>
        /// <param name="vendedorID">Filtra por vendedor</param>
        /// <param name="agrupacionID">Filtra por agrupación</param>
        /// <param name="clienteID">Filtra por cliente</param>
        /// <param name="sucursalID">Filtra por sucursal</param>
        /// <param name="formaDePagoID">Filtra por forma de pago</param>
        /// <param name="soloEfectivo">S = solo las promociones de pago en efectivo, N = solo las que no lo son, vacío = todas</param>
        /// <param name="soloVigentes">S = solo las promociones vigentes</param>
        /// <param name="fechaVigencia">Fecha a la que se evalúa la vigencia, formato AAAA-MM-DD (vacío = hoy)</param>
        /// <param name="pageNumber">Número de página, empezando en 1</param>
        /// <param name="pageSize">Cantidad de promociones por página</param>
        [HttpGet("GetList")]
        public ActionResult<cResponsePromociones> GetList(
            string? descripcion = null,
            int? tipoDePromocion = null,
            int? tipoDeBeneficio = null,
            int? rubroID = null,
            int? subrubroID = null,
            int? subSubRubroID = null,
            string? productoID = null,
            int? canalDeVentaID = null,
            int? zonaID = null,
            int? tipoDeClienteID = null,
            int? vendedorID = null,
            int? agrupacionID = null,
            int? clienteID = null,
            int? sucursalID = null,
            int? formaDePagoID = null,
            string? soloEfectivo = null,
            string soloVigentes = "N",
            DateTime? fechaVigencia = null,
            int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
            int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize)
            => Responder(() => promociones.GetList(descripcion, tipoDePromocion, tipoDeBeneficio,
                                                   rubroID, subrubroID, subSubRubroID, productoID,
                                                   canalDeVentaID, zonaID, tipoDeClienteID, vendedorID,
                                                   agrupacionID, clienteID, sucursalID, formaDePagoID,
                                                   soloEfectivo, soloVigentes, fechaVigencia,
                                                   pageNumber, pageSize));

        /// <summary>
        /// Obtiene una promoción del ERP
        /// </summary>
        /// <remarks>
        /// Devuelve los mismos campos que GetList. `TipoDePromocion`: 1 = sobre el ítem, 2 = al cerrar el comprobante
        /// (referencia contable adicional con el importe del descuento). `TipoDeBeneficio`: 1 = a todas las unidades,
        /// 2 = solo a las unidades más baratas.
        /// </remarks>
        /// <param name="promocionID">Código de promoción (obligatorio)</param>
        [HttpGet("GetItem")]
        public ActionResult<cResponsePromocion> GetItem(int promocionID = 0)
            => Responder(() => promociones.GetItem(promocionID));
    }
}
