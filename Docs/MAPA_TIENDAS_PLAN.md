# Plan: tiendas al sur del Archivo y caminos claros (aprobado por Tamara «tal cual» e implementado el 2026-12-06)

Esquema cenital antes / después: [Capturas/mapa_tiendas_plan.svg](Capturas/mapa_tiendas_plan.svg).
Estado actual en el juego: [Capturas/mapa_zona_vieja_despues.png](Capturas/mapa_zona_vieja_despues.png).

**Problema.** Los cuatro puestos están al norte del Archivo, metidos entre la entrada y los caminos de agua y viento: tapan la llegada
desde el Nexo. Al sur, el arco de camino fuego→tierra (z ≈ −58) no lleva a ningún lado y nadie lo usa. Del Archivo salen caminos con
codos (el «cruce del oeste» al agua) y un enlace tierra→viento que duplica rutas: es fácil no saber cuál tomar.

**Propuesta.**
1. **Bazar al sur** (al fondo del mapa, de frente al Archivo): los seis puestos en un arco de radio ~17 m, ángulos −125° a −50°
   (de oeste a este: taller, plumas, lienzos, tintas, sellos, runas). Cada puesto mira al centro del Archivo, como hoy.
   La tienda de runas y el taller (punto 1) ya quedaron de ese lado, así que el cambio es mover los otros cuatro.
2. **El camino de abajo pasa a ser la «calle del bazar»**: corre por delante de los puestos (radio ~13,5 m) y une fuego, tiendas
   y tierra. Se suma una **puerta sur** en la rotonda (arco nuevo) con un tramo recto hasta la calle.
3. **Un camino recto por salida**: norte (Nexo), oeste (agua, sin el codo del cruce), suroeste (fuego), este (tierra, hasta el borde
   del claro), noreste (viento) y sur (bazar). Se quita el enlace tierra→viento (el circuito exterior sigue saliendo desde viento).
4. **Carteles**: el poste del Archivo suma «Tiendas» y cada flecha coincide con un arco de la rotonda; el poste del Nexo pierde
   «Entrenamiento» (ya hecho en el punto 1).
5. El **norte queda libre**: la llegada desde el Nexo ve la rotonda de frente, sin puestos en el medio.

**Cómo se hace.** Solo código del generador: `ValleyShape.Paths` (tramos), `MapRestocker` (ángulos de los puestos, una tabla),
`MapStructures.Archive` (arco sur), `Signposts` (flecha). Tests: `ValleyShapeTests` (caminos lejos de estructuras y puestos, cada
salida llega al borde de su zona), chequeo del smoke «puestos al sur del Archivo». Riesgo: mover puestos borra los ajustes manuales
guardados en `Data/MapOverrides.json` para esos objetos (no hay ninguno hoy). Costo estimado: una tanda + un `MapBuilder.Build()`.

**Preguntas para Tamara.** ¿El orden de los puestos te sirve? ¿Quitamos el enlace tierra→viento o lo dejamos?
