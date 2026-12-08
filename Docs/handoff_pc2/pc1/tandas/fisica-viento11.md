# fisica-viento11 — el muñeco del jardín de viento casi no se hamaca (KI-204)

Fallo de la PC1 (corrida de las 17:10, escena de la tanda 8a): «muñeco 4° → 2°». Hacen falta más de 6° de inclinación y menos de 6° al volver.
Compilado fuera de Unity contra HEAD cb5f607d (origin/pc2): Runtime, Editor, Tests EditMode y el script de diagnóstico OK.
**Necesita regenerar el mapa (MapBuilder.Build) y Build.**

## Causa: el juguete, no el chequeo
- El muñeco (`MapWindGarden.Dummy`) gira sobre una `ConfigurableJoint` con el pivote en el suelo y la posición trabada.
- La caja de colisión del poste arrancaba **justo en el pivote** (y = 0, medio ancho 4 cm), o sea apoyada en el terreno.
- Al inclinarse, el borde de abajo de esa caja baja y se mete en el terreno. Para salir tendría que subir el pivote, y la junta no lo deja.
- Así el contacto con el suelo frena el giro a pocos grados: se mete lo que deja el `contactOffset` y nada más.
- Cuentas:
  - la piedra del smoke (1,5 kg a 8 m/s contra el pecho) le da unos 2,7 rad/s;
  - con el resorte de 160 N·m/rad, menos los ~34 N·m/rad de la gravedad, eso tendría que inclinarlo unos 20°;
  - medido: 4°.
- Los 2° en reposo vienen de la misma causa: el poste queda trabado contra el suelo, apenas inclinado por la brisa.
- El chequeo está bien: tira la piedra al pecho desde el lado correcto (el blanco rojo).

## Arreglo
- La caja del poste arranca a 0,16 m sobre el pivote y llega hasta 0,64 m. Lo de abajo es la base de piedra, que no tiene collider.
- Aun inclinado al tope de la junta (55°), la esquina más baja queda a 5 cm sobre el pivote. Lo verifica un test.
- No cambia nada de lo que se ve, ni el resorte, ni los límites. Vale para los dos muñecos (A y B).

## Archivos (origen → destino)
| Origen (`Logs/tanda/fisica-viento11/`) | Destino (`Assets/_Project/`) |
|---|---|
| `Editor/Map/MapWindGarden.cs` | `Editor/Map/MapWindGarden.cs` |
| `Tests/EditMode/WindGardenDummyTests.cs` (nuevo, 2 tests) | `Tests/EditMode/WindGardenDummyTests.cs` |

Instalar desde la raíz: `node Logs/tanda/fisica-viento11/instalar.cjs`. **Después:** regenerar el mapa y Build.

## Script RunCommand (opcional, sin reflexión ni rutas absolutas)
- `Logs/tanda/fisica-viento11/diagnostico-muneco.cs` funciona en Edit o en Play.
- Para cada muñeco informa a qué altura está el terreno respecto del pivote y si alguna de sus cajas se mete en algo fijo.
- Resultado esperado: **antes** de instalar, el poste tocando el terreno; **después** de regenerar, «no toca nada fijo».

## Mensaje de commit
```
Física: el muñeco del jardín de viento se hamaca (KI-204): el poste ya no se apoya en el suelo

La caja del poste arrancaba en el pivote de la junta: al inclinarse se metía en el terreno y el contacto frenaba el
giro (4° en vez de ~20° con la piedra del smoke). Ahora arranca a 0,16 m; test WindGardenDummyTests.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

## Chequeos para la PC1
1. Compila; tests EditMode verdes (`WindGardenDummyTests`, 2).
2. Después de regenerar el mapa, en `HarnessPlaySmoke`, «KI-204: jardín de viento» en verde. Se espera que el muñeco pase de unos 15–25° a menos de 6°.
3. Opcional: correr `diagnostico-muneco.cs` antes y después.
