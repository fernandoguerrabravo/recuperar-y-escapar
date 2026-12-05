#!/bin/zsh
# Arma escenas/prefabs y compila el build de macOS en Build/. Uso: herramientas/compilar.sh
cd "$(dirname "$0")/.."
UNITY=/Applications/Unity/Hub/Editor/6000.6.0f1/Unity.app/Contents/MacOS/Unity
mkdir -p Logs
$UNITY -batchmode -quit -projectPath . -executeMethod ConstructorProyecto.CompilarMac -logFile Logs/compilar.log
rc=$?
grep -E "error CS|Constructor:|warning CS" Logs/compilar.log | sort -u | head -40
exit $rc
