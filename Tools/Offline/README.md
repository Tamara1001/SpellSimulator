# Compilar y probar sin abrir Unity

- `node Tools/Offline/compilar.mjs <salida> [commit]`: compila Runtime, Editor y tests con el compilador del Editor. Hace falta haber abierto el proyecto en Unity una vez.
- `sh Tools/Offline/tests/correr_tests.sh <salida> <ClaseDeTest>`: corre una clase de tests puros sobre lo compilado. Los que usan partes nativas de Unity (por ejemplo `Quaternion.Euler`) fallan acá con `ECall` o `TypeInitializationException`: esos se corren en el Editor.
