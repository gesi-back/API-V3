# Reporte de pruebas — API GESI V3

**Fecha:** 20/11/2026
**Corrida:** `Resultados\20261120_160629` (carpeta de salida del proyecto de pruebas)
**Entorno:** API V3 local (`http://localhost:5015`, modo Development), base configurada en el `App.config`, empresa 1.
**Autenticación:** API Key.
**Alcance:** solo lecturas. Las escrituras (altas, modificaciones, bajas) no se ejecutaron.
**Comparación con la V2:** no se hizo (no hay `UrlV2` configurada).

> **Actualización 27/11/2026:**
> - Las 3 fallas de base de datos (2.A) están resueltas: se volvieron a probar y responden 200 con datos.
> - Nuevo endpoint `GET api/Maestros/Proveedores/GetSearchResults`: responde 200 con datos (hubo que dar `GRANT EXECUTE` sobre su procedimiento).
> - `Getpdf` resuelto (3.1), cuelgue al iniciar corregido (3.3) y los 500 ahora traen una referencia para ubicarlos en el log (3.6).
> - Quedan abiertas las secciones 2.B (Stock `GetItem`) y 2.C (PDF de Pedidos, Presupuestos y Remitos).

---

## 1. Resumen

| Resultado | Cantidad | Qué significa |
|---|---|---|
| OK | 105 | Respondió bien y con datos |
| Sin datos | 4 | Respondió bien, pero no hay datos en la base para lo pedido |
| **Fallas** | **11** | Ver sección 2 |
| Omitidas | 53 | 49 escrituras + 4 lecturas que necesitan un valor que no sale de ninguna lista (sección 4) |
| **Total** | **173** | Cubren los 162 endpoints del Swagger |

Las 11 fallas, agrupadas por causa:

| Causa | Fallas | ¿Hay que corregir la API? | Estado (27/11) |
|---|---|---|---|
| A. La base de datos no está actualizada para el Core V3 | 3 | No: hay que actualizar la base | **Resuelto** |
| B. El `GetItem` de Stock no encuentra comprobantes que existen | 4 | A confirmar: la API hace lo mismo que la V2; el problema está en el Core o en el procedimiento | Abierto |
| C. `Getpdf` de Pedidos, Presupuestos y Remitos no encuentra el PDF | 3 | No: la V3 busca igual que la V2; probablemente no hay esos PDF en el FTP | Abierto |
| D. La prueba estaba mal planteada | 1 | No: ya se corrigió la prueba | **Resuelto** |

---

## 2. Fallas

### A. Base de datos desactualizada (3)

El Core V3 (y también el Core V2, que usa los mismos nombres) llama a procedimientos que en esta base no existen o tienen otros parámetros. La API no tiene nada que corregir: hay que correr en la base los scripts de actualización del Core.

| # | Endpoint | Error | Procedimiento |
|---|---|---|---|
| 070 | `GET api/Maestros/Productos/GetHistorialDeCostos` | 500 | `usp_erp_CostosHistoricos_Get` existe, pero tiene menos parámetros de los que manda el Core: *"tiene demasiados argumentos"* |
| 094 | `GET api/Maestros/Zonas/GetList` | 500 | No existe `usp_erp_Zonas_Get` |
| 146 | `GET api/Ventas/Repartos/GetComprobantesNoAsignados` | 500 | No existe `usp_erp_FojaDeReparto_ComprobanteNoAsignados` |

**Para reproducir:**

```http
GET api/Maestros/Productos/GetHistorialDeCostos?pageNumber=1&pageSize=10&productoID=0&fechaDesde=2026-01-01&fechaHasta=2026-12-31 --> Solved
GET api/Maestros/Zonas/GetList?pageNumber=1&pageSize=10 --> Solved
GET api/Ventas/Repartos/GetComprobantesNoAsignados?fechadesde=2026-01-01&fechahasta=2026-12-31&pageNumber=1&pageSize=10 --> Solved
```

> Cada uno de estos 500 dispara la notificación remota a Grupo ESI. Hasta que se actualice la base, cualquier cliente que los llame genera avisos.

