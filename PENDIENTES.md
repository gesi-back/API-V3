# Pendientes

| # | Cliente | Pendiente | Estado |
|---|---|---|---|
| 1 | Ricart | Dar de alta artículos nuevos y modificar los existentes desde la API | Pendiente (a confirmar con Ricart: los endpoints ya existen) |
| 2 | General | `GetComprobantesPendientes` lento en remoto (trae todos los pendientes y pagina en memoria) | Pendiente (definir solución) |
| 3 | General | Pedidos simultáneos atendidos en fila | Pendiente (probar el mínimo de hilos) |
| 4 | General | `NOVEDADES.md`: registro de cambios para los integradores, visible en Swagger | Pendiente (falta el aviso en Publicar) |
| 5 | General | Endpoint de ventas por producto (filtros por fechas, proveedor, empresa y sucursal; notas de crédito descontadas o aparte) | Hecho `GET api/Ventas/Reportes/VentasPorProducto` (31/12/2026). Falta: probar con datos, filtro por sucursal |
| 6 | General | Actualización de `divisaID` al actualizar los costos por proveedor: verificar el impacto en los precios de venta | Pendiente (revisar en el Core) |
| 7 | General | Alta de facturas de compra por API | Pendiente |
| 8 | General | Generar el PDF de los comprobantes desde la API | Pendiente (definir con el Core) |

## 1. Ricart: alta y modificación de artículos

- Ya existen en la API:
  - `POST api/Maestros/Productos/Create`: alta (hasta 10 por llamada).
  - `PUT api/Maestros/Productos/Update`: modificación completa (hasta 10 por llamada).
  - `PATCH api/Maestros/Productos/update-partial`: modificación de algunos campos.
- Falta:
  - [ ] Confirmar con Ricart si con esto alcanza o si necesitan algo más (campos, cantidad por llamada).
  - [ ] Probar los tres endpoints con datos reales en una base de prueba.
  - [ ] Documentar en Swagger los campos obligatorios y un ejemplo de cuerpo para el alta.

## 2. `GetComprobantesPendientes` lento en remoto

- Local ~400 ms, remoto ~3,6 s con la misma base.
- El SP `usp_erp_MovimientosDeClientes_Get` devuelve todos los pendientes desde el 01/01/2000; la API ordena y pagina
  en memoria (`MovimientosDeClientesMgr.GetList`). Con más distancia entre la API y SQL, el volumen se nota mucho.
- Primero medir: el tiempo del Mgr en la línea de `logs\info`. Si es cercano al total, el tiempo está en el SP y el traslado.
- Opciones:
  - [ ] Caché corta (30–60 s) de la lista completa en el Mgr, por empresa, sucursal y filtros: solo la página 1 consulta.
  - [ ] Paginación en el SP (`@intPageNumber` / `@intPageSize` opcionales con `OFFSET/FETCH` y `COUNT(*) OVER()`):
        es acceso a datos, no regla de negocio. Toca el SP y el DAL del Core.

## 3. Pedidos simultáneos atendidos en fila

- Ni la API ni el Core tienen `lock` en las consultas; todo el acceso a SQL es sincrónico. La causa más probable es
  que el servidor arranca con pocos hilos y los agrega de a uno cada medio segundo.
- Prueba sin recompilar: en `GESI.CORE.API.Web.V3.runtimeconfig.json` del sitio, dentro de `"configProperties"`,
  agregar `"System.Threading.ThreadPool.MinThreads": 64`, reiniciar el pool y correr el script de 8 pedidos en paralelo.
- Falta:
  - [ ] Probar en el servidor y mirar el CPU durante la prueba (si está al 100%, el problema es otro).
  - [ ] Si mejora: pasarlo a `Program.cs` (`ThreadPool.SetMinThreads`), porque `Publicar.ps1` pisa el runtimeconfig.

## 4. `NOVEDADES.md` para los integradores

- Un archivo en el repo con una entrada por versión (Nuevo / Cambio / Corrección / Incompatible), escrito para quien
  usa la API, no con los títulos de los commits.
