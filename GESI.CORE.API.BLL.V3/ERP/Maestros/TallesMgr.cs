using GESI.CORE.API.BLL.V3.CORE;
using GESI.CORE.API.BO.V3;
using GESI.CORE.API.BO.V3.API;
using GESI.CORE.API.BO.V3.ERP.Maestros;
using GESI.ERP.Core.V3.BLL;
using System.Diagnostics;

namespace GESI.CORE.API.BLL.V3.ERP.Maestros
{
    public interface ITallesServicio
    {
        cResponseTalles GetList(string? expresion, int pageNumber, int pageSize);

        cResponseTalle GetItem(int talleID);
    }

    /// <summary>
    /// NUEVO respecto de la V2: la V2 no tenía endpoint de talles.
    /// Usa TallesBLL del Core (usp_erp_Talles_Get); los filtros que no vienen no filtran.
    /// </summary>
    internal sealed class TallesServicio(
        ITallesBLL tallesBLL,
        IAPIHelper apiHelper,
        IApiSessionManager sesion,
        IApiLogger apiLogger) : ServicioBase(apiHelper, sesion, apiLogger), ITallesServicio
    {
        public cResponseTalles GetList(string? expresion, int pageNumber, int pageSize)
        {
            return Paginar(new cResponseTalles(),
                           () => tallesBLL.GetList(strTextoABuscar: expresion),
                           pageNumber, pageSize,
                           endpoint: Endpoint.Maestros.Talles("GetList"),
                           nombreLog: "Talles GetList",
                           mensajeNoEncontrado: "No se encontraron talles",
                           asignarItems: (r, items) => r.talles = items);
        }

        public cResponseTalle GetItem(int talleID)
        {
            var stopwatch = Stopwatch.StartNew();

            if (talleID == 0)
                throw new cCodigoNoDetalladoException("Se debe especificar el parametro talleID");   // → 400

            // TalleID es smallint en la base
            if (talleID < 0 || talleID > short.MaxValue)
                throw new cFormatoInvalidoException("El parámetro talleID está fuera de rango");   // → 400

            var talle = tallesBLL.GetItem((uint)talleID)
                        ?? throw new cDatosNoEncontradosException("No se encontró el talle " + talleID);   // → 404

            LoguearInfo("Success Talles GetItem", Endpoint.Maestros.Talles("GetItem"), stopwatch, 1, 1, 1);

            return new cResponseTalle
            {
                talle = talle,
                success = true,
                paginacion = new cPaginacion(1, 1, 1, 1, 1),
            };
        }
    }
}
