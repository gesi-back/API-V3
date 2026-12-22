# Deploy de la API GESI V3

Cómo generar una versión de la API e instalarla o actualizarla en el IIS de un cliente.

El proceso tiene tres pasos:

1. **En la PC de desarrollo:** `Publicar.ps1` genera el zip de la versión.
2. **Manual:** se copia el zip al servidor del cliente.
3. **En el servidor del cliente:** `Instalar.ps1` instala o actualiza la API.

---

## 1. Generar la versión (PC de desarrollo)

Desde la carpeta raíz del repositorio:

```powershell
cd I:\Desarrollo\GESI.2026.V3\API
.\Publicar.ps1
```

El script:

- Verifica que no haya cambios sin commitear. El `App.config` local no cuenta, porque no va en el zip.
  Si hay cambios, se frena. Para publicar igual: `.\Publicar.ps1 -PermitirCambiosSinCommit` (queda indicado en el LEEME del zip).
- Compila en Release (`dotnet publish`).
- Genera en `Releases\`:
  - `API-GESI-V3_<versión>.zip`: la versión para instalar.
  - `API-GESI-V3_<versión>.txt`: versión, fecha, commit y cambios desde la versión anterior.

La carpeta `Releases\` está excluida de git.

### Número de versión

Se arma solo en cada compilación: `3.0.AAAAMMDD.HHmm` (por ejemplo `3.0.20261202.1030`).
Los dos primeros números se cambian a mano en `GESI.CORE.API.Web.V3.csproj` (`<InformationalVersion>`), solo ante cambios grandes.

La versión instalada se consulta con `GET /api/Version` (solo pide el encabezado `GrupoESI`).

### Contenido del zip

| Carpeta / archivo | Contenido | Al instalar |
|---|---|---|
| `Instalar.ps1` | Script de instalación | — |
| `LEEME.txt` | Versión, commit, cambios e instrucciones | — |
| `app\` | Binarios de la API y `logs\VisorDeLogs.html` | Se copian siempre |
| `configuracion-inicial\` | `App.config`, `appsettings.json` y `web.config` de ejemplo, sin datos reales | Solo se copian si no existen en el sitio |

**El zip nunca lleva la configuración de un cliente**: ni la cadena de conexión, ni la `SigningKey`, ni la ruta de secretos.

---

## 2. Copiar el zip al servidor

Copiar el zip al servidor del cliente y descomprimirlo en una carpeta **fuera del sitio**, por ejemplo `C:\Temp\API-GESI-V3_3.0.20261202.1030`.

---

## 3. Instalar o actualizar (servidor del cliente)

Abrir PowerShell **como administrador** en la carpeta donde se descomprimió el zip y ejecutar:

```powershell
powershell -ExecutionPolicy Bypass -File .\Instalar.ps1 -Destino "C:\inetpub\API-GESI" -UrlAPI "https://servidor/api-gesi"
```

| Parámetro | Obligatorio | Descripción |
|---|---|---|
| `-Destino` | Sí | Carpeta física del sitio en IIS |
| `-UrlAPI` | No | URL de la API. Si se indica, al final verifica que `/api/Version` responda con la versión instalada |
| `-CarpetaBackups` | No | Dónde guardar los backups. Por defecto `<Destino>_backups` |
| `-BackupsAConservar` | No | Cuántos backups se guardan. Por defecto 10 |
| `-SinBackup` | No | No hace backup (no recomendado) |
| `-SinConfirmar` | No | No pide confirmación antes de empezar |

### Qué hace

1. Muestra la versión instalada y la nueva, avisa si la nueva es más vieja y pide confirmación.
2. Detiene la API creando `app_offline.htm` en la carpeta del sitio. IIS libera los DLL sin tocar el pool.
3. Hace un backup comprimido de la instalación actual, sin la carpeta `logs`.
4. Copia los binarios.
5. Copia la configuración de ejemplo **solo si falta** (instalación nueva). Nunca pisa `App.config`, `appsettings.json` ni `web.config`.
6. En una instalación nueva genera una `SigningKey` propia para el `appsettings.json`.
7. Borra `app_offline.htm` y la API vuelve a levantar.
8. Con `-UrlAPI`, verifica que la API responda con la versión nueva.

Si la copia falla, restaura el backup automáticamente. Si tampoco puede restaurar algún archivo, lo informa
y deja la API detenida (con `app_offline.htm`) para que no corra con archivos mezclados.

---

## Primera instalación en un cliente nuevo

El script copia los archivos, pero **no crea el sitio en IIS**. La primera vez:

1. **Instalar el .NET 10 Hosting Bundle** en el servidor y reiniciar IIS (`iisreset`).
2. **Crear el pool de aplicaciones:**
   - Versión de .NET CLR: **Sin código administrado**.
   - Modo de canalización: **Integrada**.
3. **Crear el sitio o la aplicación** en IIS apuntando a la carpeta destino (por ejemplo `C:\inetpub\API-GESI`) y asignarle el pool del paso anterior.
4. **Ejecutar `Instalar.ps1`** con esa carpeta como `-Destino`. Copia la configuración de ejemplo y genera la `SigningKey`.
5. **Completar el `App.config`** del sitio: los valores `__COMPLETAR__` (cadena de conexión encriptada y `Pass`), igual que en la V2.
   Mientras falten, el script deja la API detenida con `app_offline.htm`.
6. **Borrar `app_offline.htm`** de la carpeta del sitio.
7. **Permisos:** el usuario del pool (`IIS AppPool\<nombre del pool>`) necesita permiso de **escritura** en la carpeta `logs` del sitio.
8. **Notificaciones de errores (opcional):** el archivo de secretos (`GESISecrets.dat`) con la URL y el `SharedSecret` del servicio de notificaciones.
   Por defecto se busca en `%LOCALAPPDATA%\GESI\GESISecrets.dat` del usuario del pool; otra ruta se indica en `appsettings.json` → `AppSettings:RutaSecrets`.
9. **Verificar:** `GET https://servidor/api-gesi/api/Version` con el encabezado `GrupoESI` tiene que devolver la versión instalada.