**Resuelto 27/11/2026:** la base se actualizó. Se volvieron a correr las pruebas de Productos (8 OK, incluido `GetHistorialDeCostos`), Zonas (OK, 12 zonas) y Repartos (3 OK, incluido `GetComprobantesNoAsignados`), sin fallas.

**Mismo tipo de problema, también resuelto:** el nuevo `GET api/Maestros/Proveedores/GetSearchResults` daba 500 con *"Se denegó el permiso EXECUTE en el objeto 'usp_erp_Proveedores_GetByExpresionDeBusqueda'"*. Se dio el permiso y ahora responde 200 con datos. **Al instalar el procedimiento en cada base de cliente, hay que dar el mismo `GRANT EXECUTE` al usuario de la API.**

---

### B. `GetItem` de Stock no encuentra comprobantes que existen (4)

Se toma el primer comprobante que devuelve el `GetList` y se lo pide por `GetItem`. Responde `200` con *"No se encontraron movimientos de stock"*.

| # | Endpoint | Clave usada (sale del `GetList`) | Comprobantes en la lista |
|---|---|---|---|
| 096 | `POST api/Stock/Comprobantes/Ajustes/GetItem` | comprobanteID 26, serie X, punto de venta 1, número 2462 | 646 |
| 099 | `POST api/Stock/Comprobantes/Egresos/GetItem` | comprobanteID 10, serie X, punto de venta 5, número 1527 | 839 |
| 102 | `POST api/Stock/Comprobantes/Ingresos/GetItem` | comprobanteID 9, serie X, punto de venta 102, número 1672 | 1209 |
| 108 | `POST api/Stock/Comprobantes/Transferencias/GetItem` | comprobanteID 11, serie X, punto de venta 90, número 7159 | 2334 |

**Para reproducir (Ajustes):**

```http
POST api/Stock/Comprobantes/Ajustes/GetItem
Content-Type: application/json

[ { "empresaID": 1, "comprobanteID": 26, "serie": "X", "puntoDeVentaID": 1, "numero": 2462, "tipoEntidad": "", "entidadID": 0 } ]   --> Solved
```

**Qué se verificó:**

- El mismo comprobante aparece en `GET api/Stock/Comprobantes/Ajustes/GetList?comprobanteID=26&fechaDesde=2026-11-10&fechaHasta=2026-11-10`: existe.
- Se probó la clave con `tipoEntidad` vacío, sin `tipoEntidad` y con `tipoEntidad` = espacio: en los tres casos no lo encuentra.
- La V3 hace lo mismo que la V2: fuerza la empresa de la sesión y llama a `MovimientosDeStockBLL.GetItem(claves, claseDeComprobante)` con la misma clase que usa el `GetList`. La firma de la DLL coincide.
- El Core manda la clave como tabla `dbo.ClavesComprobante` (con `TipoEntidad` y `EntidadID`) al procedimiento `usp_erp_MovimientosDeStock_GetByIDs`. El Core V2 usa el mismo procedimiento.

**Conclusión:** el problema está en el Core de Stock o en `usp_erp_MovimientosDeStock_GetByIDs`. Lo más probable es que el procedimiento también compare `TipoEntidad`/`EntidadID`, y que los comprobantes de stock tengan otro valor en esos campos. Para cerrarlo hace falta:

1. Revisar en la base qué compara `usp_erp_MovimientosDeStock_GetByIDs` y qué `TipoEntidad`/`EntidadID` tienen esos comprobantes.
2. Probar la misma clave en la V2: si también falla, es un problema heredado.

Los `GetItem` de Compras y de Ventas, con la clave armada de la misma forma, **sí** encuentran el comprobante.

---

### C. `Getpdf` de Pedidos, Presupuestos y Remitos (3)

