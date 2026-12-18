using GESI.CORE.API.BLL.V3.CORE;
using GESI.CORE.API.BO.V3.API;
using GESI.CORE.API.BO.V3.ERP.Maestros;
using GESI.CORE.V3.BLL;
using GESI.ERP.Core.V3.BLL;
using GESI.ERP.Core.V3.BO;
using System.Diagnostics;

namespace GESI.CORE.API.BLL.V3.ERP.Maestros
{
    public interface IPreciosServicio
    {
        cResponsePrecios GetPrecios(string codigos = "",
                                    int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
                                    int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize,
                                    string fechamodificaciones = "",
                                    string? parametros = "");

        cResponseHistorialDePrecios GetHistorialDePrecios(string? productoID,
                                                          int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
                                                          int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize);
    }

    /// <summary>
    /// Migrado de la V2 (Precios.BLL.PreciosMgr estático con _MiAPISessionMgr estático).
    /// Lo usa ProductosController en GetPrecios y GetHistorialDePrecios.
    /// </summary>
    internal sealed class PreciosServicio(
        IPreciosBLL preciosBLL,
        IHistorialDePreciosBLL historialDePreciosBLL,
        ICanalesDeVentaBLL canalesDeVentaBLL,
        IUtilidadesBLL utilidadesBLL,
        ICostosHistoricosBLL costosHistoricosBLL,
        IAPIHelper apiHelper,
        IApiSessionManager sesion,
        IApiLogger apiLogger) : ServicioBase(apiHelper, sesion, apiLogger), IPreciosServicio
    {
        /// <summary>
        /// Devuelve los precios de los productos pedidos (o de los modificados desde una fecha) en los canales de venta del usuario
        /// </summary>
        public cResponsePrecios GetPrecios(string codigos = "",
                                           int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
                                           int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize,
                                           string fechamodificaciones = "",
                                           string? parametros = "")
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            cResponsePrecios oRespuesta = new cResponsePrecios();

            if (string.IsNullOrEmpty(codigos) && string.IsNullOrEmpty(fechamodificaciones))
                throw new cCodigoNoDetalladoException("No se especifico codigos a buscar");   // → 400

            List<string> lstCodigos = (codigos ?? "").Split(',').ToList();

            pageSize = ApiHelper.DevolverTamanoPaginacion(Sesion.TamanoPagina, pageSize);

            // Igual que la V2: los precios salen solo para los canales de venta habilitados al usuario
            List<int> CanalesDeVenta = canalesDeVentaBLL.GetCanalesDeVentaPorUsuario(Sesion.EmpresaID, Sesion.Usuario) ?? new List<int>();

            try
            {
                if (fechamodificaciones?.Length > 0)
                {
                    // NUEVO respecto de la V2: fecha inválida → 400 (la V2 devolvía 500)
                    DateTime oFecha = DateTime.Parse(fechamodificaciones);

                    List<(string, string)>? lstCodigosModificados = utilidadesBLL.GetRegistrosModificadosDesdeFecha(Sesion.EmpresaID,
                                                                                                                    ((int)LogCambios.tPreciosProductos).ToString(),
                                                                                                                    oFecha) ?? new();

                    // NUEVO respecto de la V2: también los productos con cambios de costo en el log (el cambio de costo
                    // replica en los precios de venta). Si el Core devuelve null se toma como lista vacía (antes daba error 500)
                    lstCodigosModificados.AddRange(utilidadesBLL.GetRegistrosModificadosDesdeFecha(Sesion.EmpresaID,
                                                                                                                    ((int)LogCambios.tCostosProductos).ToString(),
                                                                                                                    oFecha) ?? new());

                    // NUEVO respecto de la V2: el log de costos no siempre registra todos los cambios, así que se suman
                    // los productos con cambios en el historial de costos. Solo devuelve códigos, no importes, por eso
                    // no exige permiso para ver costos
                    List<string> lstCodigosHistorialDeCostos = costosHistoricosBLL.GetProductosConCambios(oFecha) ?? new();

                    // NUEVO respecto de la V2: sin códigos repetidos (un producto puede estar en el log de precios,
                    // en el de costos y en el historial de costos, y salía repetido en la respuesta)
                    lstCodigos = lstCodigosModificados.Select(x => x.Item2)
                                                      .Concat(lstCodigosHistorialDeCostos)
                                                      .Distinct()
                                                      .ToList();

                    if (lstCodigos.Count == 0)
                        throw new cDatosNoEncontradosException("No se encontraron productos modificados desde fecha");
                }

                string codigosAObtenerPrecio = string.Join(",", lstCodigos);

                // Pagina los códigos y trae los precios de esa página
                List<dResultadoConsultaPrecio>? lstPreciosProductos = preciosBLL.GetList(codigosAObtenerPrecio,
                                                                                       CanalesDeVenta.ToArray());
                int totalElementos = 0;
                if (lstPreciosProductos?.Count > 0)
                {
                    totalElementos = lstPreciosProductos.Count;
                    // Igual que la V2: si vienen más filas que el tamaño de página (un producto en varios canales) se recortan
                    //if (lstPreciosProductos.Count > pageSize)
                      //  lstPreciosProductos = lstPreciosProductos.Take(pageSize).ToList();
                    lstPreciosProductos = lstPreciosProductos.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList();

                    if (lstPreciosProductos == null || lstPreciosProductos.Count == 0)
                        throw new cIntervalException(new cPaginacion(totalElementos, (int)Math.Ceiling((double)totalElementos / pageSize), pageNumber, pageSize, pageNumber));

                    oRespuesta.precios = lstPreciosProductos;
                    oRespuesta.paginacion = new cPaginacion(totalElementos, (int)Math.Ceiling((double)totalElementos / pageSize), pageNumber, pageSize, pageNumber);
                    oRespuesta.success = true;
                }
                else
                {
                    // Igual que la V2: sin precios responde success = true, sin lista y con paginaActual = 0
                    oRespuesta.paginacion = new cPaginacion(totalElementos, (int)Math.Ceiling((double)totalElementos / pageSize), pageNumber, pageSize, 0);
                    oRespuesta.success = true;
                }

                LoguearInfo("Success Precios GetList " + (parametros ?? ""), Endpoint.Maestros.Productos("GetPrecios"),
                            stopwatch, lstPreciosProductos?.Count ?? 0, pageNumber, pageSize);

                return oRespuesta;
            }
            catch (cIntervalException oIntervalo)
            {
                oRespuesta.paginacion = oIntervalo._paginacion;                
                oRespuesta.error = new cError((int)cCodigosError.cPaginacionExcedida, "Paginación Excedida", ApiErrors.errPaginacionExcedida);
                return oRespuesta;
            }
            catch (cDatosNoEncontradosException NotFound)
            {
                // Igual que la V2: 200 con success = false y el error adentro
                LoguearInfo("Not Found Precios GetList " + (parametros ?? ""), Endpoint.Maestros.Productos("GetPrecios"), stopwatch, 0, pageNumber, 0);

                oRespuesta.error = new cError((int)cCodigosError.cDatosNoEncontrados, NotFound.Message, ApiErrors.errDatosNoEncontrados);
                return oRespuesta;
            }
        }

