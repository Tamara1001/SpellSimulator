using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Lab;
using SpellSimulator.Player;
using SpellSimulator.World;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Chequeo del smoke para la vista de frente en VR (agarre-vr5), sin visor. Con lienzos REALES del mapa (uno de tutorial con
    /// guia, uno de atril y uno fijo/suelto): los trae delante de una cabeza de prueba, mira que quede a la distancia del brazo, de
    /// frente y que un rayo desde los ojos le pegue (asi la pluma y la mano dibujan en el), y que al devolverlo quede EXACTO
    /// (padre, pose local y cuerpo). El de tutorial ademas vuelve solo al lanzarse un sello. Devuelve null si todo anda.
    /// </summary>
    public static class HarnessVrCanvasView
    {
        public static string Run(out string report)
        {
            report = "";
            var interactor = Object.FindFirstObjectByType<PlayerInteractor>();
            if (interactor == null) return "vista de frente: no hay jugador";
            List<DrawingCanvas> picks = Pick(out string kinds);
            if (picks.Count == 0) return "vista de frente: no hay lienzos para probar";
            var head = new GameObject("CabezaVistaFrente").transform;
            var problems = new List<string>();
            int ok = 0;
            try
            {
                foreach (DrawingCanvas canvas in picks)
                {
                    string why = Probe(interactor, canvas, head);
                    if (why == null) ok++;
                    else problems.Add(canvas.name + ": " + why);
                }
            }
            catch (System.Exception e)
            {
                problems.Add("excepcion " + e.Message);
            }
            finally
            {
                interactor.EndVrCanvasView(true);
                Object.DestroyImmediate(head.gameObject);
            }
            report = $"{ok}/{picks.Count} lienzos ({kinds}) vienen de frente, se dibujan y vuelven exactos"
                     + (problems.Count > 0 ? " (falla: " + string.Join("; ", problems) + ")" : "");
            return problems.Count == 0 ? null : "vista de frente: " + string.Join("; ", problems);
        }

        private static string Probe(PlayerInteractor interactor, DrawingCanvas canvas, Transform head)
        {
            Transform t = canvas.transform;
            Transform parent = t.parent;
            Vector3 localPos = t.localPosition;
            Quaternion localRot = t.localRotation;
            var rb = t.GetComponent<Rigidbody>();
            bool kinematic = rb != null && rb.isKinematic;

            // Cabeza de prueba 1,5 m delante de la cara con tinta, mirando al lienzo.
            Vector3 face = canvas.FaceNormal;
            Vector3 flat = new Vector3(face.x, 0f, face.z);
            if (flat.sqrMagnitude < 1e-4f) flat = Vector3.back; // acostado: desde un costado
            Vector3 eye = t.position + flat.normalized * 1.5f;
            eye.y = t.position.y + 1.2f;
            head.position = eye;
            head.rotation = Quaternion.LookRotation(-flat.normalized, Vector3.up);

            if (!interactor.PresentVrCanvas(canvas, head)) return "no se presenta (" + (interactor.VrViewBlocker(canvas) ?? "sin cabeza") + ")";
            if (interactor.VrViewCanvas != canvas) return "no quedo presentado";
            Physics.SyncTransforms();
            Vector3 center = t.TransformPoint(CenterLocal(canvas)); // centro de la superficie
            Vector3 toEye = eye - canvas.transform.position;
            float distance = new Vector2(toEye.x, toEye.z).magnitude;
            if (distance < VrCanvasViewMath.MinDistance - 0.25f || distance > VrCanvasViewMath.MaxDistance + 0.25f)
                return $"distancia {distance:F2} m";
            if (Vector3.Dot(canvas.FaceNormal, toEye.normalized) < 0.8f) return "la tinta no mira a los ojos";
            string blocked = EyeRayBlocker(eye, center, canvas);
            if (blocked != null) return "un rayo desde los ojos no le pega (no se podria dibujar): " + blocked;

            bool tutorial = canvas.GetComponent<TutorialPaperGuide>() != null;
            if (tutorial)
            {
                // Se lanza un sello desde el lienzo presentado: vuelve antes de que salga el efecto.
                interactor.OnVrViewSpell(new Compiler.SpellIR { valid = true, active = true }, canvas);
                if (interactor.VrViewCanvas != null) return "no volvio al lanzarse el sello";
            }
            else interactor.EndVrCanvasView(true);

            if (t.parent != parent) return "cambio de padre";
            if ((t.localPosition - localPos).sqrMagnitude > 1e-8f || Quaternion.Angle(t.localRotation, localRot) > 0.01f) return "no volvio exacto";
            if (rb != null && rb.isKinematic != kinematic) return "el cuerpo no quedo como estaba";
            return null;
        }

        /// <summary>
        /// smoke21: ¿un rayo de los ojos al centro llega al lienzo como lo hace la pluma? La pluma raycastea solo la capa de lienzos
        /// (PhysicalTool.canvasLayer), asi que los triggers ajenos (zonas de pista, calcomanias de tinta KI-235, sensores) no la tapan:
        /// se saltean. Lo que si tapa es un collider SOLIDO antes del lienzo. Devuelve null si llega, o que lo tapa / por que no lo encuentra.
        /// </summary>
        private static string EyeRayBlocker(Vector3 eye, Vector3 center, DrawingCanvas canvas)
        {
            Vector3 dir = (center - eye).normalized;
            RaycastHit[] hits = Physics.RaycastAll(eye, dir, 3f, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit h in hits)
            {
                if (h.collider.GetComponentInParent<DrawingCanvas>() == canvas) return null;
                if (h.collider.isTrigger) continue;
                return $"lo tapa {Path(h.collider.transform)} ({h.collider.GetType().Name}, capa {LayerMask.LayerToName(h.collider.gameObject.layer)}, a {h.distance:F2} m)";
            }
            // No lo encontro: el estado de sus colliders.
            var parts = new List<string>();
            foreach (Collider c in canvas.GetComponentsInChildren<Collider>(true))
                parts.Add($"{c.GetType().Name} {(c.enabled && c.gameObject.activeInHierarchy ? "prendido" : "APAGADO")}{(c.isTrigger ? " trigger" : "")} " +
                          $"capa {LayerMask.LayerToName(c.gameObject.layer)}, a {Mathf.Sqrt(c.bounds.SqrDistance(center)):F2} m del centro, " +
                          $"ojos {eye} centro {center} ojos dentro del collider {c.bounds.Contains(eye)}, rayo {(center - eye).magnitude:F2} m, " +
                          $"punto mas cercano a los ojos {Mathf.Sqrt(c.bounds.SqrDistance(eye)):F2} m, cuerpo {(c.attachedRigidbody != null ? (c.attachedRigidbody.isKinematic ? "cinematico" : "dinamico") : "sin")}");
            return "el rayo no encuentra el lienzo (" + hits.Length + " impactos; colliders del lienzo: " +
                   (parts.Count > 0 ? string.Join(", ", parts) : "ninguno") + ")";
        }

        private static string Path(Transform t)
        {
            string p = t.name;
            for (int i = 0; i < 2 && t.parent != null; i++) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }

        private static Vector3 CenterLocal(DrawingCanvas canvas)
        {
            Vector3 scaled = canvas.CenterOffsetLocalScaled;
            Vector3 s = canvas.transform.lossyScale;
            return new Vector3(s.x != 0f ? scaled.x / s.x : 0f, s.y != 0f ? scaled.y / s.y : 0f, s.z != 0f ? scaled.z / s.z : 0f);
        }

        /// <summary>Uno de tutorial con guia, uno de atril (ocupante de un CanvasEasel) y uno mas (suelto o fijo), si hay.</summary>
        private static List<DrawingCanvas> Pick(out string kinds)
        {
            var list = new List<DrawingCanvas>();
            var names = new List<string>();
            // smoke29: solo lienzos del mapa. Las copias de HarnessNearGrab/HarnessPassThrough viven en escenas aparte (descarga asincrona: siguen
            // ahi un rato) con su propia fisica, y un rayo del mundo principal nunca las toca.
            var mainScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            TutorialPaperGuide guide = null;
            foreach (TutorialPaperGuide g in Object.FindObjectsByType<TutorialPaperGuide>(FindObjectsSortMode.None))
                if (g.gameObject.scene == mainScene && g.isActiveAndEnabled) { guide = g; break; }
            if (guide != null && guide.TryGetComponent(out DrawingCanvas tc)) { list.Add(tc); names.Add("tutorial"); }
            foreach (CanvasEasel easel in Object.FindObjectsByType<CanvasEasel>(FindObjectsSortMode.None))
            {
                if (easel.gameObject.scene != mainScene || easel.Occupant == null || !easel.Occupant.TryGetComponent(out DrawingCanvas ec) || list.Contains(ec)) continue;
                list.Add(ec);
                names.Add("atril");
                break;
            }
            foreach (PhysicalCanvas pc in Object.FindObjectsByType<PhysicalCanvas>(FindObjectsSortMode.None))
            {
                if (pc.gameObject.scene != mainScene || pc.IsHeld || pc.Easel != null || !pc.TryGetComponent(out DrawingCanvas lc) || !lc.isActiveAndEnabled || list.Contains(lc)) continue;
                list.Add(lc);
                names.Add("suelto");
                break;
            }
            kinds = string.Join(", ", names);
            return list;
        }
    }
}
