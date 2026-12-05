#!/bin/zsh
# Ejecuta el build con la prueba automática (en silencio). Uso: herramientas/prueba.sh [carpeta_capturas]
cd "$(dirname "$0")/.."
APP="Build/RecuperarYEscapar.app/Contents/MacOS/Recuperar y Escapar"
CAP=(); [[ -n "$1" ]] && CAP=(-captura "$1")
caffeinate -d -i "$APP" -prueba -screen-width 1280 -screen-height 720 -screen-fullscreen 0 $CAP ${BATCH:+-batchmode} ${DETALLE:+-detalle} -logFile "$PWD/Logs/prueba.log"
grep "\[prueba\]" Logs/prueba.log
