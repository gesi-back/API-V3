using GESI.CORE.API.BLL.V3.CORE;
using GESI.CORE.API.BO.V3;
using GESI.CORE.API.BO.V3.API;
using GESI.CORE.API.BO.V3.ERP.Maestros;
using GESI.ERP.Core.V3.BLL;
using System.Diagnostics;

namespace GESI.CORE.API.BLL.V3.ERP.Maestros
{
    public interface IColoresServicio
    {
        cResponseColores GetList(string? expresion, string? productoID, int pageNumber, int pageSize);

        cResponseColor GetItem(int colorID);
    }

    /// <summary>
    /// NUEVO respecto de la V2: la V2 no tenía endpoint de colores.
    /// Usa ColoresBLL del Core (usp_erp_Colores_Get); los filtros que no vienen no filtran.
    /// </summary>
    internal sealed class ColoresServicio(
        IColoresBLL coloresBLL,
        IAPIHelper apiHelper,
        IApiSessionManager sesion,
        IApiLogger apiLogger) : ServicioBase(apiHelper, sesion, apiLogger), IColoresServicio
    {
        public cResponseColores GetList(string? expresion, string? productoID, int pageNumber, int pageSize)
        {
            return Paginar(new cResponseColores(),
                           () => coloresBLL.GetList(strTextoABuscar: expresion, strProductoID: productoID),
                           pageNumber, pageSize,
                           endpoint: Endpoint.Maestros.Colores("GetList"),
                           nombreLog: "Colores GetList",
                           mensajeNoEncontrado: "No se encontraron colores",
                           asignarItems: (r, items) => r.colores = items);
        }

        public cResponseColor GetItem(int colorID)
        {
            var stopwatch = Stopwatch.StartNew();

            if (colorID == 0)
                throw new cCodigoNoDetalladoException("Se debe especificar el parametro colorID");   // → 400

            // ColorID es smallint en la base
            if (colorID < 0 || colorID > short.MaxValue)
                throw new cFormatoInvalidoException("El parámetro colorID está fuera de rango");   // → 400

            var color = coloresBLL.GetItem((uint)colorID)
                        ?? throw new cDatosNoEncontradosException("No se encontró el color " + colorID);   // → 404

            LoguearInfo("Success Colores GetItem", Endpoint.Maestros.Colores("GetItem"), stopwatch, 1, 1, 1);

            return new cResponseColor
            {
                color = color,
                success = true,
                paginacion = new cPaginacion(1, 1, 1, 1, 1),
            };
        }
    }
}
