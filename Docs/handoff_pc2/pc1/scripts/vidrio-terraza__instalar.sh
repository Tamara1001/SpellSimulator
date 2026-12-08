#!/bin/bash
# vidrio-terraza: nucleo caliente en los brillos sin tonemapping (StylizedLit + LdrGlowMath + test). Prueba los parches en copias primero.
# Uso: bash Logs/tanda/vidrio-terraza/instalar.sh
set -e
R=/c/Tamara/Unity/SpellSimulator
T=$R/Logs/tanda/vidrio-terraza
P=$R/Assets/_Project
A=$R/Logs/tanda/ambiente/apply_pairs.mjs
cd $R
TMP=$(mktemp -d)
cp $P/Materials/StylizedLit.shader $TMP/a; node $A $T/parche_stylizedlit.txt $TMP/a > /dev/null
cp $P/Scripts/Rendering/LdrGlow.cs $TMP/b; node $A $T/parche_ldrglow.txt $TMP/b > /dev/null
cp $P/Tests/EditMode/LdrGlowTests.cs $TMP/c; node $A $T/parche_ldrglowtests.txt $TMP/c > /dev/null
node $A $T/parche_stylizedlit.txt $P/Materials/StylizedLit.shader
node $A $T/parche_ldrglow.txt $P/Scripts/Rendering/LdrGlow.cs
node $A $T/parche_ldrglowtests.txt $P/Tests/EditMode/LdrGlowTests.cs
echo INSTALADO vidrio-terraza
