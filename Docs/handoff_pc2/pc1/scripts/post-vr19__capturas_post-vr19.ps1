# post-vr19: capturas antes / despues del post-proceso de VR y de las sombras (PC, visor y WebGL emulados en el Editor).
# Uso (con Unity CERRADO; si esta abierto, usar el menu SpellSimulator > Harness > Capturas post-vr19):
#   1. antes:   git apply --include='Assets/_Project/Editor/HarnessPostVrCapture.cs' Logs/tanda/post-vr19.patch
#               .\Logs\tanda\capturas_post-vr19.ps1 antes
#   2. despues: git checkout -- Assets/_Project/Editor ; git clean -n Assets/_Project/Editor  (revisar y borrar solo HarnessPostVrCapture.cs)
#               git apply Logs/tanda/post-vr19.patch
#               abrir Unity una vez: SpellSimulator > Visuales PC > Post VR (post-vr19), cerrar
#               .\Logs\tanda\capturas_post-vr19.ps1 despues
# Salida: Logs/tanda/capturas_post-vr19/<etiqueta>/ (PNG por plataforma_calidad_variante_punto_direccion, capturas.csv, resumen.csv).
# Tarda ~25 min (21 configuraciones x 4 puntos x 4 direcciones x ~2,3 s).
param([string]$Etiqueta = "despues")
$proyecto = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$unity = "C:\Program Files\Unity\Hub\Editor\6000.3.14f1\Editor\Unity.exe"
$log = Join-Path $PSScriptRoot "capturas_post-vr19_$Etiqueta.log"
& $unity -batchmode -projectPath $proyecto -executeMethod SpellSimulator.EditorTools.HarnessPostVrCapture.Batch -captureTag $Etiqueta -logFile $log | Out-Null
Write-Output "Unity termino con codigo $LASTEXITCODE. Log: $log"
Write-Output "Resumen: $(Join-Path $proyecto "Logs\tanda\capturas_post-vr19\$Etiqueta\resumen.csv")"
