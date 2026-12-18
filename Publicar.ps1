<#
.SYNOPSIS
    Publica la API GESI V3 y genera el zip de instalación / actualización en la carpeta Releases.

.DESCRIPTION
    1. Verifica que no haya cambios sin commitear (el App.config local no cuenta: no va en el zip).
    2. Hace el dotnet publish en Release.
    3. Arma el zip:
         Instalar.ps1             script de instalación (ver Deploy\Instalar.ps1)
         LEEME.txt                versión, commit, cambios e instrucciones
         app\                     binarios de la API, SIN archivos de configuración
         configuracion-inicial\   App.config, appsettings.json y web.config de ejemplo, sin datos reales.
                                  Instalar.ps1 los copia solo si el cliente no los tiene.
    4. Deja en Releases el zip y una copia del LEEME (API-GESI-V3_<versión>.zip / .txt).

.EXAMPLE
    .\Publicar.ps1
    .\Publicar.ps1 -PermitirCambiosSinCommit
#>
param(
    [switch]$PermitirCambiosSinCommit
)

$ErrorActionPreference = "Stop"

$raiz      = $PSScriptRoot
$proyecto  = Join-Path $raiz "GESI.CORE.API.Web.V3"
$deploy    = Join-Path $raiz "Deploy"
$releases  = Join-Path $raiz "Releases"
$nombreDll = "GESI.CORE.API.Web.V3.dll"

# Configuración propia de cada cliente: nunca va en app\ (se pisaría en cada actualización)
$archivosDeConfiguracion = @("App.config", "appsettings.json", "web.config")
# Archivos que no se distribuyen
$archivosExcluidos = @("appsettings.Development.json", "GESI.CORE.API.Web.V3.dll.config")

Write-Host ""
Write-Host "== Publicación de la API GESI V3 ==" -ForegroundColor Cyan

# ---------------------------------------------------------------- 1. Git
Push-Location $raiz
try {
    # No cuentan: el App.config local (no va en el zip) ni los .md (documentación, no se compilan)
    $cambios = @(git status --porcelain | Where-Object { $_ -notmatch 'App\.config"?$' -and $_ -notmatch '\.md"?$' })
    $commit  = (git rev-parse --short HEAD).Trim()
    $rama    = (git rev-parse --abbrev-ref HEAD).Trim()
}
finally {
    Pop-Location
}

if ($cambios.Count -gt 0) {
    if (-not $PermitirCambiosSinCommit) {
        Write-Host "Hay cambios sin commitear:" -ForegroundColor Red
        $cambios | ForEach-Object { Write-Host "    $_" }
        Write-Host "NO SE GENERÓ LA RELEASE: el zip se armaría con código que no está en git. Commitealos o usá -PermitirCambiosSinCommit." -ForegroundColor Red
        exit 1
    }
    Write-Host "Hay cambios sin commitear:" -ForegroundColor Yellow
    $cambios | ForEach-Object { Write-Host "    $_" }
    Write-Host "Se continúa igual (-PermitirCambiosSinCommit): queda indicado en el LEEME." -ForegroundColor Yellow
}

# ---------------------------------------------------------------- 2. Publish
$temporal      = Join-Path $env:TEMP ("PublicarAPI_" + [guid]::NewGuid().ToString("N").Substring(0, 8))
$salidaPublish = Join-Path $temporal "publish"

