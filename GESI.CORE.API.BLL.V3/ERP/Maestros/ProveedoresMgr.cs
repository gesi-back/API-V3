using GESI.CORE.API.BLL.V3.CORE;
using GESI.CORE.API.BO.V3.API;
using GESI.CORE.API.BO.V3.ERP.Maestros;
using GESI.ERP.Core.V3.BLL;
using GESI.ERP.Core.V3.BO;
using GESI.ERP.Compras.V3.BLL;
using System.Diagnostics;

namespace GESI.CORE.API.BLL.V3.ERP.Maestros
{
    public interface IProveedoresServicio
    {
        cResponseProveedores GetList(int pageNumber, int pageSize);
        cResponseProveedor GetItem(int proveedorID);

        cResponseProveedores GetSearchResults(string? expresion, string buscarDatosContacto, int pageNumber, int pageSize,
                                              string? tiposDeProveedor, string? formasDePago, string? condicionesIVA,
                                              string? ordenarPor, string? direccion);

        cResponseSaldosProveedores GetSaldos(int pageNumber, int pageSize, string? proveedores, string? tiposDeProveedorID,
                                             string? fechaHasta, string incluirComprobanteMasAntiguo);
    }

    /// <summary>
    /// Migrado de la V2 (Compras.BLL.ProveedoresMgr estático con _MIAPISessionMgr estático).
    /// Mantiene los mismos pasos que la V2; la sesión, el BLL del Core y el logger llegan por inyección de dependencias.
    /// </summary>
    internal sealed class ProveedoresServicio(
        IProveedoresBLL proveedoresBLL,
        ICuentasCorrientesProveedoresBLL cuentasCorrientesProveedoresBLL,
        IAPIHelper apiHelper,
        IApiSessionManager sesion,
        IApiLogger apiLogger) : ServicioBase(apiHelper, sesion, apiLogger), IProveedoresServicio
    {
        /// <summary>
        /// Devuelve una lista de proveedores
        /// </summary>
        public cResponseProveedores GetList(int pageNumber, int pageSize)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            cResponseProveedores oRespuesta = new cResponseProveedores();

            pageSize = ApiHelper.DevolverTamanoPaginacion(Sesion.TamanoPagina, pageSize);

            try
            {
                List<cProveedor>? lstProveedores = proveedoresBLL.GetList();

                if (lstProveedores == null || lstProveedores.Count == 0)
                    throw new cDatosNoEncontradosException("No se encontraron proveedores");

                int cantidadElementos = lstProveedores.Count;

                lstProveedores = lstProveedores.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList();

                if (lstProveedores.Count == 0)
                    throw new cIntervalException(new cPaginacion(cantidadElementos, (int)Math.Ceiling((double)cantidadElementos / pageSize), pageNumber, pageSize, 0));

                oRespuesta.success = true;
                oRespuesta.proveedores = lstProveedores;
                oRespuesta.paginacion = new cPaginacion(cantidadElementos, (int)Math.Ceiling((double)cantidadElementos / pageSize), pageNumber, pageSize, pageNumber);

                // NUEVO respecto de la V2: la V2 no dejaba log informativo en proveedores
                LoguearInfo("Success Proveedores GetList", Endpoint.Maestros.Proveedores("GetList"), stopwatch, cantidadElementos, pageNumber, pageSize);

                return oRespuesta;
            }
            catch (cIntervalException oIntervalo)
            {
                oRespuesta.paginacion = oIntervalo._paginacion;
                oRespuesta.success = true;
                oRespuesta.error = new cError((int)cCodigosError.cPaginacionExcedida, "Paginación Excedida", ApiErrors.errPaginacionExcedida);

                return oRespuesta;
            }
            catch (cDatosNoEncontradosException mensaje)
            {
                // NUEVO respecto de la V2: igual que el resto de los maestros, "sin datos" vuelve 200 con el error adentro
                LoguearInfo("Not Found Proveedores GetList", Endpoint.Maestros.Proveedores("GetList"), stopwatch, 0, pageNumber, pageSize);

                oRespuesta.error = new cError((int)cCodigosError.cDatosNoEncontrados, mensaje.Message, ApiErrors.errDatosNoEncontrados);
                oRespuesta.success = true;

                return oRespuesta;
            }
        }