---

## PDF de comprobantes (Getpdf)

Desde la versión con links firmados, `Getpdf` ya **no devuelve la URL pública** del servidor web de PDFs (`FTPPDFs → Dominio`).
Devuelve un link a la propia API (`api/Pdf/Descargar`), firmado y con vencimiento, y la API baja el PDF del FTP.

- **Vencimiento:** `appsettings.json` → `Api:VencimientoLinksPDFMinutos` (60 por defecto; con `0` los links no vencen y solo dejan de valer si se cambia la `SigningKey`).
- **API detrás de un proxy:** si la dirección con la que llega el pedido a IIS no es la pública, indicarla en
  `appsettings.json` → `Api:UrlPublica` (ej. `https://api.cliente.com/API`). Si no, se usa la del pedido.
- **Clave de la firma:** sale de la `SigningKey`. Si se cambia, dejan de valer todos los links emitidos (y los tokens).
- **Cerrar el acceso público a los PDF:** una vez instalada esta versión, quitar el acceso anónimo a la carpeta de PDFs
  en el servidor web del `Dominio` (o al menos deshabilitar el listado de la carpeta). Antes, verificar que ningún otro
  sistema (ERP, mails automáticos) use esas URL públicas.
- Si `appsettings.json` no tiene esas claves (instalaciones anteriores), se usan los valores por defecto: no hace falta tocarlo.

---

## Volver a la versión anterior

Cualquiera de estas dos opciones:

- **Con el zip de la versión anterior:** ejecutar su `Instalar.ps1` como en una actualización.
- **Con el backup** (`<Destino>_backups\API-GESI-V3_backup_<fecha>_<versión>.zip`):
  1. Crear un archivo `app_offline.htm` en la carpeta del sitio.
  2. Descomprimir el backup sobre la carpeta del sitio, reemplazando los archivos.
  3. Borrar `app_offline.htm`.

---

## Logs

Están en la carpeta `logs` del sitio, con un archivo por semana (lleva la fecha del lunes, ej. `logAPI-ErrorSemana2026-12-07.txt`). Se borran solos a los 30 días de su última línea.

| Carpeta | Contenido |
|---|---|
| `logs\requests` | Una línea por solicitud: método, ruta, status, duración total, usuario, empresa, IP |
| `logs\info` | Líneas informativas de los endpoints |
| `logs\errors` | Errores |
| `logs\errors\timeout` | Timeouts |
| `logs\errors\detalle` | Detalle de cada solicitud con error: excepción completa y body recibido (contraseñas y tokens ocultos) |

Cada respuesta de la API trae el encabezado `X-Request-ID`, y en los errores 500 la referencia viene también en el mensaje.
Esa referencia figura en todas las líneas del log de esa solicitud.

### Visor de logs

`logs\VisorDeLogs.html` (también en `Herramientas\VisorDeLogs.html` del repositorio):

1. Abrirlo con doble clic en Edge, Chrome o Firefox. **No funciona con Internet Explorer.**
2. Tocar **Abrir carpeta logs**, elegir la carpeta `logs` del sitio y el día.

Muestra:

- las solicitudes con su duración;
- los errores;
- las demoras por endpoint (promedio, percentil 95 y máximo);
- al tocar una referencia, todo lo de esa solicitud, incluida la excepción y el body.

Los archivos se leen en el navegador: no se envían a ningún lado.
Si el servidor solo tiene Internet Explorer, copiar la carpeta `logs` a otra PC o abrirla por la red desde ahí.

Buscar una referencia sin el visor:

```powershell
Select-String -Path "C:\inetpub\API-GESI\logs\*\*.txt" -Pattern "5eb71b1fb29c"
```

---

## Problemas frecuentes

| Síntoma | Causa probable |
|---|---|
| `Instalar.ps1` no se ejecuta ("la ejecución de scripts está deshabilitada") | Ejecutarlo con `powershell -ExecutionPolicy Bypass -File .\Instalar.ps1 ...` como indica esta guía |
| "La API no liberó GESI.CORE.API.Web.V3.dll en 60 segundos" | La API no corre en IIS, o el pool no está en modo *in-process*. No se hizo ningún cambio |
| La API responde 503 después de instalar | Quedó `app_offline.htm` en la carpeta del sitio: falta completar el `App.config` o la instalación terminó con error |
| Error 500.19 o 500.30 al levantar | Falta el .NET 10 Hosting Bundle, o el pool no tiene "Sin código administrado" |
| No se generan logs | El usuario del pool no tiene permiso de escritura en la carpeta `logs` |
| La verificación final dice otra versión | La `-UrlAPI` apunta a otro sitio, o el navegador/proxy devolvió una respuesta anterior |
