# Pendientes

| # | Cliente | Pendiente | Estado |
|---|---|---|---|
| 1 | Ricart | Modificar stocks máximos y mínimos por producto y depósito desde la API | Pendiente |
| 2 | Ricart | Dar de alta artículos nuevos y modificar los existentes desde la API | Pendiente (a confirmar con Ricart: los endpoints ya existen) |

## 1. Ricart: stocks máximos y mínimos por producto y depósito

- En el Core, los mínimos y máximos por depósito están en `cDefinicionesXAlmacen` (`MinimoU1`, `MinimoU2`,
  `MaximoU1`, `MaximoU2`) dentro de `cProducto.DefinicionesXAlmacen`.
- Hoy solo se leen: `api/Maestros/Productos/GetList` y `GetItem` las devuelven con `definicionesporalmacen=S`.
  El Core no tiene un método para grabarlas (`ProductosDAL` solo las lee).
- Falta:
  - [ ] Core: método (BLL + DAL + SP) para grabar mínimos y máximos por producto y depósito.
  - [ ] API: endpoint para actualizarlos (por ejemplo `PUT api/Maestros/Productos/DefinicionesPorAlmacen/Update`,
        con una lista de producto + depósito + mínimos y máximos).
  - [ ] Definir con Ricart: unidad 1, unidad 2 o ambas; qué pasa si el depósito no tiene definición
        (alta o error); máximo de ítems por llamada.

## 2. Ricart: alta y modificación de artículos

- Ya existen en la API:
  - `POST api/Maestros/Productos/Create`: alta (hasta 10 por llamada).
  - `PUT api/Maestros/Productos/Update`: modificación completa (hasta 10 por llamada).
  - `PATCH api/Maestros/Productos/update-partial`: modificación de algunos campos.
- Falta:
  - [ ] Confirmar con Ricart si con esto alcanza o si necesitan algo más (campos, cantidad por llamada).
  - [ ] Probar los tres endpoints con datos reales en una base de prueba.
  - [ ] Documentar en Swagger los campos obligatorios y un ejemplo de cuerpo para el alta.
