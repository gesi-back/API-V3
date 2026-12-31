# Novedades de la API GESI V3

Registro de cambios de la API para quienes la usan desde sus propios sistemas (integradores, e-commerce,
apps de vendedores, etc.). Las novedades más recientes van primero.

- **Nuevo**: endpoint, parámetro o campo que antes no existía. No afecta a lo que ya funciona.
- **Cambio**: algo que ya existía y ahora responde distinto.
- **Corrección**: algo que no funcionaba bien y ahora sí.
- **Incompatible**: un cliente hecho para la V2 puede necesitar un ajuste.

La V3 mantiene las rutas, parámetros y JSON de la V2, salvo lo marcado como **Incompatible**. Si venís de la V2,
empezá por [Qué revisar si venís de la V2](#qué-revisar-si-venís-de-la-v2).

## Qué versión tiene una instalación

- `GET api/Version`: no necesita token, pero sí el encabezado `GrupoESI`. Devuelve `version`, por ejemplo
  `3.0.20261229.1530`. El tercer número es la fecha en que se generó (AAAAMMDD).
- La misma versión aparece arriba de todo en Swagger (`/swagger`).

Una instalación incluye todos los cambios de esta lista con fecha **anterior o igual** a la de su versión.
Ejemplo: la `3.0.20261222.xxxx` ya trae lo del 22/12/2026, pero todavía no lo del 23/12/2026.

---

## Qué revisar si venís de la V2

Revisá estos puntos antes de apuntar un cliente de la V2 a la V3.

1. **Errores de datos con su status HTTP (Incompatible).**
   - Antes, cuando faltaba un parámetro obligatorio o una clave en el body, varios endpoints respondían
     `200` con el error en `error`. Ahora responden **`400`**. Pasa en:
     - el `GetItem` de comprobantes de compras y de stock sin claves;
     - el alta de comprobantes de compra sin comprobantes;
     - Usuarios, Asientos y Cuentas sin su código obligatorio;
     - `CanalesDeVenta/GetItem` sin `canalDeVentaID`;
     - `AlmacenesDestinoTransferencia` sin `almacenID`;
     - el alta de egresos, transferencias y tomas de inventario de stock que el ERP rechaza (desde el 29/12/2026).
       Ingresos y ajustes ya respondían `400`.
   - Algunos casos que terminaban en `500` ahora también son `400`:
     - una fecha mal escrita (Existencias, Precios, Repartos);
     - un body de comprobante de venta que no se puede leer;
     - el `GetItem` de comprobantes de venta sin claves;
     - el alta de comprobantes de stock sin comprobantes.
   - `Proveedores/GetItem` con un proveedor que no existe responde `404`. Antes era `400`.
   - Si tu cliente esperaba siempre `200`, o decidía según el status HTTP, revisalo. Ver [Errores](#errores), al final (en Swagger, la sección 8 de la guía).
2. **Body o parámetros mal formados (Incompatible).**
   - Un JSON inválido o con tipos incorrectos (texto donde va un número, una fecha que no se puede leer) ahora
     responde `400` con el mismo formato que el resto de la API: `success: false` y `error`.
   - Antes respondía con el formato estándar de ASP.NET (`title`, `status`, `errors`).
3. **`Clientes/GetList`: el parámetro `condicionesIVA` se llama `condicionIVA` (Incompatible).**
   - Si se sigue mandando `condicionesIVA`, se ignora y el listado sale sin ese filtro.
   - `Clientes/GetSearchResults` sigue usando `condicionesIVA`.
4. **Links de PDF (Cambio).** `Getpdf` ya no devuelve la dirección pública del PDF. Devuelve un link a la API que
   **vence** (60 minutos, salvo que la instalación lo configure distinto). Ver
   [PDF de comprobantes](#10122026--pdf-de-comprobantes-con-links-firmados).
5. **Falta de permisos (Cambio).** Un pedido que el usuario no tiene permiso de hacer (por ejemplo, ver costos)
   responde **`403`**. Antes era `500`.
6. **Empresa de la sesión (Cambio).**
   - Al grabar comprobantes (ventas, compras, stock, asientos), la empresa sale siempre de la sesión. Se ignora
     la `empresaID` que venga en el body.
   - Si la habilitación del usuario limita los tipos de cliente, ahora el límite se aplica en todos los
     endpoints de Clientes, no solo en el listado. Un cliente de otro tipo no aparece en las búsquedas, se informa
     como no encontrado en `GetItem` y no se puede dar de alta ni modificar.
7. **Tamaño de página (Cambio).**
   - El `pageSize` pedido se ajusta al máximo que permite la habilitación del usuario, en todos los listados.
   - El tamaño realmente usado viene en `paginacion.tamañoPagina`. Para recorrer todo un listado, usá
     `paginacion.totalPaginas`.
8. **Comprobantes de venta: se quitó `importeDescuento` (Incompatible).** Desde el 30/12/2026 las respuestas ya
   no traen `importeDescuento`. Usá `descuentoImporte`, que tiene el mismo valor. Ver
   [30/12/2026](#30122026).

---

## 31/12/2026

- **Nuevo — `GET api/Ventas/Reportes/VentasPorProducto`: resumen de ventas por producto.**
  - Parámetros: `fechaDesde` y `fechaHasta` (obligatorias, AAAA-MM-DD, inclusive), `proveedorID` (0 = todos),
    `pageNumber` y `pageSize`. La empresa es la de la sesión.
  - Respuesta: `ventasPorProducto`, con una fila por producto y proveedor (`productoID`, `proveedorID`), y `paginacion`.
  - Cada fila trae lo vendido en facturas y notas de débito (`vendidoU1`, `vendidoU2`, `vendidoImporteNeto`,
    `vendidoImporteTotal`), las notas de crédito (`notaCreditoU1`, `notaCreditoU2`, `notaCreditoImporteNeto`,
    `notaCreditoImporteTotal`) y el neto, que es lo vendido menos las notas de crédito (`cantidadNetaU1`, `cantidadNetaU2`,
    `importeNetoNeto`, `importeTotalNeto`). Los importes `...Neto` son sin impuestos y los `...Total`, con impuestos.
  - Para las ventas con las notas de crédito descontadas usá los campos netos. Para verlas aparte, los `vendido...` y
    `notaCredito...`.
  - Sin fechas, o con la fecha hasta menor a la desde, responde `400`. Si no hay ventas, `200` con `error` "No se
    encontraron ventas para los parametros seleccionados".

## 30/12/2026

- **Incompatible — comprobantes de venta: se quitó el campo `importeDescuento`.**
  - Era un duplicado de `descuentoImporte` (importe neto del descuento general del comprobante) y devolvía
    siempre el mismo valor. Las respuestas de comprobantes de venta ya no lo incluyen.
  - Si tu cliente lo leía, pasá a leer `descuentoImporte`.
  - Si lo mandás en el body de un alta, se ignora, igual que antes. El descuento se informa en `descuentoImporte`.

## 29/12/2026

- **Cambio — alta de comprobantes de stock (`POST api/Stock/Comprobantes/.../Create`): un rechazo del ERP responde `400`.**
  - En Egresos, Transferencias y TomaDeInventario, un comprobante que el ERP no graba responde `400` con los motivos en
    `error.message`. Antes respondía `200` con `success: false`. Ingresos y Ajustes ya respondían `400`.
  - Si el ERP no graba el comprobante y no informa el motivo, responde `400` con el mensaje "El comprobante de stock
    no se grabó y el ERP no informó el motivo". Antes respondía `200` con `success: false` y sin `error`.
- **Cambio — `GET api/Maestros/Productos/GetItem`: `productoID` tiene que ser un solo código.**
  - Si tiene más de 14 caracteres o lleva comas, responde `400` (`error.code` 4041). Antes se mandaba igual a la
    base y se devolvía el primer producto que apareciera.
  - Se sigue pudiendo buscar por código de producto, código adicional, código de barras o referencia de
    proveedor.

## 28/12/2026

- **Nuevo — `POST api/Ventas/Comprobantes/GetByCodigosDeImportacion`: conciliación de lo enviado.**
  - Sirve para saber si un pedido, cobro u otro comprobante que mandaste quedó grabado en el ERP.
  - Body: una lista de hasta 100 códigos de importación, por ejemplo `["PED-000123", "COB-000045"]`.
  - Respuesta: `resultados`, con un elemento por código: `codigoDeImportacion`, `encontrado` (true/false) y
    `comprobantes` (claves de los comprobantes: `comprobanteID`, `serie`, `puntoDeVentaID`, `numero`).
  - `encontrado = false` quiere decir que el ERP no tiene ese código: se puede volver a enviar.
  - Se busca en la empresa de la sesión. Lista vacía o con más de 100 códigos: `400`.
- **Nuevo — `GET api/Maestros/CategoriasComision/GetListPorVendedor`.**
  - Devuelve la categoría de comisión de cada vendedor en cada canal de venta.
  - Parámetros: `vendedorID` y `canalDeVentaID` (0 o sin enviar = todos), `pageNumber` y `pageSize`.
  - Respuesta: `categoriasComisionXVendedor` y `paginacion`.

## 24/12/2026

- **Nuevo — `incluirDatosDeItems=S` en el `GetItem` de comprobantes de venta.**
  - Endpoints: Facturas, NotasDeCredito, Pedidos, Presupuestos, Remitos y Acopios.
  - Cada ítem del detalle trae los datos de su producto en `producto`: descripción, unidades, rubro, subrubro y
    subsubrubro con sus nombres, y filtros de artículos 1 a 3.
  - Si el ítem es una referencia contable, sus datos vienen en `referenciaContable`.
  - Devuelve el detalle aunque no se pida `incluirDetalleDeVenta`. Sin el parámetro, o con `N`, la respuesta no
    cambia.

## 23/12/2026

- **Corrección — `GET api/Maestros/Productos/GetList`: el parámetro `almacenes` ahora filtra.** Estaba documentado
  pero no se aplicaba. Recibe los códigos de almacén separados por coma y limita el stock informado a esos
  almacenes.
- **Nuevo — ítems de comprobantes de venta:** cada ítem del detalle informa `descripcionItem`, `descripcionU1` y
  `descripcionU2`.

## 21/12/2026

- **Nuevo — `PUT api/Maestros/Productos/DefinicionesPorAlmacen/Update`.**
  - Graba hasta 50 definiciones por llamada: stock mínimo y máximo (unidades 1 y 2), sección y ubicación de un
    producto en un almacén.
  - Si la definición no existe, se crea. Si existe, se reemplazan **todos** sus campos: un mínimo o máximo que no
    se envía queda vacío.
  - Responde un resultado por definición, con `itemID` (posición en la lista, desde 1), `success` y `message`.
    Las válidas se graban aunque otras fallen.
  - Requiere permiso para modificar productos. En Swagger están el detalle de los campos y un ejemplo.

## 18/12/2026

- **Cambio — `GET api/Maestros/Productos/GetPrecios` con `fechamodificaciones`:** ahora también devuelve los
  productos cuyo **costo** cambió desde esa fecha, porque un cambio de costo cambia los precios de venta.

## 16/12/2026

- **Nuevo — `GET api/Maestros/Proveedores/GetSaldos`: saldos de cuenta corriente de proveedores.**
  - Devuelve una fila por proveedor y divisa.
  - Filtros: `proveedores`, `tiposDeProveedorID`, `fechaHasta` (AAAA-MM-DD; vacío = hoy) e
    `incluirComprobanteMasAntiguo=S`.
  - `saldoProveedor` negativo quiere decir que se le debe al proveedor.
- **Corrección — `GetPrecios` con `fechamodificaciones`:**
  - ya no repite códigos;
  - en algunos casos sin cambios respondía `500`, y ya no.

## 15/12/2026

- **Nuevo — `GET api/Maestros/Colores/GetList` y `GetItem`.**
  - `GetList`: filtros `expresion` (busca en descripción y comentario) y `productoID`.
  - `GetItem`: `colorID`.
- **Nuevo — `GET api/Maestros/Talles/GetList` y `GetItem`.**
  - `GetList`: filtro `expresion`.
  - `GetItem`: `talleID`.
- **Nuevo — en el producto:** `talleID` y `colorID` (0 = sin talle o sin color).

## 14/12/2026

- **Nuevo — en el producto:** `controlDeStock`.
- **Nuevo — `definicionesporalmacen=S` en `Productos/GetList` y `GetItem`:** trae las definiciones por almacén
  (mínimos, máximos, sección y ubicación).
- **Incompatible — `Clientes/GetList`:** el parámetro `condicionesIVA` se llama `condicionIVA`. Ver el punto 3
  de [Qué revisar si venís de la V2](#qué-revisar-si-venís-de-la-v2).

## 11/12/2026

- **Cambio — `Getpdf`:** cada PDF que falla trae su propio `error`, con código de no encontrado (4025) o de error
  interno (5002).
- **Nuevo — `GET api/Maestros/Promociones/GetList` y `GetItem`.**
  - Filtros por tipo de promoción y de beneficio, rubros, producto, canal, zona, tipo de cliente, vendedor,
    agrupación, cliente, sucursal, forma de pago, `soloEfectivo`, `soloVigentes` y `fechaVigencia`.
  - Un campo de producto o de condición en `null` quiere decir **"para todos"**, no "sin dato".
- **Nuevo — `GET api/Health` y `GET api/Health/Dependencias`, para monitoreo.**
  - No necesitan token ni `GrupoESI`.
  - `api/Health` responde `200` mientras la API está levantada. No consulta la base y acepta GET y HEAD.
  - `api/Health/Dependencias` verifica la base de datos y responde `503` si algo falla.
- **Nuevo — Swagger:** todos los parámetros tienen descripción, y los de tipo S/N se eligen de una lista.

## 10/12/2026 – PDF de comprobantes con links firmados

- **Cambio — `Getpdf`:** el campo `url` de cada resultado ya no es la dirección pública del PDF.
  - Ahora es un link a la API: `api/Pdf/Descargar?e=...&a=...&v=...&f=...`.
  - El link está firmado y **vence** a los 60 minutos, salvo que la instalación configure otro plazo o lo deje sin
    vencimiento.
  - Se abre directamente en un navegador: no necesita token ni encabezados.
  - Si se modifica cualquier parte del link, deja de funcionar.
- Respuestas de `api/Pdf/Descargar`:

  | Status | Significado |
  |---|---|
  | 200 | El PDF |
  | 403 | Link inválido o modificado |
  | 410 | Link vencido (`LINK_EXPIRED`, código 4019): volvé a pedirlo con `Getpdf` |
  | 404 | El PDF ya no está |

- **Cambio — permisos:** un pedido sin permiso (por ejemplo, ver costos) responde `403` con el motivo. Antes era
  `500`.
- **Corrección — Órdenes de compra (`GetList` y `GetItem`):** el saldo pendiente se calcula con lo que falta
  facturar de cada ítem. Antes informaba el total de la orden hasta que se cerraba. Las órdenes que no están
  pendientes informan saldo pendiente 0.

## 07/12/2026

- **Nuevo — comprobantes de venta:** cada comprobante informa `usuarioID`, el usuario que lo grabó.

## Noviembre 2026 — Primera versión de la V3

Incluye todos los endpoints de la V2, con las mismas rutas, parámetros y JSON, más estos cambios:

- **Nuevo — `POST .../v3/GetPdf`** en Facturas, NotasDeCredito, Pedidos, Presupuestos y Remitos de ventas.
  - Hace lo mismo que `GET .../Getpdf`, pero por POST.
  - Hay clientes, proxies y herramientas que no mandan body en un GET. **Para desarrollos nuevos, usá el POST.**
    El GET sigue disponible por compatibilidad.
- **Nuevo — `GET api/Maestros/Proveedores/GetSearchResults`:** búsqueda de proveedores, con los mismos
  parámetros que la de clientes.
- **Nuevo — `GET api/Version`:** ver [Qué versión tiene una instalación](#qué-versión-tiene-una-instalación).
- **Nuevo — encabezado `empresaID` sin `sucursalID`:** la sucursal sale de la habilitación del usuario. Si la
  habilitación no tiene sucursal, se usa la 1. Si se manda `sucursalID`, tiene que ir acompañado de `empresaID`.
- **Nuevo — referencia de cada pedido:**
  - Toda respuesta trae el encabezado **`X-Request-ID`**, que también se puede leer desde un front web.
  - En los errores `500`, el mensaje dice "Informe esta referencia a soporte: …" con ese mismo valor, en lugar del
    detalle técnico.
  - **Guardá esa referencia cuando reportes un problema:** con ella se ubica el pedido exacto en los registros.
- **Nuevo — límite de solicitudes por minuto por IP.**
  - Al superarlo responde **`429`** (`RATE_LIMIT_EXCEEDED`) con el encabezado `Retry-After: 60`.
  - Por defecto es alto (1000 por minuto). Cada instalación puede configurarlo.
- **Cambio — `RefreshToken`:** si falla por un error interno, ya no se devuelve el detalle técnico.
- **Corrección — `RefreshToken`:** en la V2 no podía funcionar. Ahora renueva el token con el `token` y el
  `refresh_token` recibidos.
- **Corrección — alta de comprobantes de venta (pedidos, devoluciones, etc.):** ya no se pierden `fechaDeEntrega`,
  `canalDeAtencionID` y `descuentoTexto`.
- **Corrección — Repartos:** cuando la consulta sale bien, responde `success: true`. Antes devolvía `false` aunque
  trajera datos.
- **Cambio — Proveedores/GetItem:** un proveedor que no existe responde `404`. Antes era `400`.

---

## Referencia rápida

### Encabezados

| Encabezado | Cuándo |
|---|---|
| `GrupoESI` | En todos los pedidos, salvo `api/Health` y la descarga de PDF. Si falta, responde `400`. |
| `Authorization: Bearer ...` o `GrupoESI-ApiKey` | Token del login o ApiKey (uno de los dos), en todo lo que no es login, versión, health o descarga de PDF. |
| `empresaID` / `sucursalID` | Opcionales. Si no se mandan, se usan los de la habilitación. |
| `X-Request-ID` (respuesta) | Referencia del pedido para soporte. |

### Errores

Todas las respuestas traen `success` y, si algo salió mal, `error` con:
- `code`: código numérico;
- `message`: el motivo;
- `error`: código en texto.

| Status | Cuándo | `error.code` / `error.error` habituales |
|---|---|---|
| 200 | Salió bien. **En los listados, "sin datos" y "página fuera de rango" también responden 200**, con `error` cargado. | 4025 `DATA_NOT_FOUND`, 7000 `PAGE_OUT_OF_RANGE` |
| 400 | Falta un dato o vino mal (parámetro, body, fecha, JSON). El `message` dice qué corregir. | 4041, 4002, 4151 `INVALID_PARAMETER` / `INVALID_JSON` |
| 401 | Token o ApiKey ausentes, vencidos o inválidos. Puede venir sin cuerpo; con un token dado de baja trae `error`. | 4013 `INVALID_TOKEN` |
| 403 | El usuario no tiene permiso para lo que pidió. | 4017 `UNAUTHORIZED` |
| 404 | No existe lo que se pidió (en los `GetItem`). | 4025 `DATA_NOT_FOUND` |
| 429 | Se superó el límite de solicitudes por minuto. Esperar lo que indica `Retry-After`. | `RATE_LIMIT_EXCEEDED` |
| 500 | Error interno. El `message` trae la referencia para soporte. | 5002 `INTERNAL_SERVER_ERROR` |

Recomendación: además de `success`, revisá si vino `error`. En los listados, un `200` con `error.code` 4025 quiere
decir "no hay resultados", no "falló".

### Paginación

Los listados reciben `pageNumber` (desde 1) y `pageSize`, y responden `paginacion` con:
- `totalElementos`;
- `totalPaginas`;
- `paginaActual`;
- `tamañoPagina`.

El `pageSize` se ajusta al máximo de la habilitación.
