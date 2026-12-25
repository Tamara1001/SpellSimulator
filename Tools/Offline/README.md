# Compilar y probar sin abrir Unity

- `node Tools/Offline/compilar.mjs <salida> [commit]`: compila Runtime, Editor y tests con el compilador del Editor. Hace falta haber abierto el proyecto en Unity una vez.
- `sh Tools/Offline/tests/correr_tests.sh <salida> <ClaseDeTest>`: corre una clase de tests puros sobre lo compilado. Los que usan partes nativas de Unity (por ejemplo `Quaternion.Euler`) fallan acá con `ECall` o `TypeInitializationException`: esos se corren en el Editor.
- `node Tools/Offline/mapa_textura.mjs <salida del compilador> [png]`: pinta la textura de los tableros del mapa (`tex_mapa_valle.png`) con el mismo código que usa el `Build` y las posiciones de la escena.
