#!/bin/sh
# Corre una clase de tests EditMode PURA (sin escena ni Play) fuera de Unity, sobre los dll que deja un Tools/Offline/compilar.mjs.
# Uso (Git Bash, desde la raiz del proyecto): sh Tools/Offline/tests/correr_tests.sh <scratch del compilador> <NombreDeLaClase>
# Los tests que tocan GameObjects, escenas o recursos de Unity NO andan aca (UnityEngine nativo no existe fuera del Editor).
set -e
S="$1"; CLASS="$2"; H="$(cd "$(dirname "$0")" && pwd)"; U="C:/Program Files/Unity/Hub/Editor/6000.3.14f1/Editor/Data"
D="$(ls -d "C:/Program Files/dotnet/shared/Microsoft.NETCore.App/"10.* | tail -1)"; V="$(basename "$D")"
OUT="$S/tests_offline"; mkdir -p "$OUT"
[ -f Library/ScriptAssemblies/Unity.Netcode.Runtime.dll ] && cp -u Library/ScriptAssemblies/Unity.Netcode.Runtime.dll Library/ScriptAssemblies/Unity.Collections.dll "$S/"
"$U/NetCoreRuntime/dotnet.exe" "$U/DotNetSdkRoslyn/csc.dll" -nologo -nostdlib -r:"$D/System.Runtime.dll" -r:"$D/System.Console.dll" \
  -r:"$D/System.Linq.dll" -r:"$D/System.Private.CoreLib.dll" -out:"$OUT/Runner.dll" "$H/Runner.cs"
printf '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"%s"}}}' "$V" > "$OUT/Runner.runtimeconfig.json"
NUNIT="$(ls -d Library/PackageCache/com.unity.ext.nunit@*/net40/unity-custom | head -1)"
TESTCLASS="$CLASS" dotnet "$OUT/Runner.dll" "$S/SpellSimulator.Tests.EditMode.dll" "$S" "$U/Managed/UnityEngine" "$(pwd)/$NUNIT"
