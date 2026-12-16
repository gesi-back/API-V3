using GESI.CORE.API.BLL.V3;
using GESI.CORE.API.BLL.V3.ERP.Maestros;
using GESI.CORE.API.BO.V3.ERP.Maestros;
using Microsoft.AspNetCore.Mvc;

namespace GESI.CORE.API.Web.V3.Controllers
{
    /// <summary>
    /// Controlador de proveedores
    /// Documentación: https://docs.google.com/document/d/1a_tZH2rsi8OHt-MgiClgPHHjHaBnimFLW9g2cImfOJk/edit
    /// </summary>
    [ApiController]
    [Route("api/Maestros/[controller]")]
    [Produces("application/json")]
    public class ProveedoresController(IProveedoresServicio ProveedoresMgr) : ApiControllerBase
    {
        /// <summary>
        /// Obtiene un listado de proveedores del ERP
        /// </summary>
        /// <param name="pageNumber">Numero de pagina</param>
        /// <param name="pageSize">Cantidad de elementos por pagina</param>
        [HttpGet("GetList")]
        public ActionResult<cResponseProveedores> GetList(int pageNumber = 1, int pageSize = 10)
            => Responder(() => ProveedoresMgr.GetList(pageNumber, pageSize));

        /// <summary>
        /// Obtiene un proveedor del ERP
        /// </summary>
        /// <param name="proveedorid">Codigo de proveedor</param>
        [HttpGet("GetItem")]
        public ActionResult<cResponseProveedor> GetItem(int proveedorid = 0)
            => Responder(() => ProveedoresMgr.GetItem(proveedorid));

        /// <summary>
        /// Busca proveedores del ERP por una expresion (razon social, numero de documento o codigo de proveedor)
        /// </summary>
        /// <param name="expresion">Texto a buscar (obligatorio)</param>
        /// <param name="buscardatosdecontacto">Define si tambien se busca en los datos de contacto (S/N)</param>
        /// <param name="pageNumber">Numero de pagina</param>
        /// <param name="pageSize">Cantidad de elementos por pagina</param>
        /// <param name="tiposDeProveedor">Permite filtrar la busqueda por tipo de proveedor</param>
        /// <param name="formasDePago">Permite filtrar la busqueda por formas de pago</param>
        /// <param name="condicionesIVA">Permite filtrar la busqueda por condiciones de IVA</param>
        /// <param name="ordenarPor">Define por que campo se ordena el listado</param>
        /// <param name="direccion">Define el tipo de orden del listado</param>
        // NUEVO respecto de la V2: la V2 no tenía búsqueda de proveedores
        [HttpGet("GetSearchResults")]
        public ActionResult<cResponseProveedores> GetSearchResults(string? expresion = null,
                                                                   string buscardatosdecontacto = "N",
                                                                   int pageNumber = 1,
                                                                   int pageSize = 10,
                                                                   string? tiposDeProveedor = null,
                                                                   string? formasDePago = null,
                                                                   string? condicionesIVA = null,
                                                                   string? ordenarPor = null,
                                                                   string? direccion = null)
            => Responder(() => ProveedoresMgr.GetSearchResults(expresion,
                                                               buscardatosdecontacto,
                                                               pageNumber,
                                                               pageSize,
                                                               tiposDeProveedor,
                                                               formasDePago,
                                                               condicionesIVA,
                                                               ordenarPor,
                                                               direccion));

        /// <summary>
        /// Obtiene el listado de saldos de cuenta corriente de cada proveedor
        /// </summary>
        /// <remarks>
        /// Devuelve una fila por proveedor y divisa. Todos los filtros son opcionales; el que no se envía no filtra.
        ///
        /// | Campo | Descripción |
        /// |---|---|
        /// | `ProveedorID`, `RazonSocial`, `Fantasia` | Proveedor. |
        /// | `Domicilio`, `Localidad`, `CP`, `Telefono`, `Email` | Datos de contacto del proveedor. |
        /// | `DivisaID` | Divisa de los importes. `null` = el proveedor no tiene movimientos. |
        /// | `SumaFAC`, `SumaNDB`, `SumaNCR`, `SumaOP` | Totales de facturas, notas de débito, notas de crédito y órdenes de pago. |
        /// | `SaldoProveedor` | NC + OP - FAC - NDB. **Negativo = se le debe al proveedor.** |
        /// | `FechaComprobanteAdeudadoMasViejo` | Fecha del comprobante adeudado más antiguo; solo se informa con `incluirComprobanteMasAntiguo=S`. |
        /// </remarks>
        /// <param name="pageNumber">Número de página, empezando en 1</param>
        /// <param name="pageSize">Cantidad de saldos por página</param>
        /// <param name="proveedores">Filtra por proveedores; códigos separados por coma</param>
        /// <param name="tiposDeProveedorID">Filtra por tipos de proveedor; códigos separados por coma</param>
        /// <param name="fechaHasta">Saldo a esta fecha, formato AAAA-MM-DD (vacío = hoy)</param>
        /// <param name="incluirComprobanteMasAntiguo">Define si se informa la fecha del comprobante adeudado más antiguo</param>
        // NUEVO respecto de la V2: la V2 no tenía saldos de proveedores
        [HttpGet("GetSaldos")]
        public ActionResult<cResponseSaldosProveedores> GetSaldos(int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
                                                                  int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize,
                                                                  string? proveedores = null,
                                                                  string? tiposDeProveedorID = null,
                                                                  string? fechaHasta = null,
                                                                  string incluirComprobanteMasAntiguo = "N")
            => Responder(() => ProveedoresMgr.GetSaldos(pageNumber,
                                                        pageSize,
                                                        proveedores,
                                                        tiposDeProveedorID,
                                                        fechaHasta,
                                                        incluirComprobanteMasAntiguo));
    }
}