| # | Endpoint | Comprobante | Respuesta | Tiempo |
|---|---|---|---|---|
| 131 | `POST api/Ventas/Comprobantes/Pedidos/Getpdf` | comprobanteID 34, serie X, punto de venta 17, número 1 | *"No se encontró el PDF en el servidor"* | 55,2 s |
| 136 | `POST api/Ventas/Comprobantes/Presupuestos/Getpdf` | comprobanteID 130, serie X, punto de venta 102, número 2816 | ídem | 53,1 s |
| 140 | `POST api/Ventas/Comprobantes/Remitos/Getpdf` | comprobanteID 117, serie R, punto de venta 12, número 696 | ídem | 53,9 s |

**Qué se verificó:**

- Facturas y Notas de Crédito **sí** encuentran su PDF (`F-E-0017-00000001-…pdf` y `C-X-0099-00000001-…pdf`).
- El subtipo que usa cada controller para armar el nombre del archivo es correcto: Pedidos `P`, Presupuestos `S`, Remitos `M`.
- Se probó con otros comprobantes de las mismas listas (sección 2.C.1): ninguno tiene PDF.

**Problema de rendimiento (aunque el PDF exista):** ver la sección 3.2.

#### 2.C.1 Prueba con otros comprobantes

Se probaron otros comprobantes de las mismas listas, de a uno:

| Tipo | Comprobantes probados | Con PDF | Tiempo por búsqueda |
|---|---|---|---|
| Pedidos | 4 (posiciones 0 a 3 de la lista) | 0 | ~56 s |
| Remitos | 3 (posiciones 0 a 2 de la lista) | 0 | ~56 s |
| Presupuestos | 1 | 0 | ~53 s |

Se comparó con la V2: arma el nombre del archivo exactamente igual (mismo método `DevolverJSONPDF`, mismos subtipos `P`, `S` y `M`). **No es un error de la V3.**

**Conclusión:** lo más probable es que en la carpeta del FTP no haya PDF de Pedidos, Presupuestos ni Remitos, o que el ERP los guarde con otro nombre. Para cerrarlo, revisar en la carpeta FTP de la empresa si hay archivos que empiecen con `P-`, `S-` o `M-`, y con qué formato de nombre.

---

### D. Prueba mal planteada (1) — corregida

| # | Endpoint | Respuesta |
|---|---|---|
| 072 | `GET api/Maestros/Productos/GetPrecios` | 400 *"No se especifico codigos a buscar"* |

El endpoint exige `codigos` o `fechamodificaciones`, igual que en la V2. La prueba no mandaba ninguno de los dos. Ya se corrigió: ahora manda `codigos={{ProductoID}}`.

---

## 3. Observaciones (no son fallas de las pruebas)

### 3.1 Los `Getpdf` cambiaron de GET a POST --> Solved

En el último commit, los 5 `Getpdf` pasaron a `[HttpPost]`. En la V2 eran `GET` (con las claves en el body). Un cliente que los llame como antes recibe **405**.

**Resuelto 25/11/2026:** los 5 `Getpdf` volvieron a `GET` con las claves en el body, igual que la V2, por compatibilidad. Además se agregó en cada controlador un `POST .../v3/GetPdf` con el mismo body y la misma respuesta, para clientes nuevos (un GET con body no lo admiten todos los clientes ni proxies). Probado con Facturas: GET 19,9 s y POST v3 19,0 s, ambos devuelven el link del PDF.

### 3.2 `Getpdf` es muy lento

| Caso | Tiempo |
|---|---|
| El PDF está (Facturas, Notas de Crédito) | 18 – 20 s por comprobante |
| El PDF no está | 53 – 57 s por comprobante |
| 2 facturas en una llamada (una con PDF y otra sin PDF) | **92 s** |

`DevolverJSONPDF` (en `MovimientosDeClientesMgr`) lista **la carpeta completa del FTP** con `GetListing` por cada búsqueda, y por cada comprobante hace hasta **dos** búsquedas (el prefijo normal y el `-CR-`). Con el máximo de 5 comprobantes por llamada son hasta 10 listados de la carpeta entera: unos 4 o 5 minutos, más de lo que espera cualquier cliente.

