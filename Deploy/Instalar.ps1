<#
.SYNOPSIS
    Instala o actualiza la API GESI V3 en IIS, desde la carpeta donde se descomprimió el zip.

.DESCRIPTION
    - Detiene la API con app_offline.htm (IIS libera los DLL sin tocar el pool).
    - Hace un backup comprimido de la instalación actual (sin la carpeta logs).
    - Copia siempre los binarios de app\.
    - Copia los archivos de configuracion-inicial\ solo si no existen: nunca pisa la configuración del cliente.
    - En una instalación nueva genera una SigningKey propia en el appsettings.json.
    - Si la copia falla, restaura el backup.
    - Con -UrlAPI, verifica al final que /api/Version responda con la versión instalada.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\Instalar.ps1 -Destino "C:\inetpub\API-GESI" -UrlAPI "https://servidor/api-gesi"
#>
param(
    [Parameter(Mandatory = $true)][string]$Destino,
    [string]$UrlAPI = "",
    [string]$CarpetaBackups = "",
    [int]$BackupsAConservar = 10,
    [switch]$SinBackup,
    [switch]$SinConfirmar
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem

$origen     = $PSScriptRoot
$nombreDll  = "GESI.CORE.API.Web.V3.dll"
$marcaConfigPendiente = "__COMPLETAR__"
$Destino    = [IO.Path]::GetFullPath($Destino).TrimEnd('\')
if ($CarpetaBackups -eq "") { $CarpetaBackups = $Destino + "_backups" }
$rutaOffline = Join-Path $Destino "app_offline.htm"

function Get-VersionDll([string]$ruta) {
    $v = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($ruta).ProductVersion
    if ($v) { return $v.Split('+')[0] } else { return "desconocida" }
}

function Wait-DllLiberada([string]$ruta, [int]$segundos) {
    for ($i = 0; $i -lt $segundos; $i++) {
        try {
            $archivo = [IO.File]::Open($ruta, 'Open', 'ReadWrite', 'None')
            $archivo.Close()
            return $true
        }
        catch {
            Start-Sleep -Seconds 1
        }
    }
    return $false
}

function New-Backup([string]$carpeta, [string]$rutaZip) {
    $zip = [IO.Compression.ZipFile]::Open($rutaZip, 'Create')
    try {
        Get-ChildItem $carpeta -Recurse -File |
            Where-Object { $_.FullName -notlike "$carpeta\logs\*" -and $_.Name -ne "app_offline.htm" } |
            ForEach-Object {
                $relativa = $_.FullName.Substring($carpeta.Length + 1).Replace('\', '/')
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $_.FullName, $relativa, 'Optimal')
            }
    }
    finally {
        $zip.Dispose()
    }
}

# Restaura archivo por archivo, pisando cada uno. No se usa Expand-Archive: en PowerShell 5.1 borra primero
# todos los archivos existentes y, si después falla uno, los demás (App.config incluido) quedan borrados.
# Devuelve la lista de archivos que no se pudieron restaurar.
function Restore-Backup([string]$rutaZip, [string]$carpeta) {
    $fallidos = @()
    $zip = [IO.Compression.ZipFile]::OpenRead($rutaZip)
    try {
        foreach ($entrada in $zip.Entries) {
            if ($entrada.Name -eq "") { continue }   # entrada de carpeta
            $rutaArchivo = Join-Path $carpeta $entrada.FullName.Replace('/', '\')
            try {
                New-Item -ItemType Directory -Force (Split-Path $rutaArchivo) | Out-Null
                [IO.Compression.ZipFileExtensions]::ExtractToFile($entrada, $rutaArchivo, $true)
            }
            catch {
                $fallidos += $entrada.FullName
            }
        }
    }
    finally {
        $zip.Dispose()
    }
    return ,$fallidos
}

# ---------------------------------------------------------------- Validaciones
if (-not (Test-Path (Join-Path $origen "app\$nombreDll"))) {
    Write-Host "No se encontró app\$nombreDll junto al script. Ejecutarlo desde la carpeta donde se descomprimió el zip." -ForegroundColor Red
    exit 1
}

$esAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
               [Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $esAdmin) {
    Write-Host "Aviso: PowerShell no se está ejecutando como administrador; la copia en la carpeta del sitio puede fallar." -ForegroundColor Yellow
}

$versionNueva    = Get-VersionDll (Join-Path $origen "app\$nombreDll")
$dllActual       = Join-Path $Destino $nombreDll
$esActualizacion = Test-Path $dllActual
$versionActual   = if ($esActualizacion) { Get-VersionDll $dllActual } else { "" }

Write-Host ""
Write-Host "== Instalación de la API GESI V3 ==" -ForegroundColor Cyan
Write-Host "Destino:         $Destino"
if ($esActualizacion) {
    Write-Host "Versión actual:  $versionActual"
    Write-Host "Versión nueva:   $versionNueva"
    Write-Host "Backup en:       $(if ($SinBackup) { '(sin backup)' } else { $CarpetaBackups })"

    try {
        if ([version]$versionNueva -lt [version]$versionActual) {
            Write-Host "ATENCIÓN: la versión nueva es MÁS VIEJA que la instalada." -ForegroundColor Yellow
        }
    }
    catch { }   # versiones con formato no numérico: no se comparan
}
else {
    Write-Host "Instalación nueva, versión $versionNueva"
}

if (-not $SinConfirmar) {
    $respuesta = Read-Host "¿Continuar? (S/N)"
    if ($respuesta -notmatch '^[sS]') {
        Write-Host "Cancelado."
        exit 0
    }
}

New-Item -ItemType Directory -Force $Destino | Out-Null

# ---------------------------------------------------------------- 1. Detener la API
$rutaBackup = ""
if ($esActualizacion) {
    Write-Host "Deteniendo la API (app_offline.htm)..."
    Set-Content -Path $rutaOffline -Encoding UTF8 -Value "<html><body><h3>API GESI en actualización. Intente nuevamente en unos minutos.</h3></body></html>"

    if (-not (Wait-DllLiberada $dllActual 60)) {
        Remove-Item $rutaOffline -Force
        Write-Host "La API no liberó $nombreDll en 60 segundos. ¿Corre en IIS? No se hizo ningún cambio." -ForegroundColor Red
        exit 1
    }

    # ------------------------------------------------------------ 2. Backup
    if (-not $SinBackup) {
        Write-Host "Haciendo backup..."
        New-Item -ItemType Directory -Force $CarpetaBackups | Out-Null
        $rutaBackup = Join-Path $CarpetaBackups ("API-GESI-V3_backup_" + (Get-Date -Format "yyyyMMdd_HHmmss") + "_" + $versionActual + ".zip")
        try {
            New-Backup $Destino $rutaBackup
        }
        catch {
            if (Test-Path $rutaBackup) { Remove-Item $rutaBackup -Force }
            Remove-Item $rutaOffline -Force
            Write-Host "No se pudo hacer el backup: $($_.Exception.Message)" -ForegroundColor Red
            Write-Host "No se hizo ningún cambio; la API sigue con la versión $versionActual." -ForegroundColor Red
            exit 1
        }
        Write-Host "    $rutaBackup"

        # Se conservan solo los últimos backups
        Get-ChildItem $CarpetaBackups -Filter "API-GESI-V3_backup_*.zip" |
            Sort-Object LastWriteTime -Descending |
            Select-Object -Skip $BackupsAConservar |
            Remove-Item -Force
    }
}

# ---------------------------------------------------------------- 3. Copia de binarios
try {
    Write-Host "Copiando archivos..."
    & robocopy (Join-Path $origen "app") $Destino /E /R:5 /W:2 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy terminó con el código $LASTEXITCODE" }

    # ------------------------------------------------------------ 4. Configuración inicial (solo lo que falta)
    foreach ($archivo in Get-ChildItem (Join-Path $origen "configuracion-inicial") -File) {
        $rutaDestino = Join-Path $Destino $archivo.Name
        if (Test-Path $rutaDestino) {
            Write-Host "    Se conserva el $($archivo.Name) del cliente."
        }
        else {
            Copy-Item $archivo.FullName $rutaDestino
            Write-Host "    Se copió el $($archivo.Name) de ejemplo." -ForegroundColor Yellow
        }
    }

    # SigningKey propia de esta instalación
    $rutaAppsettings = Join-Path $Destino "appsettings.json"
    if (Test-Path $rutaAppsettings) {
        $texto = [IO.File]::ReadAllText($rutaAppsettings)
        if ($texto.Contains("__GENERAR_EN_INSTALACION__")) {
            $bytes = New-Object byte[] 48
            [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
            $clave = ([BitConverter]::ToString($bytes) -replace '-', '').ToLower()
            [IO.File]::WriteAllText($rutaAppsettings, $texto.Replace("__GENERAR_EN_INSTALACION__", $clave), (New-Object System.Text.UTF8Encoding $false))
            Write-Host "    Se generó una SigningKey nueva para esta instalación."
        }
    }
}
catch {
    Write-Host "ERROR al copiar: $($_.Exception.Message)" -ForegroundColor Red

    if ($rutaBackup -ne "") {
        Write-Host "Restaurando el backup..." -ForegroundColor Yellow
        $fallidos = Restore-Backup $rutaBackup $Destino
        if ($fallidos.Count -gt 0) {
            # La instalación quedó a medias: la API sigue detenida para que no corra con DLL mezclados
            Write-Host "No se pudieron restaurar estos archivos:" -ForegroundColor Red
            $fallidos | ForEach-Object { Write-Host "    $_" -ForegroundColor Red }
            Write-Host "La API queda detenida (app_offline.htm). Descomprimir a mano $rutaBackup sobre $Destino y borrar $rutaOffline." -ForegroundColor Red
            exit 1
        }
        Write-Host "Se restauró la versión $versionActual." -ForegroundColor Yellow
    }
    if (Test-Path $rutaOffline) { Remove-Item $rutaOffline -Force }
    exit 1
}

# ---------------------------------------------------------------- 5. Configuración pendiente
$rutaAppConfig = Join-Path $Destino "App.config"
if ((Test-Path $rutaAppConfig) -and ([IO.File]::ReadAllText($rutaAppConfig).Contains($marcaConfigPendiente))) {
    if (-not (Test-Path $rutaOffline)) {
        Set-Content -Path $rutaOffline -Encoding UTF8 -Value "<html><body><h3>API GESI pendiente de configuración.</h3></body></html>"
    }
    Write-Host ""
    Write-Host "FALTA CONFIGURAR: completar en $rutaAppConfig los valores $marcaConfigPendiente" -ForegroundColor Yellow
    Write-Host "(cadena de conexión encriptada y Pass). La API queda detenida: al terminar, borrar $rutaOffline" -ForegroundColor Yellow
    exit 0
}

# ---------------------------------------------------------------- 6. Volver a levantar la API
if (Test-Path $rutaOffline) { Remove-Item $rutaOffline -Force }
Write-Host "API instalada: versión $versionNueva" -ForegroundColor Green

# ---------------------------------------------------------------- 7. Verificación
if ($UrlAPI -ne "") {
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $urlVersion = $UrlAPI.TrimEnd('/') + "/api/Version"
    Write-Host "Verificando $urlVersion ..."

    $respuesta = $null
    for ($intento = 1; $intento -le 6 -and $null -eq $respuesta; $intento++) {
        try {
            # /api/Version no pide token; solo controla que venga el encabezado GrupoESI
            $respuesta = Invoke-RestMethod $urlVersion -Headers @{ GrupoESI = "verificacion-instalacion" } -TimeoutSec 30
        }
        catch {
            Start-Sleep -Seconds 5
        }
    }

    if ($null -eq $respuesta) {
        Write-Host "La API no respondió. Revisar el sitio en IIS y el log en $Destino\logs." -ForegroundColor Red
        exit 1
    }
    elseif ($respuesta.version -eq $versionNueva) {
        Write-Host "OK: la API responde con la versión $($respuesta.version)." -ForegroundColor Green
    }
    else {
        Write-Host "La API responde con la versión $($respuesta.version), se esperaba $versionNueva. ¿La URL corresponde a este sitio?" -ForegroundColor Yellow
        exit 1
    }
}

exit 0   # sin esto, el código de salida sería el de robocopy (1 o 2 también son copias correctas)