- Falta:
  - [x] Crear `NOVEDADES.md` con lo hecho en la V3 (hecho el 29/12/2026). Mantenerlo al día con cada cambio visible para los integradores.
  - [x] Mostrar las novedades en la descripción de Swagger (sección 12 de la guía; cada instalación ve las de su versión).
  - [ ] Que `Publicar.ps1` avise si hay commits nuevos sin entrada en `NOVEDADES.md` (el archivo ya va en el zip, en `Documentacion\`).

## 5. Endpoint de ventas por producto

- Devolver las cantidades e importes vendidos de cada producto.
- Filtros:
  - fecha desde y fecha hasta;
  - proveedor;
  - empresa y sucursal.
- Notas de crédito: que se puedan pedir **descontadas** de las ventas o **informadas aparte** (por ejemplo, un parámetro S/N).
- **31/12/2026:** el Core agregó `cVentaResumenPorProductoManager` (SP `usp_erp_Ventas_ResumenPorProducto_Get`) y se armó
  `GET api/Ventas/Reportes/VentasPorProducto` (empresa de la sesión, fechas obligatorias, proveedor opcional). Devuelve vendido,
  notas de crédito y neto por separado, así que el cliente elige descontadas o aparte sin parámetro S/N.
- Falta:
  - [ ] Probar con datos reales (no se probó: necesita credenciales y el SP en la base).
  - [ ] Filtro por sucursal: el SP y el Core no lo reciben.
  - [ ] En el Core, `cVentaResumenPorProductoDAL` no asigna `mintTimeOutSegundos` (queda en 0 = sin límite) ni `mstrPrefijoSP`.
  - [ ] En el Core, el registro por convención de `AddGesiERPVentas` no toma el manager ni el DAL (la API los registra a mano).
- Falta definir:
  - [ ] Qué comprobantes cuentan como venta (facturas, notas de débito, ¿remitos?) y en qué unidades e importes (con o sin impuestos, divisa).
  - [ ] Si "proveedor" es el proveedor habitual del producto o el de cada compra.
  - [ ] Si la empresa y la sucursal son filtros o salen de la sesión (`empresaID` / `sucursalID`), y si se puede pedir más de una.
  - [ ] Método en el BLL del Core, endpoint en la API (ruta y respuesta paginada) y entrada en `NOVEDADES.md`.

## 6. `divisaID` al actualizar los costos por proveedor

- Endpoint: `PUT api/Maestros/Productos/Costos/Update`. La API ya pasa `divisaID` de cada costo al Core
  (`ProductosMgr.ConvertirUpdateACostoProductoProveedor`).
- En el Core (`ProductosBLL.ActualizarCostosPorProveedor`): la divisa se toma del request si viene (> 0), si no la que
  ya tenía el registro, si no la predeterminada; la cotización se calcula con esa divisa y la fecha actual.
- Lo que hay que verificar:
  - [ ] El costo neto se calcula sobre el costo bruto **sin** aplicar la cotización, y si el proveedor es el
        predeterminado se copia tal cual al costo del producto (`objProducto.Costo = CostoNeto`). No vi que se actualice
        la divisa del costo del producto (`CostoDivisaID`). Si el costo viene en dólares y el producto está en pesos, el
        costo del producto y los precios que se recalculan con él (`ActualizarPreciosPorCosto`) podrían quedar con el
        importe en dólares tomado como pesos.
  - [ ] Ídem para subproductos, dependientes e insumos que heredan el costo (copian la cotización, revisar la divisa).
  - [ ] Probar en una base de prueba: un producto con costo en pesos, actualizarle el costo con otra divisa y comparar
        costo, `CostoDivisaID` y precios de venta antes y después.
  - [ ] Si cambia el comportamiento visible para los integradores: entrada en `NOVEDADES.md`.

## 7. Alta de facturas de compra por API

- Hoy `FacturasCompras` solo tiene `GetList` y `GetItem`. El único alta de compras es `POST api/Compras/Comprobantes/OrdenesDeCompra/Create`.
- `MovimientosDeProveedoresMgr.Create` ya es genérico (llama a `MovimientosProveedoresBLL.Save`, fuerza la empresa de la
  sesión y graba de a uno con `lock`), así que el endpoint sería `POST .../FacturasCompras/Create` reutilizándolo.
- Falta:
  - [ ] Confirmar que `MovimientosProveedoresBLL.Save` del Core soporta facturas (impuestos, percepciones, retenciones,
        imputación a órdenes de compra/remitos, CAI/CAE del proveedor, número de comprobante del proveedor).
  - [ ] Validar la clase de comprobante (que no se pueda grabar otra clase desde este endpoint).
  - [ ] Permisos, documentación en Swagger con un ejemplo de body y entrada en `NOVEDADES.md`.
  - [ ] Evaluar si después se agregan notas de crédito y débito de compra con el mismo esquema.

## 8. Generar el PDF de los comprobantes desde la API

- Hoy `Getpdf` / `v3/GetPdf` (Facturas, NotasDeCredito, Pedidos, Presupuestos y Remitos de ventas) **no generan** el PDF:
  buscan en el FTP de la empresa el archivo que ya subió el ERP y devuelven un link firmado. Si el ERP todavía no lo
  subió, responden "No se encontró el PDF en el servidor, reintente nuevamente".
- La idea es que la API pueda armar el PDF cuando no existe (o siempre), sin depender del ERP.
- Falta definir:
  - [ ] Con qué se arma: ¿hay en el Core un generador de PDF/reportes reutilizable o hay que hacerlo (diseño, logo, QR de AFIP, CAE)?
  - [ ] Qué comprobantes (ventas; ¿también compras y cobros?).
  - [ ] Si se sube al FTP para que el link siga funcionando igual, o se devuelve directo.
  - [ ] Endpoint (¿mismo `v3/GetPdf` con un parámetro para generarlo si falta?) y entrada en `NOVEDADES.md`.
