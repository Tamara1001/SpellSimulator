# Subir las builds a itch.io

Con [butler](https://itch.io/docs/butler/), desde la raíz del repo, en PowerShell. Reemplazar `USUARIO/JUEGO` por lo que va en la dirección de la
página (`https://USUARIO.itch.io/JUEGO`) y `VERSION` por la misma en los dos canales, por ejemplo la fecha y el commit: `2026-12-25-abc1234`.

La sesión se abre una sola vez con `butler login` (abre el navegador). **Nunca** escribir la clave en un archivo, un script ni un commit.

## 1. Compilar (en la PC1)

Las dos del **mismo commit**: si no, no pueden entrar a la misma sala.

| Build | Menú de Unity | Sale en |
| --- | --- | --- |
| Windows | SpellSimulator → Build → Windows (itch.io) | `Builds/PC/SpellSimulator.exe` |
| Quest | SpellSimulator → Build → Quest (APK), ver [BUILD_QUEST](../BUILD_QUEST.md) | `Builds/Quest/SpellSimulator.apk` |

`Logs/build-pc.txt` y `Logs/build-quest.txt` tienen que decir `PASS`.

## 2. Sumar las licencias a Windows

```powershell
Copy-Item LICENSE, NOTICE.md Builds\PC\
```

## 3. Ensayar

No sube nada: muestra qué archivos irían.

```powershell
butler push Builds\PC USUARIO/JUEGO:windows --dry-run --ignore "*DoNotShip*" --ignore "*DontShipItWithYourGame*"
```

En la lista no puede haber carpetas `DoNotShip` ni `DontShipItWithYourGame`: son datos de depuración.

## 4. Subir

```powershell
butler push Builds\PC USUARIO/JUEGO:windows --userversion VERSION --ignore "*DoNotShip*" --ignore "*DontShipItWithYourGame*"
```

```powershell
butler push Builds\Quest\SpellSimulator.apk USUARIO/JUEGO:android --userversion VERSION
```

El nombre del canal le pone solo la etiqueta de Windows o Android. El APK se sube suelto para que se descargue sin zip.
La primera vez que se crea el canal `android` se le puede agregar `--hidden`: queda oculto hasta destildarlo en Edit game. En un canal que ya existe da error.

## 5. Revisar

```powershell
butler status USUARIO/JUEGO
```

Los dos canales tienen que mostrar la misma versión. En **Edit game → Uploads**, mirar que cada uno tenga su plataforma tildada y esconder el archivo viejo
si quedó repetido. Después, bajar los dos desde la página y probarlos.

## Versión web (solo si sigue)

Menú SpellSimulator → Build → WebGL (itch.io), sale en `Builds/WebGL` con `index.html` en la raíz:

```powershell
butler push Builds\WebGL USUARIO/JUEGO:html5 --userversion VERSION --ignore "*.zip"
```

En Edit game, el tipo de proyecto tiene que ser **HTML** y el archivo, «This file will be played in the browser».

## La tienda de Meta

Es otro camino, con su propia clave: `Tools/Quest/publicar-quest.ps1`, explicado en [BUILD_QUEST](../BUILD_QUEST.md).