        /// <summary>
        /// Devuelve el historial de precios de un producto
        /// </summary>
        public cResponseHistorialDePrecios GetHistorialDePrecios(string? productoID,
                                                                 int pageNumber = (int)pPaginacionValoresPredeterminados.pPageNumber,
                                                                 int pageSize = (int)pPaginacionValoresPredeterminados.pPageSize)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            cResponseHistorialDePrecios oRespuesta = new cResponseHistorialDePrecios();

            if (productoID == null || productoID.Length == 0)
                throw new cCodigoNoDetalladoException("No se especifico un ProductoID");   // → 400

            // NUEVO respecto de la V2: se respeta el tamaño máximo de página de la habilitación
            pageSize = ApiHelper.DevolverTamanoPaginacion(Sesion.TamanoPagina, pageSize);

            List<cHistorialPrecio>? historialPrecios = historialDePreciosBLL.GetList(productoID);

            // Igual que la V2: sin historial → 404
            if (historialPrecios == null || historialPrecios.Count == 0)
            {
                LoguearInfo("Not Found HistorialPrecios GetItem", Endpoint.Maestros.Productos("GetHistorialDePrecios"), stopwatch, 0, pageNumber, 0);
                throw new cDatosNoEncontradosException("No se encontraron Precios Historicos");
            }

            int cantidadElementos = historialPrecios.Count;

            historialPrecios = historialPrecios.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList();

            if (historialPrecios.Count == 0)
            {
                oRespuesta.paginacion = new cPaginacion(cantidadElementos, (int)Math.Ceiling((double)cantidadElementos / pageSize), pageNumber, pageSize, 0);
                oRespuesta.success = true;
                oRespuesta.error = new cError((int)cCodigosError.cPaginacionExcedida, "Paginación Excedida", ApiErrors.errPaginacionExcedida);
                return oRespuesta;
            }

            oRespuesta.historialPrecios = historialPrecios;
            oRespuesta.success = true;
            oRespuesta.paginacion = new cPaginacion(cantidadElementos, (int)Math.Ceiling((double)cantidadElementos / pageSize), pageNumber, pageSize, pageNumber);

            LoguearInfo("Success PreciosHistoricos GetList", Endpoint.Maestros.Productos("GetHistorialDePrecios"),
                        stopwatch, cantidadElementos, pageNumber, pageSize);

            return oRespuesta;
        }
    }
}
