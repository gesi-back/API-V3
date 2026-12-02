using GESI.CORE.API.BO.V3.API;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;

namespace GESI.CORE.API.Web.V3.Middleware
{
    /// <summary>
    /// NUEVO respecto de la V2. Antes de enviar la respuesta, anota en HttpContext.Items["ErrorDevuelto"] el error
    /// que recibe el cliente, para que RegistroDeSolicitudes lo escriba en la línea del pedido. Sirve sobre todo para
    /// las respuestas 200 con error (DATA_NOT_FOUND, PAGE_OUT_OF_RANGE) y para las altas en lote con ítems que fallaron.
    ///   - Respuesta con error:  "Error 4025 DATA_NOT_FOUND: No se encontraron clientes"
    ///   - Lote de ítems:        "10 ítems" o "10 ítems, 3 con error (primero: 4041 INVALID_PARAMETER: ...)"
    /// No cambia la respuesta.
    /// </summary>
    public sealed class ErrorDevueltoFilter : IResultFilter
    {
        public const string Clave = "ErrorDevuelto";
        private const int LargoMaximoMensaje = 200;

        // Propiedades success / error de cada tipo de ítem (no todos heredan de cResponse)
        private static readonly ConcurrentDictionary<Type, (PropertyInfo? success, PropertyInfo? error)> PropiedadesPorTipo = new();

        public void OnResultExecuting(ResultExecutingContext context)
        {
            try
            {
                if (context.Result is not ObjectResult { Value: not null } resultado)
                    return;

                string texto = resultado.Value switch
                {
                    cResponse respuesta => respuesta.error != null ? "Error " + Describir(respuesta.error) : "",
                    IEnumerable lista and not string => DescribirLista(lista),
                    _ => ""
                };

                if (texto != "")
                    context.HttpContext.Items[Clave] = texto;
            }
            catch
            {
                // el registro nunca tiene que afectar la respuesta
            }
        }

        public void OnResultExecuted(ResultExecutedContext context) { }

        private static string DescribirLista(IEnumerable lista)
        {
            int total = 0;
            int conError = 0;
            cError? primerError = null;

            foreach (object? item in lista)
            {
                if (item == null) continue;

                var (propSuccess, propError) = PropiedadesPorTipo.GetOrAdd(item.GetType(), tipo =>
                    (tipo.GetProperty("success", typeof(bool)), tipo.GetProperty("error", typeof(cError))));

                if (propSuccess == null) return "";   // no es una lista de resultados por ítem

                total++;
                if (!(bool)propSuccess.GetValue(item)!)
                {
                    conError++;
                    primerError ??= propError?.GetValue(item) as cError;
                }
            }

            if (total == 0) return "";
            if (conError == 0) return total + " ítems";

            return total + " ítems, " + conError + " con error" +
                   (primerError != null ? " (primero: " + Describir(primerError) + ")" : "");
        }

        public static string Describir(cError error)
        {
            string mensaje = error.message ?? "";
            if (mensaje.Length > LargoMaximoMensaje)
                mensaje = mensaje.Substring(0, LargoMaximoMensaje) + "…";

            return (error.code + " " + error.Error).Trim() + (mensaje != "" ? ": " + mensaje : "");
        }
    }
}
