# Recuperar y Escapar — Los cristales de Nova

Juego de plataformas 2D en **Unity 6000.6.0f1** hecho para la evaluación del módulo de desarrollo 2D ("Recuperar y escapar").
Autor: Fernando Guerra.

Nova, una astronauta varada, recupera los 3 cristales de energía de cada uno de los 3 niveles (Pradera, Desierto y Nieve). Al reunirlos se abre la puerta de salida.

- **Controles:** A/D o flechas para moverse; Espacio, W o flecha arriba para saltar; Enter para jugar; R para jugar de nuevo; Esc para ir al menú.
- **Abrir el proyecto:** Unity Hub → Add project from disk → esta carpeta, con Unity 6000.6.0f1. La escena inicial es `Assets/Escenas/Inicio.unity`.
- **Build de macOS y README en PDF:** en la sección *Releases* del repositorio.

## Scripts principales (`Assets/Scripts`)

| Comportamiento | Script |
|---|---|
| Recolección (`OnTriggerEnter2D`, cuenta una vez) | `Cristal.cs` → `GestorNivel.RegistrarCristal()` |
| Instanciación (`Instantiate` de un prefab) | `Lanzador.cs` (prefab `BolaPinchos`) y `Cristal.cs` (prefab `Destello`) |
| Salida condicionada | `Puerta.cs` (escucha el evento `SalidaHabilitada`) |
| Reinicio que restablece todo | `GestorPartida.ReiniciarPartida()` |

## Créditos

El arte, los sonidos y la tipografía son de [Kenney](https://kenney.nl) (Pixel Platformer, Interface Sounds, Impact Sounds y Kenney Fonts), todos con licencia CC0 1.0. Las licencias están en `Assets/Licencias/`.

## Prueba automática

`herramientas/compilar.sh` compila el build y `BATCH=1 herramientas/prueba.sh` lo juega con entrada simulada (argumento `-prueba`): gana, pierde y reinicia, y escribe cada verificación en `Logs/prueba.log`.
