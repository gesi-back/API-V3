# Pendientes

| # | Cliente | Pendiente | Estado |
|---|---|---|---|
| 1 | Ricart | Dar de alta artículos nuevos y modificar los existentes desde la API | Pendiente (a confirmar con Ricart: los endpoints ya existen) |
| 2 | General | `GetComprobantesPendientes` lento en remoto (trae todos los pendientes y pagina en memoria) | Pendiente (definir solución) |
| 3 | General | Pedidos simultáneos atendidos en fila | Pendiente (probar el mínimo de hilos) |
| 4 | General | GetItem de productos: exigir que el código devuelto sea el pedido (descripciones cortas) | Pendiente (opcional, revisar el SP) |
| 5 | General | `NOVEDADES.md`: registro de cambios para los integradores, visible en Swagger | Pendiente |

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

## 4. GetItem de productos: coincidencia exacta del código

- Ya está: un `productoID` de más de 14 caracteres o con comas se rechaza con 400 (`ProductosMgr.GetItem`).
- Una descripción corta y sin comas (ej. `TORNILLO`) pasa la validación y llega al SP.
- Falta:
  - [ ] Opcional: exigir que el código devuelto sea el pedido (404 si no). Ojo: deja de encontrar por código de barras
        o código adicional, si el SP lo hace y algún cliente lo usa así. Revisar el SP antes.

## 5. `NOVEDADES.md` para los integradores

- Un archivo en el repo con una entrada por versión (Nuevo / Cambio / Corrección / Incompatible), escrito para quien
  usa la API, no con los títulos de los commits.
- Falta:
  - [ ] Crear `NOVEDADES.md` con lo hecho en la V3.
  - [ ] Mostrar las últimas versiones en la descripción de Swagger (cada instalación ve las de su versión).
  - [ ] Que `Publicar.ps1` lo copie en el zip y avise si hay commits nuevos sin entrada en `NOVEDADES.md`.
