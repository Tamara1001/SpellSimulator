using System.Collections;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Player;
using SpellSimulator.World;
using SpellSimulator.World.Companion;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// buddy-escalera (Tamara: «Brushbuddy no puede bajar escaleras»): pone al Brushbuddy arriba de la rampa de la torre, al jugador
    /// abajo (quieto) y mide, cuadro a cuadro, si baja caminando por la rampa (altura, estado, saltos de posicion = reapariciones).
    /// Menu «SpellSimulator/Harness/Run Buddy Stairs» (resultado y serie en Logs/harness-buddystairs.txt) y chequeo del smoke
    /// (<see cref="Run"/>).
    /// </summary>
    public static class HarnessBuddyStairs
    {
        private const string FlagKey = "HarnessBuddyStairs.Running";
        private const int WarmupFrames = 60;
        private static readonly string ResultPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "harness-buddystairs.txt"));
        private static IEnumerator routine;
        private static int startFrame = -1;
        private static string report, series;

        /// <summary>Radio medio de la rampa (m) y angulos (grados; 0 = este abajo, 180 = oeste arriba) del Brushbuddy y del jugador.</summary>
        private const float Radius = 5f, BuddyAngle = 165f, PlayerAngle = 95f, Seconds = 14f;

        [MenuItem("SpellSimulator/Harness/Run Buddy Stairs")]
        public static void Start()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            File.WriteAllText(ResultPath, "RUNNING");
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            SessionState.SetBool(FlagKey, true);
            startFrame = -1;
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        private static void Hook() => EditorApplication.update += Tick;

        private static void Tick()
        {
            if (!SessionState.GetBool(FlagKey, false) || !EditorApplication.isPlaying) return;
            if (routine == null)
            {
                if (startFrame < 0) { startFrame = Time.frameCount; return; }
                if (Time.frameCount - startFrame < WarmupFrames) return;
                routine = Run((ok, msg) => report = (ok ? "PASS " : "FAIL ") + msg);
            }
            bool more;
            try { more = routine.MoveNext(); }
            catch (System.Exception e) { report = "FAIL excepcion: " + e; more = false; }
            if (more) return;
            routine = null;
            SessionState.SetBool(FlagKey, false);
            File.WriteAllText(ResultPath, (report ?? "FAIL sin resultado") + "\n" + series);
            EditorApplication.isPlaying = false;
        }

        /// <summary>Corre la medicion (varios cuadros reales) y reporta con <paramref name="check"/>; la serie queda en el archivo.</summary>
        public static IEnumerator Run(System.Action<bool, string> check)
        {
            TowerTutorial tutorial = null; Brushbuddy buddy = null; IPlayerContext player = null; PlayerSpawn spawn = null;
            int waitEnd = Time.frameCount + 600;   // hasta ~10 s a que aparezcan (el Brushbuddy nace con el jugador)
            while (Time.frameCount < waitEnd)
            {
                tutorial = Object.FindFirstObjectByType<TowerTutorial>(FindObjectsInactive.Include);
                buddy = BrushbuddySpawner.Current;
                player = PlayerRegistry.Local;
                spawn = Object.FindFirstObjectByType<PlayerSpawn>();
                if (tutorial != null && buddy != null && player != null && player.Root != null && spawn != null) break;
                yield return null;
            }
            if (tutorial == null || buddy == null || player == null || player.Root == null || spawn == null)
            {
                check(false, $"Brushbuddy escalera: falta la torre ({tutorial != null}), el Brushbuddy ({buddy != null}) o el jugador ({player != null}, {spawn != null})");
                yield break;
            }
            for (int settle = Time.frameCount + 20; Time.frameCount < settle;) yield return null;   // que termine de aparecer
            var move = spawn.GetComponent<PlayerMovement>();
            var playerBody = spawn.GetComponent<Rigidbody>();
            var body = buddy.GetComponent<Rigidbody>();
            Vector3 o = tutorial.transform.position;
            Vector3 buddyAt = RampPoint(o, BuddyAngle), playerAt = RampPoint(o, PlayerAngle);
            float feet = move != null ? move.FeetOffset : 1f;

            bool playerWasKinematic = playerBody.isKinematic;
            Vector3 playerHome = playerBody.position, buddyHome = body.position;
            playerBody.linearVelocity = Vector3.zero;
            playerBody.position = playerAt + Vector3.up * (feet + 0.05f);
            player.Root.position = playerBody.position;
            playerBody.isKinematic = true;   // quieto: lo que se mide es el Brushbuddy
            Physics.SyncTransforms();
            body.linearVelocity = Vector3.zero;
            body.position = buddyAt + Vector3.up * 0.05f;
            buddy.transform.position = body.position;
            Vector3 toPlayer = playerAt - buddyAt; toPlayer.y = 0f;
            body.rotation = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
            Physics.SyncTransforms();

            var sb = new StringBuilder();
            float startY = body.position.y, targetY = playerAt.y;
            float minY = startY, maxJump = 0f, airSeconds = 0f, bestFlat = float.PositiveInfinity;
            Vector3 last = body.position;
            int airFrames = 0, frames = 0;
            float t0 = Time.time, nextLog = 0f;
            while (Time.time - t0 < Seconds)
            {
                yield return null;
                frames++;
                Vector3 p = body.position;
                float jump = Vector3.Distance(p, last);
                if (jump > maxJump) maxJump = jump;
                last = p;
                if (p.y < minY) minY = p.y;
                if (buddy.State == BuddyState.Airborne) { airFrames++; airSeconds += Time.deltaTime; }
                Vector3 d = player.Root.position - p; d.y = 0f;
                if (d.magnitude < bestFlat) bestFlat = d.magnitude;
                if (Time.time - t0 >= nextLog)
                {
                    nextLog += 0.5f;
                    sb.AppendLine($"t={Time.time - t0:F1} y={p.y - o.y:F2} (jugador {targetY - o.y:F2}) {buddy.State} velocidad={buddy.GroundSpeed:F2} " +
                                  $"suelo={buddy.Senses.Grounded} aire={buddy.Senses.AirTime:F2} dist={buddy.DistanceToPlayer:F1}");
                }
            }
            float descended = startY - minY;
            float wanted = startY - targetY;
            bool teleported = maxJump > 1.5f;
            bool ok = descended > wanted * 0.6f && !teleported && airSeconds < 1.5f && bestFlat < 2.2f;
            string msg = $"Brushbuddy baja la escalera de la torre: bajó {descended:F2} de {wanted:F2} m (se detiene a ~1,5 m del jugador) en {Seconds:F0} s, a {bestFlat:F1} m del jugador, " +
                         $"{airSeconds:F1} s en el aire, salto máximo por cuadro {maxJump:F2} m ({(teleported ? "reapareció" : "caminando")})";
            series = sb.ToString();
            check(ok, msg);

            playerBody.isKinematic = playerWasKinematic;
            playerBody.position = playerHome;
            player.Root.position = playerHome;
            buddy.TeleportBehindPlayer();
            Physics.SyncTransforms();
        }

        private static Vector3 RampPoint(Vector3 tower, float angleDeg)
        {
            float y = TowerBuilder.RampY(0, angleDeg);
            Vector3 p = TowerBuilder.Polar(Radius, angleDeg, y);
            return new Vector3(tower.x + p.x, tower.y + p.y + 0.02f, tower.z + p.z);
        }
    }
}