try {
    Write-Host "Compilando y publicando en Release..."
    dotnet publish $proyecto -c Release -o $salidaPublish -nologo -v q
    if ($LASTEXITCODE -ne 0) {
        Write-Host "NO SE GENERÓ LA RELEASE: falló el dotnet publish (ver los errores de compilación de arriba)." -ForegroundColor Red
        exit 1
    }

    $version = [System.Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $salidaPublish $nombreDll)).ProductVersion
    $version = $version.Split('+')[0]     # sin el hash del commit que agrega el SDK
    Write-Host "Versión: $version" -ForegroundColor Green

    # ------------------------------------------------------------ 3. Armado del zip
    $armado        = Join-Path $temporal "zip"
    $carpetaApp    = Join-Path $armado "app"
    $carpetaConfig = Join-Path $armado "configuracion-inicial"
    New-Item -ItemType Directory -Force $carpetaApp, $carpetaConfig | Out-Null

    # app\: todo el publish menos la configuración
    Copy-Item (Join-Path $salidaPublish "*") $carpetaApp -Recurse -Force
    foreach ($archivo in ($archivosExcluidos + $archivosDeConfiguracion)) {
        $ruta = Join-Path $carpetaApp $archivo
        if (Test-Path $ruta) { Remove-Item $ruta -Force }
    }

    # Visor de logs: queda en la carpeta logs del sitio, junto a los archivos que lee
    New-Item -ItemType Directory -Force (Join-Path $carpetaApp "logs") | Out-Null
    Copy-Item (Join-Path $raiz "Herramientas\VisorDeLogs.html") (Join-Path $carpetaApp "logs")

    # configuracion-inicial\web.config: el que genera el publish (no tiene datos del cliente)
    Copy-Item (Join-Path $salidaPublish "web.config") $carpetaConfig

    # configuracion-inicial\appsettings.json: el del proyecto, sin la SigningKey ni la RutaSecrets de esta PC
    $appsettings = [IO.File]::ReadAllText((Join-Path $salidaPublish "appsettings.json"))
    $appsettings = [regex]::Replace($appsettings, '("SigningKey"\s*:\s*")[^"]*(")', '${1}__GENERAR_EN_INSTALACION__${2}')
    $appsettings = [regex]::Replace($appsettings,
        ',([ \t]*//[^\r\n]*)?(\r?\n)([ \t]*)"RutaSecrets"\s*:\s*"(?:[^"\\]|\\.)*"',
        '${1}${2}${3}// "RutaSecrets": "D:\\GESI\\GESISecrets.dat"   (opcional: sin esta clave se usa %LOCALAPPDATA%\GESI\GESISecrets.dat del usuario del pool)')

    if (-not $appsettings.Contains("__GENERAR_EN_INSTALACION__") -or $appsettings -match '(?m)^[ \t]*"RutaSecrets"') {
        Write-Host "NO SE GENERÓ LA RELEASE: no se pudo limpiar el appsettings.json (SigningKey / RutaSecrets). Revisar el formato del archivo." -ForegroundColor Red
        exit 1
    }
    [IO.File]::WriteAllText((Join-Path $carpetaConfig "appsettings.json"), $appsettings, (New-Object System.Text.UTF8Encoding $false))

    # configuracion-inicial\App.config: plantilla sin conexión
    Copy-Item (Join-Path $deploy "Plantillas\App.config") $carpetaConfig

    # Script de instalación
    Copy-Item (Join-Path $deploy "Instalar.ps1") $armado

    # ------------------------------------------------------------ LEEME: cambios desde la versión anterior
    New-Item -ItemType Directory -Force $releases | Out-Null

    $anterior = Get-ChildItem $releases -Filter "API-GESI-V3_*.txt" | Sort-Object LastWriteTime | Select-Object -Last 1
    $commitAnterior = ""
    $versionAnterior = ""
    if ($anterior) {
        $lineaCommit = Select-String -Path $anterior.FullName -Pattern '^Commit:\s*(\S+)' | Select-Object -First 1
        if ($lineaCommit) { $commitAnterior = $lineaCommit.Matches[0].Groups[1].Value }
        $versionAnterior = $anterior.BaseName.Replace("API-GESI-V3_", "")
    }

    Push-Location $raiz
    try {
        if ($commitAnterior -ne "" -and $commitAnterior -ne $commit) {
            $tituloCambios = "CAMBIOS DESDE LA VERSIÓN $versionAnterior"
            $listaCambios = @(git log --pretty=format:"- %s (%h)" "$commitAnterior..HEAD")
        }
        elseif ($commitAnterior -eq $commit) {
            $tituloCambios = "CAMBIOS"
            $listaCambios = @("- Mismo commit que la versión $versionAnterior.")
        }
        else {
            $tituloCambios = "ÚLTIMOS CAMBIOS"
            $listaCambios = @(git log -15 --pretty=format:"- %s (%h)")
        }
    }
    finally {
        Pop-Location
    }

    $nombre = "API-GESI-V3_$version"
    $leeme = @"
API GESI V3 - versión $version
Fecha de publicación: $(Get-Date -Format "dd/MM/yyyy HH:mm")
Commit: $commit
Rama: $rama
$(if ($cambios.Count -gt 0) { "ATENCIÓN: se publicó con cambios sin commitear.`r`n" })
$tituloCambios
$($listaCambios -join "`r`n")

INSTALACIÓN O ACTUALIZACIÓN
1. Descomprimir el zip en una carpeta del servidor (no dentro de la carpeta del sitio).
2. Abrir PowerShell como administrador en esa carpeta y ejecutar:

     powershell -ExecutionPolicy Bypass -File .\Instalar.ps1 -Destino "C:\inetpub\API-GESI" -UrlAPI "https://servidor/api-gesi"

   -Destino  carpeta del sitio en IIS.
   -UrlAPI   (opcional) URL de la API, para verificar al final que responde con esta versión.

El script:
- Detiene la API con app_offline.htm, hace un backup comprimido de la instalación actual
  (en <Destino>_backups, sin la carpeta logs) y copia los binarios nuevos.
- No pisa la configuración del cliente: App.config, appsettings.json y web.config
  solo se copian si no existen (instalación nueva).
- En una instalación nueva genera una SigningKey propia para el appsettings.json y deja la API
  detenida hasta completar la conexión del App.config.
- Si la copia falla, restaura el backup.

VER LOS LOGS
Abrir <Destino>\logs\VisorDeLogs.html en el navegador y elegir la carpeta logs (no necesita internet).

VOLVER A LA VERSIÓN ANTERIOR
Ejecutar el Instalar.ps1 del zip de la versión anterior, o descomprimir el backup sobre la carpeta del sitio
(con la API detenida: crear un archivo app_offline.htm en la carpeta y borrarlo al terminar).
"@
    [IO.File]::WriteAllText((Join-Path $armado "LEEME.txt"), $leeme, (New-Object System.Text.UTF8Encoding $true))

    # ------------------------------------------------------------ 4. Zip
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $rutaZip = Join-Path $releases "$nombre.zip"
    if (Test-Path $rutaZip) {
        try { Remove-Item $rutaZip -Force }
        catch {
            Write-Host "NO SE GENERÓ LA RELEASE: no se pudo reemplazar $rutaZip (¿está abierto en otro programa?)." -ForegroundColor Red
            exit 1
        }
    }
    [IO.Compression.ZipFile]::CreateFromDirectory($armado, $rutaZip, [IO.Compression.CompressionLevel]::Optimal, $false)
    Copy-Item (Join-Path $armado "LEEME.txt") (Join-Path $releases "$nombre.txt") -Force

    $tamanoMB = [math]::Round((Get-Item $rutaZip).Length / 1MB, 1)
    Write-Host ""
    Write-Host "Listo: $rutaZip ($tamanoMB MB)" -ForegroundColor Green
    Write-Host "Notas: $(Join-Path $releases "$nombre.txt")"
}
finally {
    if (Test-Path $temporal) { Remove-Item $temporal -Recurse -Force }
}
