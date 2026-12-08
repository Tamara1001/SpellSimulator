---
tags: [doc, plan, vr]
---
# Plan: manos del Quest sin joysticks + gestos

Estado: **aprobado por Tamara el 2026-12-05.** Prototipo para el 2026-12-09; se completa para la mesa siguiente.

## 1. Hoy

- **Paquetes y config:** XR Hands 1.7.3, OpenXR 1.16.1, XRI 3.3.2. La feature *Hand Tracking* ya está encendida en Android y PC (también en `QuestBuild`), y el build agrega permiso y `oculus.software.handtracking required=false`. *Meta Hand Tracking Aim* y *Hand Interaction Profile* están apagadas. **Ningún código lee manos.**
- **Pose:** `LeftController`/`RightController` usan el `TrackedPoseDriver` viejo (nodo del mando). Sin mandos deberían quedar quietas (a confirmar en F0).
- **Entrada:** casi todo pasa por `PlayerInputReader.ReadVr` (grip, gatillo, A/B/X/Y, sticks). Leen por fuera: `VrUiPanel` (clic stick der.), `MainMenu` (stick izq.), `Haptics`.
- **Consumidores de la pose:** `PlayerInteractor.Vr` (rayo, tirar con `HandMotion`), `VrInventoryBelt`, `VrWristHotbar`, `VrHandHelp`, `VrArmsRig`/`VrGripPose` (dedos según agarre sí/no; calibración pendiente, KI-157), `PhysicalTool` (dibujo por contacto).

## 2. Diseño

- **Mandos virtuales:** en modo manos, un componente escribe en esos mismos transforms una pose «tipo mando» calculada desde palma y puntería. Cinturón, muñeca, rayos, herramientas y brazos siguen andando sin reescribirse. Sin editar prefabs.
- **Una sola entrada:** `PlayerInputReader` toma de una fuente (mandos o manos) los mismos valores. Detección de gestos en clase estática pura (`HandGestureMath`: umbrales, histéresis, antirrebote) con tests EditMode.
- **Convivencia:** `PlatformDetector` suma `VrInputMode` (Mandos / Manos), cambia en caliente según qué se rastrea, con ~0,5 s de histéresis y opción para desactivar manos. PC no cambia. Al perder el rastreo nunca se suelta ni se arroja: se congela con margen.
- **Rendimiento (Quest 3):** juntas por `XRHandSubsystem` sin allocations; se reutilizan los brazos actuales (no la malla de ejemplo). El rastreo consume CPU/GPU del visor: medir contra los 72 fps actuales.

## 3. Reemplazo de controles

| Acción (mando) | Con manos |
|---|---|
| Gatillo: usar, UI, perillas, rayo | Pellizco índice-pulgar |
| Agarre: tomar / soltar | Puño (o pellizco sobre el objeto, de cerca). Herramientas, lienzos y libros quedan **pegados**; se sueltan abriendo la mano con la palma hacia abajo |
| Arrojar / dejar flotando | Abrir la mano en movimiento / casi quieta |
| Dibujar | Punta contra el papel (ya existe), con filtro de temblor; en el aire, pellizco de la mano libre |
| Caminar (stick izq.) | **Pellizco medio-pulgar izquierdo y arrastrar**: joystick virtual |
| Giro, agacharse, páginas, acercar/alejar (stick der.) | Mismo joystick virtual con la derecha |
| Saltar (A) | Joystick derecho hacia arriba, de pie (el tamaño de goma pasa a la muñeca) |
| Deshacer (X), goma, soltar herramienta / slot (B), reiniciar, ayuda, recalibrar | Botones nuevos en la barra de la muñeca (reiniciar: mantener) |
| Inventario | Cinturón y muñeca como hoy, tocando o con pellizco |
| Grimorio (Y) | Cadera izquierda (ya existe) o botón de muñeca |
| Menú (clic stick der.) | Pellizco izquierdo con la palma hacia la cara (gesto estándar de Quest) |

Aparte: la palma derecha + pellizco la reserva el sistema Meta, así que `VrHandHelp` se apaga con manos. No hay vibración: contacto, resaltado y clic pasan a sonido y marca visual. Carteles y ayudas suman el esquema «Manos» (`ControlScheme`, `GrimoireTexts`, `GAME_DESIGN`).

**Gestos nuevos propuestos (en orden):** (1) dibujar con el dedo índice sin pluma; (2) empujón con palma abierta para lanzar lo que flota, y tirón para traerlo; (3) juntar las palmas y abrirlas como un libro = grimorio; (4) sacudir la mano = deshacer.

