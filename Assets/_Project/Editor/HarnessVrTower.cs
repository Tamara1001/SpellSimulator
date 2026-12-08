using System.Collections;
using UnityEngine;
using SpellSimulator.Player;
using SpellSimulator.World;
using SpellSimulator.World.Map;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Chequeo del smoke (KI-168 y KI-171): entra al tutorial de la torre con el rig de VR SIMULADO (sin visor; la cabeza es una pose
    /// fija a 1,62 m y corrida del centro). Espera en el nexo como en el menu, empieza el tutorial y comprueba: los ojos quedan a la
    /// altura del personaje sobre el piso de la terraza (no enterrados), el cuerpo sigue en el balcon y ningun nivel se da por pasado;
    /// agacharse de verdad baja la vista entera (la altura se fijo una vez); y caminar por el balcon no lo tira de la torre.
    /// Va AL FINAL del smoke: deja al jugador en modo VR hasta salir de Play.
    /// </summary>
    public static class HarnessVrTower
    {
        private const float HeadY = 1.62f, Crouch = 0.5f, WalkSpeed = 2.6f, WalkSeconds = 3f;
        /// <summary>Cuanto esta la cabeza corrida del centro del area de juego (m), hacia la torre: con el codigo viejo la capsula quedaba 1,4 m afuera, sobre el parapeto.</summary>
        private const float RoomOffset = 1.4f;

        public static IEnumerator Run(System.Action<bool, string> check)
        {
            var spawn = Object.FindFirstObjectByType<PlayerSpawn>();
            var tutorial = TowerTutorial.Instance;
            if (spawn == null || tutorial == null) { check(false, "VR torre: falta PlayerSpawn o TowerTutorial"); yield break; }
            var move = spawn.GetComponent<PlayerMovement>();
            var body = spawn.GetComponent<Rigidbody>();
            if (!PlatformDetector.SimulateVrForHarness()) { check(false, "VR torre: no se pudo simular el rig de VR"); yield break; }
            yield return null;
            Camera head = Camera.main;
            if (head == null || move == null) { check(false, "VR torre: sin camara del visor o sin PlayerMovement"); yield break; }
            // Sin visor el TrackedPoseDriver no escribe, pero se apaga igual: la cabeza es la pose falsa.
            foreach (var b in head.GetComponents<Behaviour>()) if (b != null && b.GetType().Name == "TrackedPoseDriver") b.enabled = false;
            Transform headT = head.transform;
            Vector3 terrace = SpawnRules.Terrace, tower = tutorial.transform.position;
            Vector3 inward = new Vector3(tower.x - terrace.x, 0f, tower.z - terrace.z).normalized;
            // Pose local de la cabeza dentro del rig, que al aparecer gira con el rumbo de la terraza.
            Vector3 roomOffset = Quaternion.Inverse(Quaternion.Euler(0f, SpawnRules.TerraceYaw, 0f)) * inward * RoomOffset;
            headT.localPosition = new Vector3(roomOffset.x, HeadY, roomOffset.z);

            // Menu de VR: el cuerpo espera en el nexo; despues se empieza el tutorial.
            spawn.HoldAtNexus();
            for (int i = 0; i < 5; i++) yield return null;
            spawn.Begin(false);
            for (float end = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < end;) yield return null;

            float floor = terrace.y - SpawnRules.BodyLift;
            float eyes = headT.position.y - floor;
            float feet = body.position.y - move.FeetOffset - floor;
            float radius = new Vector2(body.position.x - tower.x, body.position.z - tower.z).magnitude;
            float headErr = new Vector2(headT.position.x - terrace.x, headT.position.z - terrace.z).magnitude;
            check(Mathf.Abs(eyes - VrHeadHeight.StandEye) < 0.12f && Mathf.Abs(feet) < 0.15f && Mathf.Abs(radius - SpawnRules.TerraceOffset.magnitude) < 0.2f && headErr < 0.15f && tutorial.IsActive && tutorial.Passed == 0,
                $"VR torre (KI-168): al empezar los ojos quedan a {eyes:F2} m del piso de la terraza (pies a {feet:F2} m, cabeza a {headErr * 100f:F0} cm del punto, r {radius:F2} m, niveles {tutorial.Passed})");

            // KI-171: agacharse de verdad 50 cm baja la vista 50 cm (la referencia se fijo al empezar).
            headT.localPosition = new Vector3(roomOffset.x, HeadY - Crouch, roomOffset.z);
            yield return null;
            yield return null;
            float crouched = headT.position.y - floor;
            headT.localPosition = new Vector3(roomOffset.x, HeadY, roomOffset.z);
            yield return null;
            yield return null;
            float back = headT.position.y - floor;
            check(Mathf.Abs((eyes - crouched) - Crouch) < 0.05f && Mathf.Abs(back - eyes) < 0.05f,
                $"VR altura (KI-171): agacharse {Crouch * 100f:F0} cm de verdad baja la vista {(eyes - crouched) * 100f:F0} cm y al pararse vuelve ({back:F2} m)");

            // Caminar por el balcon en sentido horario (hacia donde se mira al aparecer) sin caer de la torre.
            float lowest = float.PositiveInfinity;
            for (float end = Time.realtimeSinceStartup + WalkSeconds; Time.realtimeSinceStartup < end;)
            {
                Vector3 r = body.position - tower;
                r.y = 0f;
                Vector3 tangent = Vector3.Cross(Vector3.up, r).normalized * -1f; // horario visto desde arriba
                Vector3 v = tangent * WalkSpeed;
                body.linearVelocity = new Vector3(v.x, body.linearVelocity.y, v.z);
                lowest = Mathf.Min(lowest, body.position.y - move.FeetOffset - floor);
                yield return null;
            }
            body.linearVelocity = Vector3.zero;
            float endRadius = new Vector2(body.position.x - tower.x, body.position.z - tower.z).magnitude;
            check(lowest > -0.3f && tutorial.Passed == 0 && endRadius < TowerBuilder.TerraceRadius,
                $"VR torre (KI-168): caminar {WalkSeconds:F0} s por el balcon no tira al jugador (pies como mucho a {lowest:F2} m, r final {endRadius:F2} m, niveles {tutorial.Passed})");

            // KI-189: con la cabeza a 80 cm del cuerpo (paso real en la habitacion), cuatro giros de 45° no mueven la capsula ni la cabeza.
            var look = spawn.GetComponent<PlayerLook>();
            // Se corre el rig (no la pose local del visor): un salto de la pose local se tomaria como recentrado (KI-190) y se desharia.
            Transform rig = headT.parent != null ? headT.parent.parent : null; // CameraVR -> CameraRootVR -> XR Origin
            if (rig != null) rig.position += new Vector3(body.position.x, headT.position.y, body.position.z) + spawn.transform.right * 0.8f - headT.position;
            yield return null;
            float bodyMoved = 0f, headMoved = 0f;
            for (int i = 0; i < 4 && look != null; i++)
            {
                Vector3 b0 = body.position, h0 = headT.position;
                look.TurnInPlace(PlayerLook.VrSnapTurnDegrees);
                bodyMoved = Mathf.Max(bodyMoved, Vector3.Distance(b0, body.position));
                headMoved = Mathf.Max(headMoved, VrRigMath.HeadError(h0, headT.position));
                yield return null;
            }
            check(look != null && rig != null && bodyMoved < 0.02f && headMoved < 0.02f,
                $"VR giro (KI-189): 4 giros de 45° con la cabeza a 80 cm del cuerpo no mueven la capsula ({bodyMoved * 100f:F1} cm) ni la cabeza ({headMoved * 100f:F1} cm)");

            // KI-194: el techo de la torre tiene colision.
            var roof = GameObject.Find("TowerRoof");
            check(roof != null && roof.GetComponent<MeshCollider>() != null && roof.GetComponent<MeshCollider>().sharedMesh != null,
                "techo de la torre con colision (KI-194)");

            // Muro macizo: en la planta baja, el medio del espesor del muro (fuera de la puerta) es solido.
            Vector3 towerBase = new Vector3(tower.x, floor - TowerBuilder.TerraceY, tower.z); // pie de la torre: centro en XZ, piso de la terraza menos su altura
            int solidHits = 0;
            for (int s = 0; s < TowerBuilder.Sides; s += 5)
            {
                if (TowerBuilder.WallOpening(s, 1)) continue;
                Vector3 p = towerBase + TowerBuilder.Polar((TowerBuilder.InnerRadius + TowerBuilder.OuterRadius) * 0.5f * 0.98f, s * 360f / TowerBuilder.Sides, 1.0f);
                foreach (var c in Physics.OverlapSphere(p, 0.05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (c is BoxCollider && c.name.StartsWith("TowerWallSolid")) { solidHits++; break; }
            }
            check(solidHits >= 3, $"torre: muro macizo en la planta baja ({solidHits} de 4 puntos dentro del espesor del muro con caja de colision)");

            // Cabeza en la pared: una pared de prueba a 0,6 m del cuerpo y la cabeza corrida 1,2 m a traves de ella: el rig la trae de este lado.
            Vector3 fwd = spawn.transform.forward; fwd.y = 0f; fwd.Normalize();
            var testWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            testWall.name = "HarnessHeadWall";
            testWall.transform.SetPositionAndRotation(new Vector3(body.position.x, headT.position.y, body.position.z) + fwd * 0.75f, Quaternion.LookRotation(fwd));
            testWall.transform.localScale = new Vector3(3f, 3f, 0.3f);
            Physics.SyncTransforms();
            if (rig != null) rig.position += new Vector3(body.position.x, headT.position.y, body.position.z) + fwd * 1.2f - headT.position;
            for (int i = 0; i < 3; i++) yield return null;
            float headAhead = Vector3.Dot(headT.position - body.position, fwd);
            Object.Destroy(testWall);
            check(rig != null && headAhead < 0.6f - VrRigMath.HeadRadius + 0.03f && headAhead > 0.2f,
                $"VR cabeza en la pared: con la cabeza 1,2 m por delante y una pared a 0,6 m, la cabeza queda de este lado ({headAhead:F2} m del cuerpo)");

            // Terraza (altura4): los 4 carteles clavados en un poste del techo, fijos y bajo los ojos; en VR sin «hueco del medio» (no hay pasillo).
            Transform tutorialRoot = tutorial.transform;
            string badCards = "";
            foreach (string n in new[] { "Note_Tutorial_Skip", "Note_Tutorial_Move", "Note_Tutorial_Crouch", "Note_Tutorial_Jump" })
            {
                Transform card = null;
                foreach (var t in tutorialRoot.GetComponentsInChildren<Transform>(true)) if (t.name == n) { card = t; break; }
                if (card == null) { badCards += n + "(falta) "; continue; }
                Vector3 local = card.position - tutorialRoot.position;
                float height = local.y - TowerBuilder.TerraceY, toPost = float.MaxValue;
                for (int p = 0; p < TowerBuilder.RoofPosts; p++)
                {
                    Vector3 post = TowerBuilder.Polar(TowerBuilder.PostRadius, p * 360f / TowerBuilder.RoofPosts, 0f);
                    toPost = Mathf.Min(toPost, new Vector2(local.x - post.x, local.z - post.z).magnitude);
                }
                var label = card.GetComponentInChildren<TMPro.TextMeshPro>(true);
                bool lies = label != null && label.text.Contains("hueco");
                if (card.GetComponent<Rigidbody>() != null || height < 1.2f || height > 1.5f || toPost > 0.3f || lies)
                    badCards += $"{n}(alto {height:F2}, poste {toPost:F2}, rb {card.GetComponent<Rigidbody>() != null}, hueco {lies}) ";
            }
            bool noBypass = GameObject.Find("Tutorial_BeamBypass") == null && GameObject.Find("Tutorial_JumpWallBypass") == null;
            check(badCards.Length == 0 && noBypass, $"terraza: carteles fijos en los postes a ~1,35 m y sin pasillo de salteo en VR (mal: {badCards}; sin pasillo {noBypass})");

            // Paso al centro de cristal (altura5): cerrado al empezar, se abre con el efecto al agacharse y saltar, y queda abierto al rearmar.
            var barrier = tutorial.CenterBarrier;
            if (barrier == null) { check(false, "terraza: falta la barrera del paso al centro (TerraceCenterGate)"); yield break; }
            bool hadLearned = TowerTutorial.TerraceLearned;
            TowerTutorial.TerraceLearned = false;
            tutorial.Begin();
            var block = barrier.GetComponent<Collider>();
            bool closedAtStart = !tutorial.CenterOpen && block != null && block.enabled && barrier.gameObject.activeInHierarchy;
            tutorial.MarkTerraceDone(true, true);
            bool opening = tutorial.CenterOpen && barrier.Opening && !block.enabled;
            float until = Time.time + TerraceRules.CenterOpenSeconds + 0.4f;
            while (Time.time < until) yield return null;
            Transform barsT = barrier.transform.Find("Bars");
            bool finished = !barrier.Opening && barsT != null && !barsT.gameObject.activeSelf;
            bool saved = TowerTutorial.TerraceLearned;
            tutorial.Begin();
            bool staysOpen = tutorial.CenterOpen && !block.enabled && barsT != null && !barsT.gameObject.activeSelf && tutorial.TerraceGateUp;
            TowerTutorial.TerraceLearned = hadLearned;
            check(closedAtStart && opening && finished && saved && staysOpen,
                $"terraza: paso al centro de cristal cerrado al empezar, se abre con efecto al agacharse y saltar y queda abierto al rearmar (cerrado {closedAtStart}, abriendo {opening}, terminado {finished}, guardado {saved}, sigue abierto con la reja puesta {staysOpen})");
        }
    }
}
