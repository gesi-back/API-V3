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
    }
}
