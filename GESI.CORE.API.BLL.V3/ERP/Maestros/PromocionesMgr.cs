using GESI.CORE.API.BLL.V3.CORE;
using GESI.CORE.API.BO.V3;
using GESI.CORE.API.BO.V3.API;
using GESI.CORE.API.BO.V3.ERP.Maestros;
using GESI.ERP.Core.V3.BLL;
using System.Diagnostics;

namespace GESI.CORE.API.BLL.V3.ERP.Maestros
{
    public interface IPromocionesServicio
    {
        cResponsePromociones GetList(string? descripcion, int? tipoDePromocion, int? tipoDeBeneficio,
                                     int? rubroID, int? subrubroID, int? subSubRubroID, string? productoID,
                                     int? canalDeVentaID, int? zonaID, int? tipoDeClienteID, int? vendedorID,
                                     int? agrupacionID, int? clienteID, int? sucursalID, int? formaDePagoID,
                                     string? soloEfectivo, string soloVigentes, DateTime? fechaVigencia,
                                     int pageNumber, int pageSize);

        cResponsePromocion GetItem(int promocionID);
    }

    /// <summary>
    /// NUEVO respecto de la V2: la V2 no tenía endpoint de promociones.
    /// Usa PromocionesBLL del Core (sp_Promociones_Consultar); los filtros que no vienen no filtran.
    /// </summary>
    internal sealed class PromocionesServicio(
        IPromocionesBLL promocionesBLL,
        IAPIHelper apiHelper,
        IApiSessionManager sesion,
        IApiLogger apiLogger) : ServicioBase(apiHelper, sesion, apiLogger), IPromocionesServicio
    {
        public cResponsePromociones GetList(string? descripcion, int? tipoDePromocion, int? tipoDeBeneficio,
                                            int? rubroID, int? subrubroID, int? subSubRubroID, string? productoID,
                                            int? canalDeVentaID, int? zonaID, int? tipoDeClienteID, int? vendedorID,
                                            int? agrupacionID, int? clienteID, int? sucursalID, int? formaDePagoID,
                                            string? soloEfectivo, string soloVigentes, DateTime? fechaVigencia,
                                            int pageNumber, int pageSize)
        {
            // Se validan antes de convertir: un valor fuera de rango no puede pasar como otro código
            ushort? tipoBeneficio = Corto(tipoDeBeneficio, nameof(tipoDeBeneficio));
            ushort? rubro = Corto(rubroID, nameof(rubroID));
            ushort? subrubro = Corto(subrubroID, nameof(subrubroID));
            ushort? subSubRubro = Corto(subSubRubroID, nameof(subSubRubroID));
            ushort? canal = Corto(canalDeVentaID, nameof(canalDeVentaID));
            ushort? zona = Corto(zonaID, nameof(zonaID));
            ushort? tipoCliente = Corto(tipoDeClienteID, nameof(tipoDeClienteID));
            ushort? vendedor = Corto(vendedorID, nameof(vendedorID));
            ushort? agrupacion = Corto(agrupacionID, nameof(agrupacionID));
            ushort? formaDePago = Corto(formaDePagoID, nameof(formaDePagoID));
            uint? cliente = Positivo(clienteID, nameof(clienteID));
            uint? sucursal = Positivo(sucursalID, nameof(sucursalID));

            if (tipoDePromocion < 0)
                throw new cFormatoInvalidoException("El parámetro tipoDePromocion no puede ser negativo");

            bool? efectivo = SiNoOpcional(soloEfectivo, nameof(soloEfectivo));
            bool vigentes = SiNoOpcional(soloVigentes, nameof(soloVigentes)) ?? false;

            return Paginar(new cResponsePromociones(),
                           () => promocionesBLL.GetList(strDescripcion: descripcion,
                                                        intTipoDePromocion: tipoDePromocion,
                                                        intTipoDeBeneficio: tipoBeneficio,
                                                        intRubroID: rubro,
                                                        intSubrubroID: subrubro,
                                                        intSubSubRubroID: subSubRubro,
                                                        strProductoID: productoID,
                                                        intCanalDeVentaID: canal,
                                                        intZonaID: zona,
                                                        intTipoDeClienteID: tipoCliente,
                                                        intVendedorID: vendedor,
                                                        intAgrupacionID: agrupacion,
                                                        intClienteID: cliente,
                                                        intSucursalID: sucursal,
                                                        intFormaDePagoID: formaDePago,
                                                        blnSoloEfectivo: efectivo,
                                                        blnSoloVigentes: vigentes,
                                                        dtmFechaVigencia: fechaVigencia),
                           pageNumber, pageSize,
                           endpoint: Endpoint.Maestros.Promociones("GetList"),
                           nombreLog: "Promociones GetList",
                           mensajeNoEncontrado: "No se encontraron promociones",
                           asignarItems: (r, items) => r.promociones = items);
        }

        public cResponsePromocion GetItem(int promocionID)
        {
            var stopwatch = Stopwatch.StartNew();

            if (promocionID == 0)
                throw new cCodigoNoDetalladoException("Se debe especificar el parametro promocionID");   // → 400

            ushort? id = Corto(promocionID, nameof(promocionID));

            // IPromocionesBLL no expone GetByID: se filtra la lista por la promoción (es lo mismo que hace el DAL)
            var promocion = promocionesBLL.GetList(intPromocionID: id)?.FirstOrDefault()
                            ?? throw new cDatosNoEncontradosException("No se encontró la promoción " + promocionID);   // → 404

            LoguearInfo("Success Promociones GetItem", Endpoint.Maestros.Promociones("GetItem"), stopwatch, 1, 1, 1);

            return new cResponsePromocion
            {
                promocion = promocion,
                success = true,
                paginacion = new cPaginacion(1, 1, 1, 1, 1),
            };
        }

        // Códigos que el Core recibe como ushort (smallint en la base)
        private static ushort? Corto(int? valor, string parametro)
        {
            if (valor == null)
                return null;

            if (valor < 0 || valor > short.MaxValue)
                throw new cFormatoInvalidoException($"El parámetro {parametro} está fuera de rango");

            return (ushort)valor.Value;
        }

        private static uint? Positivo(int? valor, string parametro)
        {
            if (valor == null)
                return null;

            if (valor < 0)
                throw new cFormatoInvalidoException($"El parámetro {parametro} no puede ser negativo");

            return (uint)valor.Value;
        }

        // S = true, N = false, vacío = sin filtro (sin distinguir mayúsculas)
        private static bool? SiNoOpcional(string? valor, string parametro)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return null;

            return valor.Trim().ToUpperInvariant() switch
            {
                "S" => true,
                "N" => false,
                _ => throw new cFormatoInvalidoException($"El parámetro {parametro} debe ser S o N"),
            };
        }
    }
}
