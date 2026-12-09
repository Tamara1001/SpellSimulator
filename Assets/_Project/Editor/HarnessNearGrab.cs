using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;
using SpellSimulator.World;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Chequeo del smoke para el agarre de cerca con mandos (matriz de agarre, punto 3), sin visor. En una escena de fisica aparte
    /// copia objetos agarrables reales (herramientas, hojas, objetos con cuerpo) y pone un «mando» 6 cm encima de cada uno.
    /// Compara el rayo de siempre (horizontal, como sale del mando en pose natural) con el rayo cercano de <see cref="VrNearGrab"/>.
    /// Devuelve null si el rayo cercano toca todos; <paramref name="report"/> trae cuantos toca cada uno.
    /// </summary>
    public static class HarnessNearGrab
    {
        private const float Above = 0.06f;
        private const int MaxItems = 8;
        private static int sceneCount; // nombres unicos: la escena se descarga asincronica

        public static string Run(out string report)
        {
            report = "";
            List<GameObject> sources = PickSources();
            if (sources.Count < 3) return "agarre de cerca: faltan objetos agarrables para copiar (" + sources.Count + ")";
            Scene scene = SceneManager.CreateScene("HarnessNearGrab" + (++sceneCount), new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            PhysicsScene physics = scene.GetPhysicsScene();
            var buffer = new Collider[24];
            int near = 0, far = 0;
            var missed = new List<string>();
            try
            {
                for (int i = 0; i < sources.Count; i++)
                {
                    Vector3 at = new Vector3(60f + i * 2f, -430f, 0f);
                    GameObject copy = Object.Instantiate(sources[i], at, sources[i].transform.rotation);
                    SceneManager.MoveGameObjectToScene(copy, scene);
                    foreach (Rigidbody rb in copy.GetComponentsInChildren<Rigidbody>()) rb.useGravity = false; // quietos, sin cambiar si son dinamicos (eso decide si se agarran)
                    physics.Simulate(0.0001f); // que la escena registre los colliders movidos
                    Physics.SyncTransforms();
                    if (!TryBounds(copy, out Bounds b)) continue;
                    // Encima del collider mas alto (en un atril el centro de arriba es aire: el travesaño no tiene collider, KI-198).
                    Vector3 palm = TopPalm(copy, Above);
                    // Rayo de siempre con el mando en pose natural: sale hacia adelante, por encima del objeto.
                    if (HitsCopy(physics, new Ray(palm, Vector3.forward), copy)) far++;
                    Collider pick = VrNearGrab.Find(physics, palm, VrNearGrab.Radius, null, buffer);
                    bool ok = pick != null && pick.transform.IsChildOf(copy.transform)
                              && HitsCopy(physics, VrNearGrab.AimAt(palm, VrNearGrab.AimPoint(pick, palm), Vector3.forward), copy);
                    if (ok) near++;
                    else missed.Add(sources[i].name);
                }
            }
            catch (System.Exception e)
            {
                return "agarre de cerca: excepcion " + e.Message;
            }
            finally
            {
                SceneManager.UnloadSceneAsync(scene);
            }
            report = $"mando {Above * 100f:F0} cm encima de {sources.Count} objetos: rayo de siempre toca {far}, rayo cercano toca {near}"
                     + (missed.Count > 0 ? " (falla: " + string.Join(", ", missed) + ")" : "");
            return near == sources.Count ? null : "agarre de cerca: el rayo cercano no toca " + string.Join(", ", missed);
        }

        /// <summary>
        /// Agarre-vr3: lo chico apoyado en una MESA. Copia los mismos objetos sobre una mesa (caja estatica como las de TowerBuilder)
        /// y prueba dos cosas por objeto: (1) de cerca, con el mando 8 cm arriba, la mesa no gana y se elige el objeto; (2) de lejos,
        /// con el mando 1 m atras y 0,5 m arriba, apuntando a la tapa 5 cm detras del objeto: sin ayuda el rayo pega en la mesa, con
        /// <see cref="VrAimAssist"/> apunta al objeto. Devuelve null si los dos casos andan con todos.
        /// </summary>
        public static string RunTable(out string report)
        {
            report = "";
            List<GameObject> sources = PickSources();
            sources.RemoveAll(go => !TryBounds(go, out Bounds sb) || Mathf.Max(sb.size.x, Mathf.Max(sb.size.y, sb.size.z)) > SmallSize); // atriles y cajas grandes no van en la mesa
            if (sources.Count < 3) return "mesa: faltan objetos agarrables para copiar (" + sources.Count + ")";
            Scene scene = SceneManager.CreateScene("HarnessNearGrabTable" + (++sceneCount), new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            PhysicsScene physics = scene.GetPhysicsScene();
            var buffer = new Collider[24];
            var hits = new RaycastHit[24];
            int near = 0, rawFar = 0, assisted = 0;
            var missed = new List<string>();
            try
            {
                for (int i = 0; i < sources.Count; i++)
                {
                    Vector3 top = new Vector3(60f + i * 3f, -440f, 0f);
                    var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    table.name = "Mesa";
                    table.transform.position = top + new Vector3(0f, -0.41f, 0f);
                    table.transform.localScale = new Vector3(1.6f, 0.82f, 1.2f);
                    SceneManager.MoveGameObjectToScene(table, scene);
                    GameObject copy = Object.Instantiate(sources[i], top, sources[i].transform.rotation);
                    SceneManager.MoveGameObjectToScene(copy, scene);
                    foreach (Rigidbody rb in copy.GetComponentsInChildren<Rigidbody>()) rb.useGravity = false;
                    Physics.SyncTransforms();
                    if (!TryBounds(copy, out Bounds b)) continue;
                    copy.transform.position += new Vector3(top.x - b.center.x, top.y - b.min.y + 0.001f, top.z - b.center.z); // apoyado en el centro de la tapa
                    physics.Simulate(0.0001f);
                    Physics.SyncTransforms();
                    TryBounds(copy, out b);

                    Vector3 palm = TopPalm(copy, 0.08f);
                    Collider pick = VrNearGrab.Find(physics, palm, VrNearGrab.Radius, null, buffer);
                    bool nearOk = pick != null && pick.transform.IsChildOf(copy.transform);
                    if (nearOk) near++;

                    // 5 cm detras de la pieza REAL, no de su caja: un pincel finito girado en diagonal tiene la caja llena de aire y
                    // el punto «5 cm detras de la caja» quedaba a 12 cm del pincel, fuera del cono de 4° (fallo intermitente segun que
                    // pincel tocaba en la muestra y como estaba girado).
                    Vector3 back = BackPoint(copy, new Vector3(top.x, top.y, b.max.z));
                    Vector3 hand = new Vector3(back.x, top.y + 0.5f, b.min.z - 1f);
                    Vector3 spot = new Vector3(back.x, top.y, back.z + 0.05f);
                    var ray = new Ray(hand, (spot - hand).normalized);
                    bool raw = VrAimAssist.FirstHit(physics, ray, 3f, null, hits, out RaycastHit first) && first.collider.transform.IsChildOf(copy.transform);
                    if (raw) rawFar++;
                    Collider aim = raw ? first.collider : VrAimAssist.Find(physics, ray, 3f, null, null, hits, buffer);
                    bool farOk = aim != null && aim.transform.IsChildOf(copy.transform)
                                 && (raw || HitsCopy(physics, VrAimAssist.AimAt(hand, aim, ray.direction), copy, 3f));
                    if (farOk) assisted++;
                    if (!nearOk || !farOk) missed.Add(sources[i].name + (nearOk ? "" : " (cerca)") + (farOk ? "" : " (lejos)"));
                }
            }
            catch (System.Exception e)
            {
                return "mesa: excepcion " + e.Message;
            }
            finally
            {
                SceneManager.UnloadSceneAsync(scene);
            }
            report = $"{sources.Count} objetos sobre la mesa: de cerca elige el objeto en {near}; de lejos el rayo solo toca {rawFar}, con ayuda {assisted}"
                     + (missed.Count > 0 ? " (falla: " + string.Join(", ", missed) + ")" : "");
            return near == sources.Count && assisted == sources.Count ? null : "mesa: no agarra " + string.Join(", ", missed);
        }

        /// <summary>
        /// Objetos sueltos del mapa que se agarran: herramientas, un lienzo suelto, uno acoplado a un atril (su collider es trigger) y
        /// algo con cuerpo dinamico. Cada grupo se recorre por nombre: el orden de Find no esta fijo y la muestra cambiaba entre
        /// corridas (smoke16-rayo: tras regenerar el mapa entro Easel_Lake0_A_Canvas, acoplado, y el chequeo no miraba triggers).
        /// </summary>
        private static List<GameObject> PickSources()
        {
            var list = new List<GameObject>();
            var seen = new HashSet<string>();
            foreach (PhysicalTool t in ByName(Object.FindObjectsByType<PhysicalTool>(FindObjectsSortMode.None))) Add(list, seen, t.gameObject, "tool:" + t.Kind);
            foreach (PhysicalCanvas c in ByName(Object.FindObjectsByType<PhysicalCanvas>(FindObjectsSortMode.None)))
                Add(list, seen, c.gameObject, c.Docked ? "canvas:atril" : "canvas");
            foreach (Movable m in ByName(Object.FindObjectsByType<Movable>(FindObjectsSortMode.None))) Add(list, seen, m.gameObject, "movable");
            list.Sort((x, y) => string.CompareOrdinal(x.name, y.name)); // misma muestra en cada corrida (el orden de Find no esta fijo)
            return list;
        }

        private static T[] ByName<T>(T[] items) where T : Component
        {
            System.Array.Sort(items, (x, y) => string.CompareOrdinal(x.name, y.name));
            return items;
        }

        private static void Add(List<GameObject> list, HashSet<string> seen, GameObject go, string key)
        {
            if (list.Count >= MaxItems || !go.activeInHierarchy || go.transform.parent != null || seen.Contains(key)) return;
            Collider c = go.GetComponentInChildren<Collider>();
            if (c == null || !c.enabled || go.GetComponentInParent<IInteractable>() == null && go.GetComponent<Rigidbody>() == null) return;
            if (c.bounds.size.magnitude > 2.5f) return; // los atriles grandes no se agarran «con la mano encima»
            seen.Add(key);
            list.Add(go);
        }

        private static bool HitsCopy(PhysicsScene physics, Ray ray, GameObject copy, float reach = 0.5f) =>
            physics.Raycast(ray.origin, ray.direction, out RaycastHit hit, reach, ~0, QueryTriggerInteraction.Collide)
            && hit.collider.transform.IsChildOf(copy.transform);

        /// <summary>Lo que entra en la prueba de la mesa: lado mayor de hasta 70 cm (hojas, plumas, frascos, cuadernos).</summary>
        private const float SmallSize = 0.7f;

        /// <summary>
        /// Un punto <paramref name="above"/> encima del centro de arriba del collider mas alto del objeto. Los solidos primero; si no
        /// tiene ninguno (un lienzo acoplado a un atril es trigger, y el agarre de cerca igual lo encuentra), el trigger mas alto.
        /// </summary>
        private static Vector3 TopPalm(GameObject go, float above)
        {
            Collider top = null;
            foreach (bool triggers in new[] { false, true })
            {
                foreach (Collider c in go.GetComponentsInChildren<Collider>())
                    if (c.enabled && c.isTrigger == triggers && (top == null || c.bounds.max.y > top.bounds.max.y)) top = c;
                if (top != null) break;
            }
            if (top == null) { TryBounds(go, out Bounds b); return new Vector3(b.center.x, b.max.y + above, b.center.z); }
            Bounds tb = top.bounds;
            // El punto del collider mas cercano al centro de arriba de su caja (en una pata inclinada, la caja tiene aire).
            Vector3 onTop = VrNearGrab.NearestPoint(top, new Vector3(tb.center.x, tb.max.y, tb.center.z));
            return onTop + Vector3.up * above;
        }

        /// <summary>El punto de las piezas solidas del objeto mas cercano a <paramref name="guess"/> (la pieza real, no la caja).</summary>
        private static Vector3 BackPoint(GameObject go, Vector3 guess)
        {
            Vector3 best = guess;
            float bestDistance = float.MaxValue;
            foreach (Collider c in go.GetComponentsInChildren<Collider>())
            {
                if (!c.enabled || c.isTrigger) continue;
                Vector3 p = VrNearGrab.NearestPoint(c, guess);
                float d = (p - guess).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = p; }
            }
            return best;
        }

        private static bool TryBounds(GameObject go, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            foreach (Collider c in go.GetComponentsInChildren<Collider>())
            {
                if (!c.enabled) continue;
                if (any) bounds.Encapsulate(c.bounds);
                else { bounds = c.bounds; any = true; }
            }
            return any;
        }
    }
}
