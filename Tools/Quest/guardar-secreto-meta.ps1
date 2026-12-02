# Guarda el App Secret de la app de Meta (Glyph Atelier) cifrado con DPAPI: solo tu usuario de Windows,
# en esta PC, puede descifrarlo. Se corre UNA vez (o cuando rotes el secreto). Equivale al "butler login" de itch.io.
# El App Secret esta en el panel de desarrollador: tu app -> Development -> API -> App Secret.
# Los agentes no deben leer ni copiar el archivo resultante: publicar-quest.ps1 lo usa directamente.
$ErrorActionPreference = "Stop"
$Dir = "D:\Programas\Unity\SpellSimulator-firma"
$File = Join-Path $Dir "meta-app-secret.dpapi"
New-Item -ItemType Directory -Force $Dir | Out-Null
$secure = Read-Host "Pega el App Secret (no se ve al escribir)" -AsSecureString
if ($secure.Length -lt 10) { throw "El secreto parece vacio o incompleto." }
ConvertFrom-SecureString $secure | Set-Content -Encoding ascii $File
Write-Host "Guardado cifrado en $File" -ForegroundColor Green
