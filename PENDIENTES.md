# Pendientes

| # | Cliente | Pendiente | Estado |
|---|---|---|---|
| 1 | Ricart | Modificar stocks máximos y mínimos por producto y depósito desde la API | Hecho, falta probar con datos reales |
| 2 | Ricart | Dar de alta artículos nuevos y modificar los existentes desde la API | Pendiente (a confirmar con Ricart: los endpoints ya existen) |
| 3 | General | Datos del maestro del producto (marca, línea, rubro, etc.) en el detalle de los comprobantes | Esperando el cambio en el Core |

## 1. Ricart: stocks máximos y mínimos por producto y depósito

- Core: `ProductosBLL.SaveDefinicionesXAlmacen` (alta o reemplazo de la definición, réplica en otras empresas,
  auditoría, máximo 50 por llamada). SP `usp_erp_ProductosYAlmacenes_Save`.
- API: `PUT api/Maestros/Productos/DefinicionesPorAlmacen/Update`, con una lista de `cDefinicionesXAlmacen`
  (producto, almacén, mínimos y máximos en unidad 1 y 2, sección y ubicación). Devuelve un resultado por definición.
- Para consultarlas: `GetList` / `GetItem` con `definicionesporalmacen=S`.
- Falta:
  - [ ] Probar el endpoint con datos reales en una base de prueba (alta, modificación, rechazos).
  - [ ] Pasarle a Ricart la documentación de Swagger. Ojo: se reemplazan todos los campos de la definición
        (un mínimo o máximo que no se envía queda vacío).
## 2. Ricart: alta y modificación de artículos

- Ya existen en la API:
  - `POST api/Maestros/Productos/Create`: alta (hasta 10 por llamada).
  - `PUT api/Maestros/Productos/Update`: modificación completa (hasta 10 por llamada).
  - `PATCH api/Maestros/Productos/update-partial`: modificación de algunos campos.
- Falta:
  - [ ] Confirmar con Ricart si con esto alcanza o si necesitan algo más (campos, cantidad por llamada).
  - [ ] Probar los tres endpoints con datos reales en una base de prueba.
  - [ ] Documentar en Swagger los campos obligatorios y un ejemplo de cuerpo para el alta.

## 3. Datos del maestro del producto en el detalle de los comprobantes

- Criterio acordado:
  - Lo que es del renglón queda suelto en el detalle (`DescripcionItem`, `DescripcionU1`, `DescripcionU2`,
    cantidad, precio, etc.): es la foto de lo que se facturó y no cambia si después se modifica el producto.
  - Los atributos del maestro van en un objeto aparte dentro de cada renglón, por ejemplo
    `producto: { marcaID, marca, lineaID, linea, rubroID, rubro, ... }`: muestran el producto como está hoy.
- Cómo armarlo:
  - Un objeto chico (códigos y descripciones), no el `cProducto` completo (trae precios, stock, imágenes).
  - El mismo tipo para el detalle de ventas, compras y pedidos.
  - Opcional, con un parámetro tipo `incluirDatosProducto=S`, para no hacer más pesado ni más lento el detalle.
  - Una sola consulta por comprobante o página: juntar los `productoID` de todos los renglones y traerlos de una
    vez, no un `GetItem` por renglón.
  - Los campos que ya existen no cambian (compatibilidad con la V2); solo se agrega la propiedad nueva.
- Falta:
  - [ ] Core: agregar marca, línea, etc. al producto.
  - [ ] API: crear el objeto y el parámetro en los detalles de comprobantes y documentarlo en Swagger.