**Propuesta:** listar la carpeta **una sola vez por solicitud** y buscar los dos prefijos de todos los comprobantes sobre esa lista en memoria. Bajaría a unos 20 segundos por llamada, sin importar la cantidad de comprobantes.

### 3.3 La API a veces se cuelga al iniciar

En 2 de 4 arranques del día, el proceso quedó vivo pero sin escuchar el puerto y sin escribir nada en el log.

**Actualización 21/11/2026:** con el script `ProbarArranque.ps1` (10 arranques seguidos, log de .NET en nivel Debug):

| Desde dónde se ejecuta | Arranques OK | Tiempo |
|---|---|---|
| `I:\` (unidad de red `\\Servidor2008\ESI-DOCS`) | **3 de 10** | 3 a 11,5 s; los colgados no escriben nada en 30 s |
| Copia en disco local (`C:\`) | **10 de 10** | 2,9 s, siempre igual |

Una hora después, desde la misma unidad de red y con el mismo ejecutable: **26 de 26 OK** (unos 3 s). El cuelgue es **intermitente**.

**Actualización 24/11/2026 — causa encontrada y corregida.**

Se colgó dos veces (siempre el **primer arranque en frío**, después de un rato sin levantar la API) y `dotnet-stack` capturó las pilas (`ArranqueResultados\20261124_133616` y `20261124_133840`):

- 4 hilos atrapados en un bucle de recarga de configuración: `FileConfigurationProvider` → `ChangeToken.OnChangeTokenFired` → `Thread.Sleep` → recarga → se vuelve a disparar al instante (68 vueltas apiladas por hilo).
- Es la recarga automática de `appsettings*.json` (`reloadOnChange`, activa por defecto en .NET). Sobre la unidad de red, el aviso de "archivo cambiado" queda disparado para siempre y la API nunca termina de armar la configuración. Por eso el log quedaba vacío: el logger todavía no existía.
- No tiene relación con el Core, la base de datos ni el App.config.

| Tanda (24/11, desde `I:`) | Recarga de appsettings | Resultado |
|---|---|---|
| 13:36 | activa | colgado el intento 1 |
| 13:38 | activa | colgado el intento 1, los otros 9 OK |
| 13:40 | desactivada (variable de entorno) | 10 de 10 OK (2,9 s) |
| 13:48 | desactivada en `Program.cs` | 10 de 10 OK (3,3 s) |

**Corrección:** en `Program.cs`, antes de `CreateBuilder`, se desactiva la recarga (`DOTNET_hostBuilder__reloadConfigOnChange=false`, marcado `// NUEVO respecto de la V2`). Si se cambia el `appsettings.json` en IIS, hay que reciclar el pool; el App.config sigue teniendo su propio vigilante.

**Falta confirmar en frío:** las tandas OK se corrieron en caliente. Ejecutar a primera hora o tras 30-60 minutos sin levantar la API:
`.\ProbarArranque.ps1 -Exe "I:\Desarrollo\GESI.2026.V3\API\GESI.CORE.API.Web.V3\bin\Debug\net10.0\GESI.CORE.API.Web.V3.exe" -Veces 5`
Lo importante es el intento 1. Si se cuelga, las pilas quedan en `ArranqueResultados`.

**Igual se recomienda:** en IIS, publicar en una carpeta de disco local del servidor.

### 3.4 Endpoints lentos

| Endpoint | Tiempo |
|---|---|
| `GET api/Maestros/Productos/GetExistencias` | 8,3 s |
| `GET api/Maestros/Clientes/GetSaldos` | 5,9 s |
| Primer login (arranque en frío) | 3,4 s |

### 3.5 Paginación distinta entre los dos endpoints de existencias

- `GetExistencias` pagina por **fila** (producto × almacén): 10 filas por página, total 7699.
- `GetExistenciasConModificacionesDesdeFecha` pagina por **producto**: 10 productos por página, que pueden ser más filas (en la prueba, 20 filas de 10 productos en 3 almacenes).

Los dos son coherentes consigo mismos, pero un cliente que use los dos tiene que saberlo.