## 4. Fases (cada una termina en APK probado)

| Fase | Contenido | Estimado |
|---|---|---|
| F0 sonda (5/12) | Leer juntas, mandos virtuales, activar *Meta Aim*, log en visor. **Si no anda, se corta acá** | 0,5 día |
| F1 (6/12) | Pellizco, puño, rayos, cinturón, muñeca, menú, UI | 1 día |
| F2 (7/12) | Joysticks virtuales, botones de muñeca | 1 día |
| F3 (8/12) | Dibujo (filtro, calibración), dedos de `VrArmsRig` desde las juntas, textos | 0,5–1 día |
| F4 | Gestos nuevos: solo si sobra tiempo o después de la entrega | 0,5 día c/u |

Corte para la entrega: F0–F2 estables. El 8/12 se congela; los mandos siguen siendo el modo por defecto y probado.

## 5. Pruebas

EditMode sobre `HandGestureMath` con poses grabadas en el visor; chequeo en `HarnessPlaySmoke` con fuente de manos falsa; mandos regresionados en cada fase; Quest Link para iterar y APK con `adb logcat` para aceptar. Checklist en visor: menú, agarrar lápiz, dibujar 10 sellos (contar reconocidos contra mandos), tirar, caminar y girar 5 min, cambiar mandos↔manos, fps.

## 6. Riesgos

- **Plazo:** quedan 4 días y la VR con mandos aún tiene pendientes (KI-153/155/156/157).
- **Reconocimiento:** las manos tiemblan y se ocluyen; el dibujo puede reconocer peor.
- **Tirar:** el rastreo pierde movimientos rápidos (probar ventana más larga y modo de alta frecuencia).
- **Gestos falsos** caminando o dibujando; el joystick virtual puede cansar o marear.
- **Choque de archivos** con la revisión de brazos (`VrArmsRig`/`VrGripPose`): F0–F2 no los tocan.

## 7. Decisiones de Tamara (2026-12-05)

Prototipo para el 9 avanzando lo más posible; joystick virtual; cambio automático mandos↔manos; prueba ella (Quest Link y la app
publicada en el visor); se publica con manos en ALPHA. Con las manos se puede **cargar tinta en el índice y pintar con el dedo**, y
también agarrar lápices para tener otros grosores.

## 8. Planificación de gestos

| # | Gesto | Cómo se detecta | Hace | Cuándo |
|---|---|---|---|---|
| G1 | Pellizco índice | pulgar–índice < 1,8 cm (suelta > 3,5 cm) | Usar / apretar / perilla; sobre un objeto al alcance, agarrarlo | prototipo |
| G2 | Puño | índice a meñique doblados | Agarrar; abrir = soltar o tirar | prototipo |
| G3 | Pellizco medio + arrastre | pulgar–mayor; desplazamiento desde donde empezó (zona muerta 2 cm, tope 9 cm) | Izquierda: caminar. Derecha: girar (lados), saltar (arriba), agacharse (abajo) | prototipo |
| G4 | Palma izquierda a la cara + pellizco | normal de la palma hacia los ojos | Abrir / cerrar el menú | prototipo |
| G5 | Mirar la palma izquierda | como hoy con el mando | Barra de objetos y botones (deshacer, soltar, goma, ayuda, recalibrar, reiniciar) | prototipo |
| G6 | Mojar el índice | punta del índice en un tintero, en el frasco o tocando la tinta de la muñeca | Carga tinta en ese dedo; apoyado en un lienzo, pinta (grosor de pincel) | prototipo |
| G7 | Empujón / tirón con palma abierta | palma abierta + velocidad a lo largo de su normal | Lanzar lo que flota / traerlo | hecho (manos7), falta probar en el visor |
| G8 | Libro | palmas juntas que se abren | Grimorio | hecho (manos4) |
| G9 | Sacudida | tres cambios de sentido rápidos con la palma abierta | Deshacer; en el dedo, limpiar la tinta | hecho (manos8): borrar el trazo cercano + limpiar el dedo; falta probar en el visor |
| G10 | Teletransporte | pellizco medio con las dos manos apuntando | Alternativa de locomoción si el joystick marea | solo si hace falta |

Orden después del 9: ajustar G1–G6 con lo que salga en el visor → brazos con dedos reales (`VrArmsRig`) → G7 → G8 → G9.
Reglas: cada gesto lleva histéresis, no compite con otro (puño > pellizco medio > pellizco índice) y perder el rastreo nunca suelta.
