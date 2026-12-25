#!/bin/sh
# Láminas antes/después de faroles, plumas y tintero en Docs/Capturas/modelos31. Sin abrir Unity; Cycles por CPU.
# Uso (Git Bash, desde la raíz del repo): sh Tools/Auditoria/livianos/lamina.sh <salida de Tools/Offline/compilar.mjs> <blender.exe>
# «Antes» del farol: mallas de Art/Generated del commit 770cfc63 (después de otro Build del mapa ya son las livianas).
set -e
S="$1"; BLENDER="$2"; H="Tools/Auditoria/livianos"; ROOT="$(pwd -W 2>/dev/null || pwd)"; G="Assets/_Project/Art/Generated"
U="C:/Program Files/Unity/Hub/Editor/6000.3.14f1/Editor/Data"
D="$(ls -d "C:/Program Files/dotnet/shared/Microsoft.NETCore.App/"10.* | tail -1)"
"$U/NetCoreRuntime/dotnet.exe" "$U/DotNetSdkRoslyn/csc.dll" -nologo -nostdlib -r:"$D/System.Runtime.dll" -r:"$D/System.Collections.dll" \
  -r:"$D/System.Linq.dll" -r:"$D/System.Private.CoreLib.dll" -out:"$S/VolcarFarol.dll" "$H/VolcarFarol.cs"
printf '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"%s"}}}' "$(basename "$D")" > "$S/VolcarFarol.runtimeconfig.json"
dotnet "$S/VolcarFarol.dll" "$S" "$U/Managed/UnityEngine" "$S/farol_despues.json"
for m in EasterEgg_Lamp Shop_Lantern; do git show "770cfc63:$G/$m.asset" > "$S/$m.asset"; done
node "$H/malla_asset.mjs" "$S/farol_antes.json" "apoyado=$S/EasterEgg_Lamp.asset" "colgado=$S/Shop_Lantern.asset"
mkdir -p Docs/Capturas/modelos31
for modo in cerca lejos; do
  "$BLENDER" -b --factory-startup -P "$H/lamina.py" -- "$ROOT" "$S/farol_antes.json" "$S/farol_despues.json" "$ROOT/Docs/Capturas/modelos31/faroles_plumas_$modo.png" $modo | grep -E "Error|Trace|line|Saved" || true
done
