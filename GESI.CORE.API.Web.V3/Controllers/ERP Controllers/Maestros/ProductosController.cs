using GESI.CORE.API.BLL.V3;
using GESI.CORE.API.BLL.V3.ERP.Maestros;
using GESI.CORE.API.BO.V3.CORE;
using GESI.CORE.API.BO.V3.ERP.Maestros;
using GESI.ERP.Core.V3.BO.Dinamicos;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace GESI.CORE.API.Web.V3.Controllers
{
    [Route("api/Maestros/[controller]")]
    [ApiController]
    public class ProductosController(IProductosServicio productoServicio,
                                     IPreciosServicio PreciosMgr,
                                     IExistenciasServicio ExistenciasMgr) : ApiControllerBase
    {
        /// <summary>
        /// Obtiene el listado de productos
        /// </summary>
        /// <remarks>
        /// Devuelve los productos con sus precios y stock dentro del ERP. Si viene alguna fecha de modificaciones
        /// (fechamodificaciones, fechamodificacionesimagenes o fechamodificacionesprecios) se devuelven solo los productos
        /// modificados desde esa fecha; si no, se aplican los demás filtros.
        ///
        /// | Campo | Descripción |
        /// |---|---|
        /// | `TalleID` | Código del talle del producto (ver api/Maestros/Talles). 0 = sin talle. |
        /// | `ColorID` | Código del color del producto (ver api/Maestros/Colores). 0 = sin color. |
        /// </remarks>
        /// <param name="pageNumber">Número de página, empezando en 1</param>
        /// <param name="pageSize">Cantidad de productos por página</param>
        /// <param name="costos">Define si se incluyen los costos por proveedor</param>
        /// <param name="imagenes">Define si se incluyen las imágenes del producto</param>
        /// <param name="fechamodificaciones">Devuelve los productos con modificaciones en sus datos generales desde esta fecha (AAAA-MM-DD)</param>
        /// <param name="stock">Define si se incluyen las existencias por depósito</param>
        /// <param name="publicaecommerce">S = solo los marcados para ecommerce, N = solo los no marcados, T = todos (por defecto T)</param>
        /// <param name="aplicaciones">Define si se incluyen las aplicaciones de los productos</param>
        /// <param name="fechamodificacionesimagenes">Devuelve los productos con cambios en sus imágenes desde esta fecha (AAAA-MM-DD)</param>
        /// <param name="precios">Define si se incluyen los precios de los canales de venta del usuario</param>
        /// <param name="sucursales">Filtra los productos por sucursal; códigos separados por coma</param>
        /// <param name="almacenes">Filtra el stock por almacén; códigos separados por coma</param>
        /// <param name="fechamodificacionesprecios">Devuelve los productos con cambios en sus precios desde esta fecha (AAAA-MM-DD)</param>
        /// <param name="codigosadicionales">Define si se incluyen los códigos adicionales</param>
        /// <param name="definicionesporalmacen">Define si se incluyen las definiciones por almacén</param>
        /// <param name="insumos">Define si se incluyen los insumos del producto</param>
        /// <param name="impuestos">Define si se incluyen los impuestos internos del producto</param>
        /// <param name="cuentas">Define si se incluyen las cuentas contables del producto</param>
        /// <param name="elementos">Define si se incluyen los elementos del producto</param>
        /// <param name="canalesDeVenta">Limita los precios a estos canales de venta (separados por coma), dentro de los habilitados para el usuario</param>
        /// <param name="subproductos">Define si se incluyen los códigos de los subproductos</param>
        /// <param name="soloproductospadre">Devuelve solamente los productos padre</param>
        /// <param name="rubros">Filtra por rubros; códigos separados por coma</param>
        /// <param name="subrubros">Filtra por subrubros; códigos separados por coma</param>
        /// <param name="subsubrubros">Filtra por subsubrubros; códigos separados por coma</param>
        /// <param name="filtroArticulos1">Filtra por el filtro de artículos 1 (por ejemplo marcas); códigos separados por coma</param>
        /// <param name="filtroArticulos2">Filtra por el filtro de artículos 2 (por ejemplo líneas); códigos separados por coma</param>
        /// <param name="filtroArticulos3">Filtra por el filtro de artículos 3; códigos separados por coma</param>
        /// <param name="ordenarpor">Campo por el que se ordena la lista (vacío = orden predeterminado)</param>
        /// <param name="direccion">Sentido del orden: ASC o DESC (por defecto ASC)</param>
        /// <param name="incluirExistenciasEnCero">Define si se incluyen los depósitos con existencia cero</param>
        /// <param name="incluirExistenciasLotes">Define si se incluye el stock por lote en cada depósito</param>
        /// <param name="incluirSucursalesHabilitadas">Define si se incluyen las sucursales en las que está habilitado el producto</param>
        /// <param name="proveedorID">Filtra por proveedor; códigos separados por coma</param>
        /// <param name="incluirLotesDelProducto">Define si se incluyen los lotes del producto</param>
        /// <param name="codigos">Devuelve solo estos productos; códigos separados por coma</param>
        /// <param name="estado">Filtra por estado del producto (vacío = todos)</param>
        [HttpGet("GetList")]
        public ActionResult<cResponseProductos> Get(int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
                                    int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize,
                                    string costos = "N",
                                    string imagenes = "N",
                                    string fechamodificaciones = "",
                                    string stock = "N",
                                    string publicaecommerce = "T",
                                    string aplicaciones = "N",
                                    string fechamodificacionesimagenes = "",
                                    string precios = "S",
                                    string sucursales = "",
                                    string almacenes = "",
                                    string fechamodificacionesprecios = "",
                                    string codigosadicionales = "N",
                                    string definicionesporalmacen = "N",
                                    string insumos = "N",
                                    string impuestos = "N",
                                    string cuentas = "N",
                                    string elementos = "N",
                                    string canalesDeVenta = "",
                                    string subproductos = "N",
                                    string soloproductospadre = "N",
                                    string rubros = "",
                                    string subrubros = "",
                                    string subsubrubros = "",
                                    string filtroArticulos1 = "",
                                    string filtroArticulos2 = "",
                                    string filtroArticulos3 = "",
                                    string? ordenarpor = null,
                                    string? direccion = "ASC",
                                    string incluirExistenciasEnCero = "N",
                                    string incluirExistenciasLotes = "N",
                                    string incluirSucursalesHabilitadas = "N",
                                    string proveedorID = "",
                                    string incluirLotesDelProducto = "N",
                                    string codigos = "",
                                    string? estado = null)
        => Responder(() => productoServicio.GetList(pageNumber,
                                                                            pageSize,
                                                                            costos,
                                                                            imagenes,
                                                                            fechamodificaciones,
                                                                            stock,
                                                                            publicaecommerce,
                                                                            aplicaciones,
                                                                            fechamodificacionesimagenes,
                                                                            precios, fechamodificacionesprecios: fechamodificacionesprecios, codigosadicionales: codigosadicionales, definicionesporalmacen: definicionesporalmacen,
                                                                            insumos: insumos,
                                                                            impuestos: impuestos, cuentas: cuentas, elementos: elementos, canalesDeVenta: canalesDeVenta, subproductos: subproductos, soloproductospadre: soloproductospadre, rubros: rubros, subrubros: subrubros, subsubrubros: subsubrubros, filtroArticulos1: filtroArticulos1, filtroArticulos2: filtroArticulos2, filtroArticulos3: filtroArticulos3, ordenarPor: ordenarpor, direccion: direccion, incluirExistenciaAlmacenesEnCero: incluirExistenciasEnCero, incluirExistenciasLotes: incluirExistenciasLotes, incluirSucursalesHabilitadas: incluirSucursalesHabilitadas, proveedorID: proveedorID, parametros: this.HttpContext.Request.QueryString.ToString(), incluirLotesDelProducto: incluirLotesDelProducto, codigos: codigos, estado: estado,almacenes:almacenes));

        /// <summary>
        /// Obtiene un listado de productos según una expresión de búsqueda
        /// </summary>
        /// <remarks>
        /// Busca por descripción, descripción reducida, extendida o comentario interno del producto.
        ///
        /// | Campo | Descripción |
        /// |---|---|
        /// | `TalleID` | Código del talle del producto (ver api/Maestros/Talles). 0 = sin talle. |
        /// | `ColorID` | Código del color del producto (ver api/Maestros/Colores). 0 = sin color. |
        /// </remarks>
        /// <param name="expresion">Texto a buscar</param>
        /// <param name="pageNumber">Número de página, empezando en 1</param>
        /// <param name="pageSize">Cantidad de productos por página</param>
        /// <param name="costos">Define si se incluyen los costos por proveedor</param>
        /// <param name="categoriasafiltrar">Filtra por categorías; códigos separados por coma</param>
        /// <param name="imagenes">Define si se incluyen las imágenes de los productos</param>
        /// <param name="stock">Define si se incluyen las existencias por depósito</param>
        /// <param name="publicaecommerce">S = solo los marcados para ecommerce, N = solo los no marcados, T = todos (por defecto T)</param>
        /// <param name="aplicaciones">Define si se incluyen las aplicaciones de los productos</param>
        /// <param name="codigosadicionales">Define si se incluyen los códigos adicionales</param>
        /// <param name="definicionesporalmacen">Define si se incluyen las definiciones por almacén</param>
        /// <param name="insumos">Define si se incluyen los insumos de los productos</param>
        /// <param name="impuestos">Define si se incluyen los impuestos internos del producto</param>
        /// <param name="cuentas">Define si se incluyen las cuentas contables del producto</param>
        /// <param name="elementos">Define si se incluyen los elementos del producto</param>
        /// <param name="soloproductospadre">Busca solamente entre los productos padre</param>
        /// <param name="rubros">Filtra por rubros; códigos separados por coma</param>
        /// <param name="subrubros">Filtra por subrubros; códigos separados por coma</param>
        /// <param name="subsubrubros">Filtra por subsubrubros; códigos separados por coma</param>
        /// <param name="filtroArticulos1">Filtra por el filtro de artículos 1; códigos separados por coma</param>
        /// <param name="filtroArticulos2">Filtra por el filtro de artículos 2; códigos separados por coma</param>
        /// <param name="filtroArticulos3">Filtra por el filtro de artículos 3; códigos separados por coma</param>
        /// <param name="ordenarPor">Campo por el que se ordena la lista (vacío = orden predeterminado)</param>
        /// <param name="direccion">Sentido del orden: ASC o DESC</param>
        /// <param name="estado">Filtra por estado del producto (vacío = todos)</param>
        /// <param name="incluirSucursalesHabilitadas">Define si se incluyen las sucursales en las que está habilitado el producto</param>
        /// <param name="proveedorID">Filtra por proveedor; códigos separados por coma</param>
        /// <param name="incluirLotesDelProducto">Define si se incluyen los lotes del producto</param>
        [HttpGet("GetSearchResults")]
        public ActionResult<cResponseProductos> GetSearchResults(string expresion = "",
                                            int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
                                            int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize,
                                            string costos = "N",
                                            string categoriasafiltrar = "",
                                            string imagenes = "N",
                                            string stock = "N",
                                            string publicaecommerce = "T",
                                            string aplicaciones = "N",
                                            string codigosadicionales = "N",
                                            string definicionesporalmacen = "N",
                                            string insumos = "N",
                                            string impuestos = "N",
                                            string cuentas = "N",
                                            string elementos = "N",
                                            string soloproductospadre = "N",
                                            string rubros = "",
                                            string subrubros = "",
                                            string subsubrubros = "",
                                            string filtroArticulos1 = "",
                                            string filtroArticulos2 = "",
                                            string filtroArticulos3 = "",
                                            string? ordenarPor = null,
                                            string? direccion = null,
                                            string? estado = null,
                                            string? incluirSucursalesHabilitadas = "N",
                                            string proveedorID = "",
                                            string incluirLotesDelProducto = "N")
            => Responder(() => productoServicio.GetSearchResults(expresion,
                                                                                    pageNumber,
                                                                                    pageSize,
                                                                                    costos,
                                                                                    categoriasafiltrar,
                                                                                    imagenes,
                                                                                    stock,
                                                                                    publicaecommerce,
                                                                                    aplicaciones, definicionesporalmacen: definicionesporalmacen,
                                                                                    insumos: insumos,
                                                                                    impuestos: impuestos, cuentas: cuentas, elementos: elementos, soloproductospadre: soloproductospadre, rubros: rubros, subrubros: subrubros, subsubrubros: subsubrubros, filtroArticulos1: filtroArticulos1, filtroArticulos2: filtroArticulos2, filtroArticulos3: filtroArticulos3, ordenarPor: ordenarPor, direccion: direccion, estado: estado, proveedorID: proveedorID, parametros: this.HttpContext.Request.QueryString.ToString(), token: "", incluirLotesDelProducto: incluirLotesDelProducto));

        /// <summary>
        /// Obtiene un producto del ERP
        /// </summary>
        /// <remarks>
        /// Devuelve el producto con sus precios (en los canales de venta del usuario) y su stock.
        ///
        /// | Campo | Descripción |
        /// |---|---|
        /// | `TalleID` | Código del talle del producto (ver api/Maestros/Talles/GetItem). 0 = sin talle. |
        /// | `ColorID` | Código del color del producto (ver api/Maestros/Colores/GetItem). 0 = sin color. |
        /// </remarks>
        /// <param name="productoID">Código de producto (obligatorio). Un solo código, hasta 14 caracteres y sin comas; una descripción o una lista se rechaza con 400</param>
        /// <param name="canalDeVentaID">Código de canal de venta</param>
        /// <param name="costos">Define si se incluyen los costos por proveedor</param>
        /// <param name="imagenes">Define si se incluyen las imágenes del producto</param>
        /// <param name="stock">Define si se incluyen las existencias por depósito</param>
        /// <param name="insumos">Define si se incluyen los insumos del producto</param>
        /// <param name="impuestos">Define si se incluyen los impuestos internos del producto</param>
        /// <param name="cuentas">Define si se incluyen las cuentas contables del producto</param>
        /// <param name="elementos">Define si se incluyen los elementos del producto</param>
        /// <param name="subproductos">Define si se incluyen sus subproductos</param>
        /// <param name="incluirExistenciasEnCero">Define si se incluyen los depósitos con existencia cero</param>
        /// <param name="incluirExistenciasLotes">Define si se incluye la existencia por lote</param>
        /// <param name="incluirSucursalesHabilitadas">Define si se incluyen las sucursales en las que está habilitado el producto</param>
        /// <param name="definicionesporalmacen">Define si se incluyen los parametros por almacen</param>
        [HttpGet("GetItem")]
        public ActionResult<cResponseProducto> GetItem(string productoID = "",
                                    int canalDeVentaID = 0,
                                    string costos = "N",
                                    string imagenes = "N",
                                    string stock = "N",
                                    string insumos = "N",
                                    string impuestos = "N",
                                    string cuentas = "N",
                                    string elementos = "N",
                                    string subproductos = "N",
                                    string incluirExistenciasEnCero = "N",
                                    string incluirExistenciasLotes = "N",
                                    string incluirSucursalesHabilitadas = "N",
                                    string definicionesporalmacen = "N")
            => Responder(() =>  productoServicio.GetItem(productoID,
                                                                            canalDeVentaID,
                                                                            costos,
                                                                            imagenes,
                                                                            stock,
                                                                            insumos: insumos,
                                                                            impuestos: impuestos,
                                                                            cuentas: cuentas,
                                                                            subproductos: subproductos, strIncluirExistenciasEnCero: incluirExistenciasEnCero, incluirExistenciasLotes: incluirExistenciasLotes,definicionesporalmacen:definicionesporalmacen));



        /// <summary>
        /// Obtiene el historial de costos de los productos
        /// </summary>
        /// <remarks>
        /// Requiere permiso sobre costos; sin permiso devuelve 403.
        /// </remarks>
        /// <param name="pageNumber">Número de página, empezando en 1</param>
        /// <param name="pageSize">Cantidad de registros por página</param>
        /// <param name="productoID">Código de producto. Vacío = todos</param>
        /// <param name="fechaDesde">Fecha desde, formato AAAA-MM-DD</param>
        /// <param name="fechaHasta">Fecha hasta, formato AAAA-MM-DD</param>
        [HttpGet("GetHistorialDeCostos")]
        [EnableCors("MyCorsPolicy")]
        [Produces("application/json")]
        public ActionResult<cResponseHistorialCostos> GetHistorialCostos(int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
                                                int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize,
                                                string? productoID = "",
                                                DateTime? fechaDesde = null,
                                                DateTime? fechaHasta = null)
            => Responder(() => productoServicio.HistorialCostosGet(pageNumber, pageSize, productoID));

        /// <summary>
        /// Obtiene los precios de los productos en los canales de venta del usuario
        /// </summary>
        /// <param name="codigos">Codigos de producto separados por coma</param>
        /// <param name="pageNumber">Numero de pagina</param>
        /// <param name="pageSize">Cantidad de elementos por pagina</param>
        /// <param name="fechamodificaciones">Devuelve los productos con precios o costos modificados desde esta fecha (en lugar de codigos). Un cambio de costo se refleja en los precios de venta</param>
        [HttpGet("GetPrecios")]
        public ActionResult<cResponsePrecios> GetPrecios(string codigos = "",
                                                         int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
                                                         int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize,
                                                         string fechamodificaciones = "")
            => Responder(() => PreciosMgr.GetPrecios(codigos, pageNumber, pageSize, fechamodificaciones, parametros: HttpContext.Request.QueryString.ToString()));

        /// <summary>
        /// Obtiene el historial de precios de un producto
        /// </summary>
        /// <param name="pageNumber">Número de página, empezando en 1</param>
        /// <param name="pageSize">Cantidad de registros por página</param>
        /// <param name="productoID">Código de producto</param>
        [HttpGet("GetHistorialDePrecios")]
        public ActionResult<cResponseHistorialDePrecios> GetHistorialPrecios(int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
                                                                             int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize,
                                                                             string? productoID = "")
            => Responder(() => PreciosMgr.GetHistorialDePrecios(productoID, pageNumber, pageSize));

        /// <summary>
        /// Obtiene las existencias de los productos por almacén
        /// </summary>
        /// <param name="codigos">Codigos de producto separados por coma (vacío = todos)</param>
        /// <param name="pageNumber">Numero de pagina</param>
        /// <param name="pageSize">Cantidad de filas por pagina</param>
        /// <param name="fechahasta">Existencias a una fecha</param>
        /// <param name="sucursales">Filtra por sucursales separadas por coma</param>
        /// <param name="almacenes">Filtra por almacenes separados por coma (vacío = los de la habilitación)</param>
        /// <param name="estado">Estado de los productos (solo cuando no vienen codigos)</param>
        /// <param name="incluirProductosSinExistencias">S/N</param>
        /// <param name="incluirExistenciasLotes">S/N</param>
        [HttpGet("GetExistencias")]
        public ActionResult<cResponseExistencias> GetExistencias(string codigos = "",
                                                                 int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
                                                                 int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize,
                                                                 string fechahasta = "",
                                                                 string sucursales = "",
                                                                 string almacenes = "",
                                                                 string? estado = null,
                                                                 string incluirProductosSinExistencias = "N",
                                                                 string incluirExistenciasLotes = "N")
            => Responder(() => ExistenciasMgr.GetList(codigos,
                                                      pageNumber,
                                                      pageSize,
                                                      fechahasta,
                                                      sucursales,
                                                      almacenes,
                                                      estado,
                                                      incluirProductosSinExistencias,
                                                      incluirExistenciasLotes,
                                                      parametros: HttpContext.Request.QueryString.ToString()));

        /// <summary>
        /// Obtiene las existencias de los productos cuyo stock cambió desde una fecha
        /// </summary>
        /// <param name="fechamodificaciones">Fecha desde la que se buscan cambios de stock, formato AAAA-MM-DD (obligatorio)</param>
        /// <param name="pageNumber">Número de página, empezando en 1</param>
        /// <param name="pageSize">Cantidad de productos por página</param>
        /// <param name="almacenes">Filtra por almacén; códigos separados por coma</param>
        /// <param name="sucursales">Filtra por sucursal; códigos separados por coma</param>
        /// <param name="incluirExistenciasLotes">Define si se incluye el stock por lote</param>
        [HttpGet("GetExistenciasConModificacionesDesdeFecha")]
        public ActionResult<cResponseExistencias> GetExistenciasConModificacionesDesdeFecha(string fechamodificaciones = "",
                                                                                            int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
                                                                                            int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize,
                                                                                            string? almacenes = "",
                                                                                            string? sucursales = "",
                                                                                            string? incluirExistenciasLotes = "N")
            => Responder(() => ExistenciasMgr.GetListConModificacionesDesdeFecha(fechamodificaciones,
                                                                                 pageNumber,
                                                                                 pageSize,
                                                                                 almacenes,
                                                                                 sucursales,
                                                                                 parametros: HttpContext.Request.QueryString.ToString(),
                                                                                 incluirExistenciasLotes: incluirExistenciasLotes ?? "N"));

        /// <summary>
        /// Crea productos en el ERP (máximo 10 por llamada).
        /// Igual que la V2: devuelve un resultado por producto; lista vacía o más de 10 → 200 con el error en el único ítem.
        /// </summary>
        [HttpPost("Create")]
        public ActionResult<List<cResponseProductosSave>> Create([FromBody] List<GESI.ERP.Core.V3.BO.cProducto>? lstProductos)
            => ResponderLista(() => productoServicio.Save(lstProductos!, true),
                              error => new cResponseProductosSave(false, "", "", error.message ?? "", "", 0, 0) { error = error });

        /// <summary>
        /// Actualiza los datos de productos en el ERP (máximo 10 por llamada)
        /// </summary>
        [HttpPut("Update")]
        public ActionResult<List<cResponseProductosSave>> Update([FromBody] List<GESI.ERP.Core.V3.BO.cProducto>? lstProductos)
            => ResponderLista(() => productoServicio.Save(lstProductos!, false),
                              error => new cResponseProductosSave(false, "", "", error.message ?? "", "", 0, 0) { error = error });

        /// <summary>
        /// Obtiene las configuraciones de los productos (descripciones de los filtros, etc.)
        /// </summary>
        /// <param name="seccionID">Codigo de seccion</param>
        /// <param name="itemID">Codigo de item</param>
        [HttpGet("Configuraciones/GetList")]
        public ActionResult<cConfiguraciones> GetConfiguraciones(string seccionID = "", string itemID = "")
            => Responder(() => productoServicio.GetConfiguraciones(seccionID, itemID));

        /// <summary>
        /// Actualiza los costos de los productos por proveedor
        /// </summary>
        /// <param name="costos">Costos agrupados por proveedor</param>
        /// <param name="agregarfaltantes">Si el producto no tiene asignado el proveedor, lo agrega</param>
        [HttpPut("Costos/Update")]
        public ActionResult<List<dActualizacionCostoProductoProveedorResponse>> UpdateCostos([FromBody] List<cActualizacionCosto>? costos, bool agregarfaltantes = false)
            => ResponderLista(() => productoServicio.ActualizacionCostosPorProveedor(costos, agregarfaltantes),
                              error => new dActualizacionCostoProductoProveedorResponse { message = error.message });

        /// <summary>
        /// Graba las definiciones de productos por almacén: stock mínimo y máximo, sección y ubicación (máximo 50 por llamada)
        /// </summary>
        /// <remarks>
        /// NUEVO respecto de la V2. Si la definición del producto en el almacén no existe se crea; si existe se reemplazan **todos** sus campos
        /// (un mínimo o máximo que no se envía queda vacío). Para ver las definiciones actuales: GetList o GetItem con `definicionesporalmacen=S`.
        ///
        /// | Campo | Descripción |
        /// |---|---|
        /// | productoID | Código de producto (obligatorio, hasta 14 caracteres) |
        /// | almacenID | Código de almacén (obligatorio) |
        /// | minimoU1 / maximoU1 | Stock mínimo y máximo en la unidad 1. Opcionales; no negativos y el mínimo no puede superar al máximo. Vacío (null) = sin definir |
        /// | minimoU2 / maximoU2 | Ídem en la unidad 2 |
        /// | seccionID | Sección del almacén (opcional, 0 = sin sección). Debe pertenecer al almacén |
        /// | comentarioUbicacion | Ubicación del producto en el almacén (opcional, hasta 40 caracteres) |
        /// | empresaID | No se informa: se toma la empresa de la sesión |
        ///
        /// Si la empresa es la principal para los productos, cada definición se replica en las demás empresas; si el producto, el almacén
        /// o la sección no existen en alguna de ellas, esa definición no se graba en ninguna.
        ///
        /// Requiere permiso de modificación de productos. Se graban las definiciones válidas y se informan los errores de las demás:
        /// la respuesta trae un resultado por definición, con `itemID` (posición en la lista enviada, desde 1), `success` y `message`
        /// (el motivo del rechazo, o las empresas en las que se replicó).
        ///
        /// Ejemplo:
        ///
        ///     [
        ///       { "productoID": "004038", "almacenID": 1, "minimoU1": 10, "maximoU1": 100, "seccionID": 0, "comentarioUbicacion": "Estante A3" },
        ///       { "productoID": "004039", "almacenID": 2, "minimoU1": 5, "maximoU1": 50 }
        ///     ]
        /// </remarks>
        /// <param name="definiciones">Definiciones por almacén a grabar</param>
        [HttpPut("DefinicionesPorAlmacen/Update")]
        public ActionResult<List<dDefinicionXAlmacenResponse>> UpdateDefinicionesPorAlmacen([FromBody] List<GESI.ERP.Core.V3.BO.cDefinicionesXAlmacen>? definiciones)
            => ResponderLista(() => productoServicio.SaveDefinicionesXAlmacen(definiciones),
                              error => new dDefinicionXAlmacenResponse { success = false, message = error.message });


        /// <summary>
        /// Crea productos en el ERP (máximo 10 por llamada).
        /// Igual que la V2: devuelve un resultado por producto; lista vacía o más de 10 → 200 con el error en el único ítem.
        /// </summary>
        [HttpPatch("update-partial")]
        public ActionResult<List<cResponseProductosSave>> UpdatePartial([FromBody] List<GESI.ERP.Core.V3.BO.cProducto>? lstProductos)
            => ResponderLista(() => productoServicio.SavePartial(lstProductos),
                              error => new cResponseProductosSave(false, "", "", error.message ?? "", "", 0, 0) { error = error });

    }
}