        /// <summary>
        /// Devuelve un proveedor
        /// </summary>
        public cResponseProveedor GetItem(int proveedorID)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();

            if (proveedorID == 0)
                throw new cCodigoNoDetalladoException("No se detalló el proveedorID");   // → 400

            cProveedor? oProveedor = proveedoresBLL.GetItem(proveedorID);

            // NUEVO respecto de la V2: no encontrado devuelve 404 (la V2 devolvía 400)
            if (oProveedor == null)
                throw new cDatosNoEncontradosException("No se encontró el proveedor " + proveedorID);   // → 404

            cResponseProveedor oRespuesta = new cResponseProveedor();
            oRespuesta.proveedor = oProveedor;
            oRespuesta.success = true;
            oRespuesta.paginacion = new cPaginacion(1, 1, 1, 1, 1);

            LoguearInfo("Success Proveedores GetItem proveedorID: " + proveedorID, Endpoint.Maestros.Proveedores("GetItem"), stopwatch, 1, 1, 1);

            return oRespuesta;
        }

        /// <summary>
        /// Devuelve un resultado de busqueda de proveedores
        /// </summary>
        // NUEVO respecto de la V2: la V2 no tenía búsqueda de proveedores. Sigue los mismos pasos que Clientes GetSearchResults.
        public cResponseProveedores GetSearchResults(string? expresion, string buscarDatosContacto, int pageNumber, int pageSize,
                                                     string? tiposDeProveedor, string? formasDePago, string? condicionesIVA,
                                                     string? ordenarPor, string? direccion)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            cResponseProveedores oRespuesta = new cResponseProveedores();

            if (string.IsNullOrEmpty(expresion))
                throw new cCodigoNoDetalladoException("No se detalló la expresion de busqueda");   // → 400

            pageSize = ApiHelper.DevolverTamanoPaginacion(Sesion.TamanoPagina, pageSize);

            try
            {
                List<string>? lstCodigosProveedoresERP = proveedoresBLL.GetSearchResults(expresion,
                                                                                         buscarDatosContacto == "S",
                                                                                         strTipoProveedor: tiposDeProveedor,
                                                                                         strFormasDePago: formasDePago,
                                                                                         strCondicionesIVA: condicionesIVA,
                                                                                         strOrdenarPor: ordenarPor,
                                                                                         strDireccion: direccion);

                if (lstCodigosProveedoresERP == null || lstCodigosProveedoresERP.Count == 0)
                    throw new cDatosNoEncontradosException("No se encontraron resultados");

                // Toma los códigos de la página pedida (si la página no existe lanza cIntervalException)
                string strCodigosPagina = ApiHelper.DevolverCodigosSeparadosPorComa(lstCodigosProveedoresERP, pageNumber, pageSize);

                // El Core no tiene un GetList por códigos de proveedor: se traen todos una vez
                // y se dejan los de la página, en el orden que devolvió la búsqueda
                List<cProveedor> lstTodos = proveedoresBLL.GetList() ?? new List<cProveedor>();

                oRespuesta.proveedores = new List<cProveedor>();
                foreach (string strCodigo in strCodigosPagina.Split(','))
                {
                    cProveedor? oProveedor = lstTodos.FirstOrDefault(x => x.ProveedorID.ToString() == strCodigo.Trim());

                    if (oProveedor != null)
                        oRespuesta.proveedores.Add(oProveedor);
                }

                if (oRespuesta.proveedores.Count == 0)
                    throw new cDatosNoEncontradosException("No se encontraron resultados");

                oRespuesta.success = true;
                oRespuesta.paginacion = new cPaginacion(lstCodigosProveedoresERP.Count, (int)Math.Ceiling((double)lstCodigosProveedoresERP.Count / pageSize), pageNumber, pageSize, pageNumber);

                LoguearInfo("Success Proveedores GetSearchResults " + expresion, Endpoint.Maestros.Proveedores("GetSearchResults"), stopwatch, lstCodigosProveedoresERP.Count, pageNumber, pageSize);

                return oRespuesta;
            }
            catch (cIntervalException oIntervalo)
            {
                oRespuesta.paginacion = oIntervalo._paginacion;
                oRespuesta.error = new cError((int)cCodigosError.cPaginacionExcedida, "Paginación Excedida", ApiErrors.errPaginacionExcedida);
                oRespuesta.success = true;
                return oRespuesta;
            }
            catch (cDatosNoEncontradosException mensaje)
            {
                LoguearInfo("Not Found Proveedores GetSearchResults " + expresion, Endpoint.Maestros.Proveedores("GetSearchResults"), stopwatch, 0, 0, 0);

                oRespuesta.error = new cError((int)cCodigosError.cDatosNoEncontrados, mensaje.Message, ApiErrors.errDatosNoEncontrados);
                oRespuesta.success = true;
                return oRespuesta;
            }
        }

        /// <summary>
        /// NUEVO respecto de la V2: saldos de cuenta corriente de proveedores, una fila por proveedor y divisa.
        /// Usa CuentasCorrientesProveedoresBLL del Core (usp_erp_Proveedores_GetTotalesSaldos).
        /// </summary>
        public cResponseSaldosProveedores GetSaldos(int pageNumber, int pageSize, string? proveedores, string? tiposDeProveedorID,
                                                    string? fechaHasta, string incluirComprobanteMasAntiguo)
        {
            List<uint>? lstProveedores = ListaDeCodigos(proveedores, nameof(proveedores));
            List<uint>? lstTiposDeProveedor = ListaDeCodigos(tiposDeProveedorID, nameof(tiposDeProveedorID));

            DateTime? dtFechaHasta = null;
            if (fechaHasta?.Length > 0)
                dtFechaHasta = DateTime.Parse(fechaHasta);   // fecha inválida → 400
            else
                dtFechaHasta = DateTime.Now;

            bool blnComprobanteMasAntiguo = (incluirComprobanteMasAntiguo ?? "").Trim().ToUpperInvariant() == "S";

            return Paginar(new cResponseSaldosProveedores(),
                           () => cuentasCorrientesProveedoresBLL.GetTotalesSaldos(lstProveedoresIDs: lstProveedores,
                                                                                  lstTiposDeProveedorID: lstTiposDeProveedor,
                                                                                  datFechaHasta: dtFechaHasta,
                                                                                  blnCalcularFechaComprobanteViejo: blnComprobanteMasAntiguo),
                           pageNumber, pageSize,
                           endpoint: Endpoint.Maestros.Proveedores("GetSaldos"),
                           nombreLog: "Proveedores GetSaldos",
                           mensajeNoEncontrado: "No se encontraron saldos de proveedores",
                           asignarItems: (r, items) => r.saldos = items);
        }

        // Códigos separados por coma; vacío = sin filtro. Un código no numérico o negativo → 400
        private static List<uint>? ListaDeCodigos(string? codigos, string parametro)
        {
            if (string.IsNullOrWhiteSpace(codigos))
                return null;

            List<uint> lstCodigos = new List<uint>();

            foreach (string strCodigo in codigos.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!uint.TryParse(strCodigo, out uint intCodigo))
                    throw new cFormatoInvalidoException($"El parámetro {parametro} debe tener códigos numéricos separados por coma");

                lstCodigos.Add(intCodigo);
            }

            return lstCodigos.Count > 0 ? lstCodigos : null;
        }
    }
}
