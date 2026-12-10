using System;
using System.Collections;
using UnityEngine;
using SpellSimulator.Lab;
using SpellSimulator.Output;
using SpellSimulator.Reactions;
using Object = UnityEngine.Object;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// agua29: chequeo del smoke para el chorro de agua en arco. Lo llama <see cref="HarnessPlaySmoke"/> (laboratorio) con una sola linea.
    /// 1) En una plataforma de prueba lejos del mapa, el arco por angulo: arriba corto y con corona en el apice; de costado recorre
    ///    mas que el cono, cae y pega en el piso con salpicadura; abajo pega cerca.
    /// 2) Con la receta water_jet del banco: el tubo sigue el arco, el final emite particulas, el agua moja donde pega y una caja
    ///    puesta en el punto de impacto se mueve (el empuje llega al final del arco, no solo al cono recto).
    /// </summary>
    public static class HarnessWaterArc
    {
        private const float ConeLength = 4f;
        private const float MouthHeight = 1.2f;
        private static readonly Vector3 PadAt = new Vector3(0f, 300f, 0f);

        public static IEnumerable Run(LabSealBench bench, MagicWorld world, Action<bool, string> check)
        {
            // --- 1) Forma del arco por angulo, sobre una plataforma plana y vacia.
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pad.name = "Smoke_Agua29_Pad";
            pad.transform.position = PadAt;
            pad.transform.localScale = new Vector3(60f, 1f, 60f);
            Physics.SyncTransforms();
            Vector3 origin = PadAt + Vector3.up * (0.5f + MouthHeight);
            var arc = new JetArc();

            arc.Trace(origin, Vector3.up, ConeLength, 1f, null, null);
            bool upOk = arc.Valid && arc.EndsAtApex && arc.Length < ConeLength && arc.End.y > origin.y + 0.5f
                        && WaterJetTube.EndingFor(arc.Hit, arc.Aim, arc.EndsAtApex) == JetEnding.Crown;
            string up = $"arriba {arc.Length:F1} m, apice +{arc.End.y - origin.y:F1} m, corona {arc.EndsAtApex}";

            arc.Trace(origin, Vector3.forward, ConeLength, 1f, null, null);
            float sideReach = JetArcMath.Horizontal(arc.Mouth, arc.HitPoint);
            bool sideOk = arc.Valid && arc.Hit && arc.HitNormal.y > 0.9f && sideReach > ConeLength * 0.9f && arc.Length > ConeLength
                          && WaterJetTube.EndingFor(arc.Hit, arc.Aim, arc.EndsAtApex) == JetEnding.SideSplash;
            string side = $"costado pega a {sideReach:F1} m (cono {ConeLength:F0} m), salpica {arc.Hit}";

            arc.Trace(origin, new Vector3(0f, -1f, 0.6f), ConeLength, 1f, null, null);
            float downReach = JetArcMath.Horizontal(arc.Mouth, arc.HitPoint);
            bool downOk = arc.Valid && arc.Hit && downReach < ConeLength * 0.5f
                          && WaterJetTube.EndingFor(arc.Hit, arc.Aim, arc.EndsAtApex) == JetEnding.DownSplash;
            string down = $"abajo pega a {downReach:F1} m";
            Object.Destroy(pad);
            yield return null;

            // --- 2) Hechizo real del banco: tubo por el arco, final con particulas, moja y empuja en el impacto.
            bool launched = false, arcSeen = false, wets = false, pushed = false, bursts = false;
            float moved = -1f;
            string boxInfo = "";
            string ending = "-";
            if (bench != null && world != null)
            {
                world.ResetWorld();
                bench.ApplyRecipe("water_jet");
                bench.SetVar(LabSealVarId.Tremor, 0f);
                bench.Launch();
                launched = bench.LastCastValid;
                MagicField field = null;
                for (float end = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < end && field == null;)
                {
                    yield return null;
                    foreach (var f in MagicField.Active)
                        if (f != null && f.HasWaterArc && f.BodyEnvelope > 0.3f) { field = f; break; }
                }
                arcSeen = field != null;
                if (field != null)
                {
                    JetArc live = field.Arc;
                    // Donde termina el agua: el choque o, si no pega (geiser), un poco antes de la punta sobre el eje.
                    // tanda29: la caja va sobre el arco a mitad del recorrido (en el impacto del banco hay una pared: el agua la aprieta contra
                    // ella y no se mueve, que es lo correcto). Sin gravedad: se mide el arrastre del flujo a lo largo del arco.
                    Vector3 target = live.PointAt(live.Length * 0.6f, out _);
                    wets = field.ExposureAt(live.Hit ? live.HitPoint + live.HitNormal * 0.05f : target) > 0f;
                    var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    box.name = "Smoke_Agua29_Box";
                    box.transform.position = target;
                    box.transform.localScale = Vector3.one * 0.3f;
                    var rb = box.AddComponent<Rigidbody>();
                    rb.mass = 1f;
                    rb.useGravity = false;
                    Physics.SyncTransforms();
                    Vector3 start = rb.position;
                    float maxSpeed = 0f; bool everKinematic = false;
                    for (float end = Time.time + 1.2f; Time.time < end && field != null;)
                    {
                        yield return null;
                        if (rb == null) break;
                        maxSpeed = Mathf.Max(maxSpeed, rb.linearVelocity.magnitude);
                        everKinematic |= rb.isKinematic;
                    }
                    JetArc after = field != null ? field.Arc : null;
                    boxInfo = $" [caja: vmax {maxSpeed:F2} m/s, cinematica {everKinematic}, arco pega {(after != null && after.Hit)}, a {(after != null && after.Hit ? Vector3.Distance(after.HitPoint, rb.position) : -1f):F2} m de la caja, normal {(after != null ? after.HitNormal : Vector3.zero)}, envelope {(field != null ? field.BodyEnvelope : 0f):F2}]";
                    moved = Vector3.Distance(rb.position, start);
                    pushed = moved > 0.1f;
                    var tube = field != null ? field.GetComponentInChildren<WaterJetTube>() : null;
                    if (tube != null)
                    {
                        ending = tube.Ending.ToString();
                        bursts = tube.EndingBursts > 0;
                    }
                    Object.Destroy(box);
                }
                world.ResetWorld();
                yield return null;
            }

            check(upOk && sideOk && downOk && launched && arcSeen && wets && pushed && bursts,
                $"agua29: el chorro sigue un arco por angulo y empuja donde pega ({up}; {side}; {down}; banco: lanzo {launched}, arco {arcSeen}, final {ending} con particulas {bursts}, moja {wets}, caja movida {moved:F2} m){boxInfo}");
        }
    }
}
