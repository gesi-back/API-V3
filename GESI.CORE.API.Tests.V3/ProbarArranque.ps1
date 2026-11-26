<#
  Prueba de arranque de la API: la levanta varias veces seguidas y mide cuántas veces se cuelga.

  Uso (desde PowerShell, parado en la carpeta GESI.CORE.API.Tests.V3):
    .\ProbarArranque.ps1 -Exe "I:\Desarrollo\GESI.2026.V3\API\GESI.CORE.API.Web.V3\bin\Debug\net10.0\GESI.CORE.API.Web.V3.exe" -Veces 30 -Alternar

  Parámetros:
    -Exe       ejecutable de la API (el de la unidad de red).
    -Veces     cantidad de arranques (por defecto 10).
    -Espera    segundos máximos para considerar que arrancó (por defecto 30).
    -Puerto    puerto donde se levanta (por defecto 5019).
    -Alternar  copia la carpeta del ejecutable a disco local (%TEMP%\GESI.Arranque\bin) y alterna:
               intentos impares desde la RED, pares desde LOCAL. Así se comparan los dos en las mismas condiciones.
    -SinTraza  no activa la traza del host de .NET (por si la traza cambia el comportamiento).
    -SinRecargaConfig  desactiva la recarga automática de appsettings*.json (DOTNET_hostBuilder__reloadConfigOnChange=false).
                       Sirve para ejecutables compilados antes del 24/11/2026; los nuevos ya la desactivan en Program.cs.

  Cada intento:
    1. Arranca la API con el log de .NET en nivel Debug y la traza del host (COREHOST_TRACE), sin tocar el código.
    2. Espera hasta -Espera segundos a que responda /swagger/v1/swagger.json.
    3. Si responde, la cierra y borra sus logs. Si no, la marca como COLGADA y guarda:
         intento_NN.log            log de la API
         intento_NN_host.txt       traza del host (.NET antes del Main: runtime y DLLs que resuelve)
         intento_NN_modulos.txt    DLLs que el proceso tenía cargadas al colgarse (en orden de carga)
         intento_NN_pilas.txt      pilas de llamadas (si está instalado dotnet-stack)
         intento_NN.dmp            volcado de memoria (si está instalado dotnet-dump; ~100-300 MB)

  Los resultados quedan en ArranqueResultados\<fecha_hora>.
#>
param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [int]$Veces = 10,
    [int]$Espera = 30,
    [int]$Puerto = 5019,
    [switch]$Alternar,
    [switch]$SinTraza,
    [switch]$SinRecargaConfig
)

if (-not (Test-Path $Exe)) { Write-Host "No existe el ejecutable: $Exe" -ForegroundColor Red; exit 1 }

