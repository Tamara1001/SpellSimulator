---
tags: [doc, quest, reconocimiento]
---
# Medir en Quest el costo de la segunda opinión por plantillas

La segunda opinión (`RecognitionOptions.SecondOpinion = Reference`) está **encendida en PC y apagada en VR**. En el banco de PC
(`HarnessRecognitionBench`, 2026-12-07) lee bien 334 de 432 sellos contra 257 sin ella, pero sube la lectura de **74 a 148 ms**
(peor caso 418 ms). La lectura corre en el hilo principal al cerrar el anillo, así que en Quest ese tiempo es un tirón de imagen.
Hay que medirlo en el visor antes de encenderla en VR.

## Qué hay en el juego para medirlo

`SealReader` lee argumentos de arranque, de la línea de comandos o de un archivo `recon-args.txt` en la carpeta de datos del juego
(`Application.persistentDataPath`):

| Argumento | Qué hace |
|---|---|
| `-recon-segunda on` / `-recon-segunda off` | Fuerza la segunda opinión encendida o apagada (en PC y en VR). |
| `-recon-medir` | Escribe en el log una línea por lectura: `[Reconocimiento] lectura 123.4 ms, segunda opinion Reference, 3 candidatos, valido True, sigilo fire`. |

Un build de desarrollo (*Development Build*) escribe esa línea siempre, sin el argumento. Al arrancar, si leyó algo, el log dice
`[Reconocimiento] argumentos: ...`.

## Pasos (Tamara, con el visor conectado por cable)

En una terminal de PowerShell. `adb` viene con Unity (ver [BUILD_QUEST](BUILD_QUEST.md)):

```powershell
$adb = "D:\Programas\Unity\Hub\Editor\6000.3.14f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
```

1. Instalá el APK actual (`adb install -r Builds\Quest\SpellSimulator.apk`) y abrí el juego una vez, para que exista su carpeta de datos.
2. **Ronda A, sin segunda opinión.** Subí el archivo de argumentos:
   ```powershell
   Set-Content -NoNewline -Encoding ascii "$env:TEMP\recon-args.txt" "-recon-segunda off -recon-medir"; & $adb push "$env:TEMP\recon-args.txt" /sdcard/Android/data/com.spellsimulator.quest/files/recon-args.txt
   ```
3. Cerrá el juego del todo en el visor y volvé a abrirlo. Dejá corriendo el log en un archivo:
   ```powershell
   & $adb logcat -c; & $adb logcat -s Unity > Logs\quest-recon-A.txt
   ```
4. Dibujá **los mismos 10 sellos** en el mismo papel: 3 simples (fuego solo, agua solo, viento solo), 4 con dos o tres signos
   (fuego + 2 columnas, agua + 4 dispersiones, viento + levitación, tierra + columna) y 3 «torpes» (temblando a propósito o con
   un signo tocando el sigilo). Anotá en un papel si cada uno salió bien. Cortá el log con Ctrl+C.
5. **Ronda B, con segunda opinión.** Igual que 2 a 4, con `"-recon-segunda on -recon-medir"` y el log en `Logs\quest-recon-B.txt`.
6. Al terminar, borrá el archivo para que el juego vuelva a lo normal:
   ```powershell
   & $adb shell rm /sdcard/Android/data/com.spellsimulator.quest/files/recon-args.txt
   ```
7. Pasale los dos `.txt` y tus anotaciones a Claude. Con esto se decide:
   - Si en B la lectura típica queda **por debajo de ~150 ms** y lee mejor los torpes, se enciende en VR.
   - Si pasa de ~150 ms o se nota el tirón al lanzar, queda apagada en VR (o se estudia leer en otro hilo; eso es rediseño).

Para sacar los números del log: `Select-String "lectura" Logs\quest-recon-B.txt`.

## Si el log no dice `[Reconocimiento] argumentos`

El archivo no llegó a la carpeta correcta. Comprobá con
`& $adb shell ls /sdcard/Android/data/com.spellsimulator.quest/files/` que esté `recon-args.txt`, y que el juego se haya
cerrado del todo antes de reabrirlo (el archivo se lee una sola vez, en la primera lectura de un sello).
