using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text.Json.Nodes;

namespace GESI.CORE.API.Web.V3.Swagger
{
    /// <summary>
    /// NUEVO respecto de la V2: completa la documentación de Swagger sin tocar cada endpoint.
    /// - Los parámetros de texto con valor por defecto "S" o "N" muestran la lista S / N (desplegable en Swagger).
    /// - Los parámetros que se repiten en muchos endpoints (paginación, "incluir...", fechas, orden) reciben una
    ///   descripción estándar si el endpoint no tiene una propia en su comentario XML.
    /// Solo cambia la documentación: la API acepta los mismos valores que antes.
    /// </summary>
    public sealed class DocumentacionDeParametrosFilter : IOperationFilter
    {
        private static readonly Dictionary<string, string> Descripciones = new(StringComparer.OrdinalIgnoreCase)
        {
            ["pageNumber"] = "Número de página, empezando en 1.",
            ["pageSize"] = "Cantidad de elementos por página (máximo 1000, salvo otra configuración de la instalación).",

            ["incluirDetalle"] = "Incluye el detalle de ítems del comprobante.",
            ["incluirDetalleDeVenta"] = "Incluye el detalle de ítems del comprobante.",
            ["incluirRelacionesItems"] = "Incluye las relaciones de los ítems con los de otros comprobantes.",
            ["incluirDetalleDeImpuesto"] = "Incluye el detalle de impuestos del comprobante.",
            ["incluirDetalleDeImpuestos"] = "Incluye el detalle de impuestos del comprobante.",
            ["incluirMediosDePago"] = "Incluye los medios de pago del comprobante.",
            ["incluirDetalleDeMedioDePago"] = "Incluye los medios de pago del comprobante.",
            ["incluirPagosProveedores"] = "Incluye los pagos a proveedores relacionados con el comprobante.",
            ["incluirDatosDeItems"] = "Incluye en cada ítem del detalle los datos de su producto (descripción, unidades, rubros y filtros) o de su referencia contable. Trae el detalle aunque no se pida incluirDetalleDeVenta.",
            ["incluirVencimientos"] = "Incluye los vencimientos del comprobante.",
            ["incluirDetalleDeVencimientos"] = "Incluye los vencimientos del comprobante.",
            ["incluirDetalleDeAplicacion"] = "Incluye el detalle de las aplicaciones del comprobante.",
            ["incluirExistenciasEnCero"] = "Incluye los almacenes con existencia en cero.",
            ["incluirExistenciasLotes"] = "Incluye las existencias por lote.",
            ["incluirLotesDelProducto"] = "Incluye los lotes del producto.",
            ["incluirSucursalesHabilitadas"] = "Incluye las sucursales en las que está habilitado el producto.",

            ["desde"] = "Fecha desde, formato AAAA-MM-DD.",
            ["hasta"] = "Fecha hasta, formato AAAA-MM-DD.",
            ["fechaDesde"] = "Fecha desde, formato AAAA-MM-DD.",
            ["fechaHasta"] = "Fecha hasta, formato AAAA-MM-DD.",

            ["ordenarPor"] = "Campo por el que se ordena la lista (vacío = orden predeterminado).",
            ["direccion"] = "Sentido del orden: ASC (ascendente) o DESC (descendente).",
        };

        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (operation.Parameters == null)
                return;

            foreach (IOpenApiParameter iParametro in operation.Parameters)
            {
                if (iParametro is not OpenApiParameter parametro || parametro.Name == null)
                    continue;

                OpenApiSchema? esquema = parametro.Schema as OpenApiSchema;
                string? valorPorDefecto = esquema?.Default?.GetValueKind() == System.Text.Json.JsonValueKind.String
                                          ? esquema.Default.GetValue<string>()
                                          : null;

                bool esSiNo = valorPorDefecto is "S" or "N";

                if (string.IsNullOrWhiteSpace(parametro.Description) && Descripciones.TryGetValue(parametro.Name, out string? descripcion))
                    parametro.Description = descripcion;

                if (esquema != null && string.Equals(parametro.Name, "costos", StringComparison.OrdinalIgnoreCase))
                {
                    // costos acepta además P (solo el proveedor predeterminado); va con su propia lista
                    esquema.Enum = [JsonValue.Create("N"), JsonValue.Create("S"), JsonValue.Create("P")];
                    string valoresCostos = "N = no se incluyen, S = de todos los proveedores, P = solo del proveedor predeterminado. Requiere permiso sobre costos; sin permiso no se devuelven (por defecto N).";
                    parametro.Description = string.IsNullOrWhiteSpace(parametro.Description)
                        ? "Costos por proveedor: " + valoresCostos
                        : ConPunto(parametro.Description) + " " + valoresCostos;
                    continue;
                }

                if (esSiNo && esquema != null)
                {
                    esquema.Enum = [JsonValue.Create("S"), JsonValue.Create("N")];

                    string aclaracion = "S = sí, N = no (por defecto " + valorPorDefecto + ").";
                    parametro.Description = string.IsNullOrWhiteSpace(parametro.Description)
                        ? aclaracion
                        : (parametro.Description.Contains("S/N") ? parametro.Description : ConPunto(parametro.Description) + " " + aclaracion);
                }

                if (esquema != null && string.Equals(parametro.Name, "direccion", StringComparison.OrdinalIgnoreCase))
                    esquema.Enum = [JsonValue.Create("ASC"), JsonValue.Create("DESC")];
            }
        }

        private static string ConPunto(string texto)
        {
            texto = texto.TrimEnd();
            return texto.EndsWith('.') ? texto : texto + ".";
        }
    }
}