$carpeta = Join-Path $PSScriptRoot ("ArranqueResultados\" + (Get-Date -Format "yyyyMMdd_HHmmss"))
New-Item -ItemType Directory -Force $carpeta | Out-Null

# Trabajo local: la traza del host se escribe en disco local para no agregar tráfico de red
$local = Join-Path $env:TEMP "GESI.Arranque"
New-Item -ItemType Directory -Force (Join-Path $local "trazas") | Out-Null

# Copia local del ejecutable para comparar red contra local
$exeLocal = $null
if ($Alternar) {
    $binLocal = Join-Path $local "bin"
    Write-Host "Copiando la API a disco local ($binLocal)..."
    robocopy (Split-Path $Exe) $binLocal /MIR /NFL /NDL /NJH /NJS /NP | Out-Null
    $exeLocal = Join-Path $binLocal (Split-Path $Exe -Leaf)
}

# El proceso hijo hereda estas variables
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ASPNETCORE_URLS = "http://localhost:$Puerto"
$env:Logging__LogLevel__Default = "Debug"
$env:Logging__LogLevel__Microsoft = "Debug"
if (-not $SinTraza) { $env:COREHOST_TRACE = "1"; $env:COREHOST_TRACE_VERBOSITY = "4" }
if ($SinRecargaConfig) { $env:DOTNET_hostBuilder__reloadConfigOnChange = "false" } else { Remove-Item Env:DOTNET_hostBuilder__reloadConfigOnChange -ErrorAction SilentlyContinue }

$dotnetStack = Get-Command dotnet-stack -ErrorAction SilentlyContinue
$dotnetDump = Get-Command dotnet-dump -ErrorAction SilentlyContinue
$resultados = @()

Write-Host "API: $Exe"
if ($Alternar) { Write-Host "Copia local: $exeLocal (intentos pares)" }
Write-Host "Intentos: $Veces  |  Espera máxima: $Espera s  |  Puerto: $Puerto  |  Traza del host: $(if ($SinTraza) { 'no' } else { 'sí' })  |  Recarga de appsettings: $(if ($SinRecargaConfig) { 'desactivada por el script' } else { 'la que defina la API (desde el 24/11 viene desactivada en Program.cs)' })"
Write-Host "dotnet-stack: $(if ($dotnetStack) { 'instalado' } else { 'NO instalado' })  |  dotnet-dump: $(if ($dotnetDump) { 'instalado' } else { 'NO instalado (dotnet tool install --global dotnet-dump)' })"
Write-Host "Inicio: $(Get-Date -Format 'dd/MM/yyyy HH:mm:ss')"
Write-Host ""

for ($i = 1; $i -le $Veces; $i++) {
    if ($Alternar -and ($i % 2 -eq 0)) { $exeIntento = $exeLocal; $origen = "LOCAL" } else { $exeIntento = $Exe; $origen = "RED" }

    $log = Join-Path $carpeta ("intento_{0:00}.log" -f $i)
    $traza = Join-Path $local ("trazas\intento_{0:00}_host.txt" -f $i)
    Remove-Item $traza -ErrorAction SilentlyContinue
    if (-not $SinTraza) { $env:COREHOST_TRACEFILE = $traza }

    $hora = Get-Date -Format "HH:mm:ss"
    $cronometro = [Diagnostics.Stopwatch]::StartNew()
    $proceso = Start-Process -FilePath $exeIntento -WorkingDirectory (Split-Path $exeIntento) -PassThru -WindowStyle Hidden `
                             -RedirectStandardOutput $log -RedirectStandardError ($log + ".err")

    $respondio = $false
    while ($cronometro.Elapsed.TotalSeconds -lt $Espera -and -not $proceso.HasExited) {
        try {
            $r = Invoke-WebRequest -Uri "http://localhost:$Puerto/swagger/v1/swagger.json" -UseBasicParsing -TimeoutSec 2
            if ($r.StatusCode -eq 200) { $respondio = $true; break }
        } catch { }
        Start-Sleep -Milliseconds 250
    }
    $segundos = [math]::Round($cronometro.Elapsed.TotalSeconds, 1)

    if ($respondio) {
        $estado = "OK"
    } elseif ($proceso.HasExited) {
        $estado = "TERMINÓ (código $($proceso.ExitCode))"
    } else {
        $estado = "COLGADA"
        $prefijo = Join-Path $carpeta ("intento_{0:00}" -f $i)

        # DLLs cargadas al momento del cuelgue (no necesita herramientas)
        try {
            $proceso.Refresh()
            $proceso.Modules | ForEach-Object { $_.FileName } | Set-Content ($prefijo + "_modulos.txt")
        } catch { "No se pudieron leer los módulos: $($_.Exception.Message)" | Set-Content ($prefijo + "_modulos.txt") }

        if ($dotnetStack) { & dotnet-stack report -p $proceso.Id > ($prefijo + "_pilas.txt") 2>&1 }
        if ($dotnetDump) { & dotnet-dump collect -p $proceso.Id --type WithHeap -o ($prefijo + ".dmp") > ($prefijo + "_dump.txt") 2>&1 }
    }

    if (-not $proceso.HasExited) { Stop-Process -Id $proceso.Id -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Milliseconds 500

    # Último paso que llegó a escribir en el log; si no escribió nada, la última línea de la traza del host
    $ultimo = (Get-Content $log -ErrorAction SilentlyContinue | Where-Object { $_ -match '^\s*(info|dbug|warn|fail|crit):' } | Select-Object -Last 1)
    if (-not $ultimo) {
        $ultimaTraza = Get-Content $traza -Tail 1 -ErrorAction SilentlyContinue
        if ($ultimaTraza) { $ultimo = "(log vacío) host: " + $ultimaTraza } else { $ultimo = "(no escribió nada)" }
    }
    if ($ultimo.Length -gt 120) { $ultimo = $ultimo.Substring(0, 120) }

    $linea = "{0:00}  {1}  {2,-5}  {3,-8} {4,5} s   último paso: {5}" -f $i, $hora, $origen, $estado, $segundos, $ultimo.Trim()
    Write-Host $linea -ForegroundColor $(if ($estado -eq "OK") { "Green" } else { "Red" })
    $resultados += [pscustomobject]@{ Intento = $i; Hora = $hora; Origen = $origen; Estado = $estado; Segundos = $segundos; UltimoPaso = $ultimo.Trim() }

    if ($estado -eq "OK") {
        Remove-Item $log, ($log + ".err"), $traza -ErrorAction SilentlyContinue   # solo se guardan los que fallan
    } else {
        Move-Item $traza (Join-Path $carpeta ("intento_{0:00}_host.txt" -f $i)) -Force -ErrorAction SilentlyContinue
    }
}

Remove-Item Env:COREHOST_TRACE, Env:COREHOST_TRACE_VERBOSITY, Env:COREHOST_TRACEFILE, Env:DOTNET_hostBuilder__reloadConfigOnChange -ErrorAction SilentlyContinue

$archivoResumen = Join-Path $carpeta "resumen.txt"
$resultados | Format-Table -AutoSize | Out-String -Width 300 | Set-Content $archivoResumen

$lineasResumen = @()
foreach ($o in ($resultados | Select-Object -ExpandProperty Origen -Unique)) {
    $deOrigen = @($resultados | Where-Object { $_.Origen -eq $o })
    $ok = @($deOrigen | Where-Object { $_.Estado -eq "OK" })
    $promedio = if ($ok.Count -gt 0) { [math]::Round(($ok | Measure-Object Segundos -Average).Average, 1) } else { 0 }
    $lineasResumen += "{0,-5}: OK {1} de {2} (promedio {3} s)   Colgadas o con error: {4}" -f $o, $ok.Count, $deOrigen.Count, $promedio, ($deOrigen.Count - $ok.Count)
}
Add-Content $archivoResumen $lineasResumen

$colgadas = @($resultados | Where-Object { $_.Estado -ne "OK" }).Count
Write-Host ""
foreach ($l in $lineasResumen) { Write-Host $l -ForegroundColor $(if ($colgadas -eq 0) { "Green" } else { "Red" }) }
Write-Host "Resultados: $carpeta"
