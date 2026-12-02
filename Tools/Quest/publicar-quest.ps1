# Publica SpellSimulator (Glyph Atelier) en la Meta Horizon Store: build del APK con QuestBuild + subida a un canal.
# Equivalente al flujo de itch.io con butler. Requisitos (una sola vez):
#   - ovr-platform-util en D:\Programas\Meta\ovr-platform-util\ovr-platform-util.exe
#   - clave de firma en D:\Programas\Unity\SpellSimulator-firma\firma.properties (la lee QuestBuild)
#   - App Secret guardado con Tools\Quest\guardar-secreto-meta.ps1
# Uso (desde PowerShell, en la raiz del checkout a compilar, con ese checkout CERRADO en Unity):
#   .\Tools\Quest\publicar-quest.ps1                       # build + subida a ALPHA
#   .\Tools\Quest\publicar-quest.ps1 -SkipBuild            # solo sube el APK ya generado
#   .\Tools\Quest\publicar-quest.ps1 -Channel BETA -Notes "Entrega 9/12"
#   .\Tools\Quest\publicar-quest.ps1 -ValidateOnly         # valida el APK contra la Store sin subirlo
# Resultado: exit 0 si salio bien. Resumen en Logs\publicar-quest.txt.
param(
    [string]$Channel = "ALPHA",
    [string]$Notes = "",
    [switch]$SkipBuild,
    [switch]$ValidateOnly,
    [string]$ProjectPath = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
)
$ErrorActionPreference = "Stop"
$AppId = "1560841267113443"
$Unity = "D:\Programas\Unity\Hub\Editor\6000.3.14f1\Editor\Unity.exe"
$Tool = "D:\Programas\Meta\ovr-platform-util\ovr-platform-util.exe"
$SecretFile = "D:\Programas\Unity\SpellSimulator-firma\meta-app-secret.dpapi"
$Apk = Join-Path $ProjectPath "Builds\Quest\SpellSimulator.apk"
$Logs = Join-Path $ProjectPath "Logs"
$Summary = Join-Path $Logs "publicar-quest.txt"
New-Item -ItemType Directory -Force $Logs | Out-Null

function Write-Summary([string]$text) { Add-Content -Encoding utf8 $Summary $text; Write-Host $text }
Set-Content -Encoding utf8 $Summary "publicar-quest $(Get-Date -Format s) canal=$Channel proyecto=$ProjectPath"

if (-not (Test-Path $Tool)) { throw "Falta ovr-platform-util: $Tool" }
if (-not (Test-Path $SecretFile)) { throw "Falta el App Secret: correr Tools\Quest\guardar-secreto-meta.ps1" }

if (-not $SkipBuild) {
    if (Test-Path (Join-Path $ProjectPath "Temp\UnityLockfile")) {
        # El lockfile queda tambien si Unity se cerro mal; solo es un problema si hay un editor abierto sobre este proyecto.
        Write-Host "Aviso: existe Temp\UnityLockfile; si Unity tiene este proyecto abierto, el build en batch va a fallar." -ForegroundColor Yellow
    }
    Write-Host "Build del APK (batchmode, puede tardar)..."
    $buildLog = Join-Path $Logs "quest-build-publicar.log"
    $p = Start-Process -FilePath $Unity -Wait -PassThru -ArgumentList @(
        "-batchmode", "-quit", "-projectPath", "`"$ProjectPath`"", "-buildTarget", "Android",
        "-executeMethod", "SpellSimulator.EditorTools.Quest.QuestBuild.BuildBatch", "-logFile", "`"$buildLog`"")
    $result = Get-Content (Join-Path $Logs "build-quest.txt") -ErrorAction SilentlyContinue | Select-Object -First 2
    Write-Summary ("build: " + ($result -join " | "))
    if ($p.ExitCode -ne 0 -or -not ($result -and $result[0] -eq "PASS")) {
        Write-Summary "FAIL build (exit $($p.ExitCode)). Ver $buildLog"
        exit 1
    }
}
if (-not (Test-Path $Apk)) { Write-Summary "FAIL no existe $Apk"; exit 1 }

if ([string]::IsNullOrWhiteSpace($Notes)) {
    $commit = (& git -C $ProjectPath log -1 --format="%h %s" 2>$null)
    $Notes = "Build automatico: $commit"
}

$secure = Get-Content $SecretFile | ConvertTo-SecureString
$secret = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure))
$toolArgs = @("upload-quest-build", "--app-id", $AppId, "--app-secret", $secret, "--apk", $Apk,
          "--channel", $Channel, "--notes", $Notes, "--age-group", "TEENS_AND_ADULTS", "--disable-progress-bar")
if ($ValidateOnly) { $toolArgs += "--validate" }
# PowerShell 5.1: con "Stop", la salida de error de un .exe redirigida con 2>&1 corta el script; se baja solo para esta llamada.
$ErrorActionPreference = "Continue"
$out = & $Tool @toolArgs 2>&1
$code = $LASTEXITCODE
$ErrorActionPreference = "Stop"
$secret = $null
# La salida de la herramienta no incluye el secreto; igual se filtra por las dudas antes de guardarla.
$clean = $out | ForEach-Object { "$_" } | Where-Object { $_ -notmatch "secret" }
$clean | ForEach-Object { Write-Host $_ }
$buildId = ""
$match = $clean | Select-String -Pattern "Build ID: (\d+)" | Select-Object -First 1
if ($match) { $buildId = $match.Matches[0].Groups[1].Value }
if ($code -eq 0) {
    Write-Summary ("PASS " + ($(if ($ValidateOnly) { "validado" } else { "subido a $Channel build=$buildId" })))
    exit 0
}
Write-Summary "FAIL subida (exit $code)"
$clean | Select-String -Pattern "error|rejected|should|must" | ForEach-Object { Write-Summary ("  " + $_) }
exit 1