### 3.6 Detalle técnico de los errores 500

En las respuestas de esta corrida se ve el mensaje de SQL Server porque la API corría en modo **Development**.

**Corrección 27/11/2026:** al revisarlo se vio que en realidad **también en producción** se devolvía el error interno tal cual (en `ArmarError` se calculaba `esDesarrollo` pero no se usaba). Un cliente podía ver nombres de procedimientos, tablas o de la base. Además, ningún error traía un dato para ubicarlo en el log. Cambios:

- Cada solicitud recibe un identificador de 12 caracteres, que vuelve en el encabezado `X-Request-ID` (expuesto por CORS) y encabeza la línea del log de errores: `[4b5a8a646b8d] Endpoint: mensaje real`.
- En los **500**, fuera de Development, el mensaje es *"Error interno de la API. Informe esta referencia a soporte: 4b5a8a646b8d"*. En Development se muestra el error real más la referencia.
- La notificación remota incluye la referencia.
- Los 400, 403 y 404 no cambian: su mensaje le sirve al cliente. El JSON tiene los mismos campos que la V2.

Probado en Production y Development con un endpoint temporal que lanzaba un error (ya eliminado): la referencia de la respuesta coincide con la del log. Documentado en la guía del programador, sección 8.1.

---

## 4. Sin datos y omitidas

**Sin datos** (respondieron bien, la base no tiene datos para lo pedido):

| # | Endpoint |
|---|---|
| 033 | `GET api/Maestros/Cobradores/GetList` |
| 046 | `GET api/Maestros/CriteriosLogistica/GetList` |
| 093 | `GET api/Maestros/Vendedores/GetDescuentosXAplicacion` |
| 104 | `GET api/Stock/Comprobantes/TomaDeInventario/GetList` (2026-01-01 a 2026-12-31) |

**Omitidas por falta de un valor** (no sale de ninguna lista; se puede cargar en `configuracion.local.json` → `Valores`):

| # | Endpoint | Falta |
|---|---|---|
| 105 | `POST api/Stock/Comprobantes/TomaDeInventario/GetItem` | `ClaveTomaDeInventario` (la lista no trajo datos) |
| 111 | `GET api/Usuarios/GetNivelDeAcceso` | `AccesoID` |
| 112 | `GET api/Usuarios/GetOpcionesUtilizadas` | `UsuarioID` |
| 144 | `POST api/Ventas/Repartos/CompararProductos` | `ProductosAComparar` (body) |

**Omitidas por ser escrituras:** 49. Para probarlas hay que activar `EjecutarEscrituras` **en una base de prueba**.

---

## 5. Próximos pasos sugeridos

1. ~~Actualizar la base con los scripts del Core V3 y volver a correr las pruebas de la sección 2.A.~~ Hecho (27/11).
2. Revisar `usp_erp_MovimientosDeStock_GetByIDs` para la sección 2.B, y probar la misma clave en la V2.
3. Revisar en el FTP si existen PDF de Pedidos, Presupuestos y Remitos y con qué nombre (2.C).
4. ~~Decidir GET o POST para los `Getpdf` (3.1).~~ Hecho (25/11). Falta optimizar la búsqueda en el FTP (3.2).
5. Confirmar con arranques en frío la corrección del cuelgue al iniciar (3.3). Igual se recomienda publicar en IIS desde disco local.
6. Correr las pruebas con `UrlV2` configurada, para comparar cada respuesta con la V2 campo por campo.
7. Correr las escrituras en una base de prueba.

---

## 6. Cómo volver a correr las pruebas

1. Levantar la API V3.
2. Completar `GESI.CORE.API.Tests.V3/configuracion.local.json` (no se sube al repositorio).
3. Ejecutar `GESI.CORE.API.Tests.V3.exe` (o `dotnet run` en la carpeta del proyecto). Para correr solo algunas: `GESI.CORE.API.Tests.V3.exe Stock`.
4. Las respuestas de cada endpoint y el resumen quedan en `Resultados\<fecha_hora>`.
