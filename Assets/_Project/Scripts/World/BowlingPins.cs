using UnityEngine;
using SpellSimulator.Lab;
using SpellSimulator.Reactions;

namespace SpellSimulator.World
{
    /// <summary>
    /// Un grupo de bolos del taller de piedra (KI-203): cuenta los caídos, prende el farolito de «hecho» del atril cuando cae la mitad
    /// o más (<see cref="TutorialPaperGuide.MarkDone"/>; queda prendido hasta el reinicio del mundo) y, a los 6 s del primero caído, los vuelve a parar donde estaban. El reinicio
    /// también los para. Sin allocations: revisa cada 0,2 s.
    /// </summary>
    [DisallowMultipleComponent]
    public class BowlingPins : MonoBehaviour
    {
        [SerializeField] private Rigidbody[] pins = new Rigidbody[0];
        [SerializeField, Tooltip("Guia del lienzo del ejercicio (atril con doneExternally): su farolito lo prenden los bolos.")] private TutorialPaperGuide guide;

        private Vector3[] startPos;
        private Quaternion[] startRot;
        private float firstDown = -1f, nextCheck;

        public int Down { get; private set; }
        public int Total => pins != null ? pins.Length : 0;
        public bool Done { get; private set; }
        /// <summary>Veces que se volvieron a parar solos (para el smoke).</summary>
        public int Resets { get; private set; }

        public Rigidbody Pin(int i) => pins[i];

        private void Awake()
        {
            int n = Total;
            startPos = new Vector3[n];
            startRot = new Quaternion[n];
            for (int i = 0; i < n; i++)
            {
                if (pins[i] == null) continue;
                startPos[i] = pins[i].position;
                startRot[i] = pins[i].rotation;
            }
        }

        private void OnEnable() => MagicWorld.WorldReset += ResetAll;
        private void OnDisable() => MagicWorld.WorldReset -= ResetAll;

        private void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.2f;
            int down = 0;
            for (int i = 0; i < Total; i++)
            {
                var p = pins[i];
                if (p == null) continue;
                float tilt = Vector3.Angle(p.transform.up, startRot[i] * Vector3.up);
                if (BowlingPinsMath.IsDown(tilt, Vector3.Distance(p.position, startPos[i]))) down++;
            }
            Down = down;
            if (down > 0 && firstDown < 0f) firstDown = Time.time;
            if (!Done && BowlingPinsMath.IsDone(down, Total))
            {
                Done = true;
                if (guide != null) guide.MarkDone(true);
            }
            if (BowlingPinsMath.ShouldReset(Time.time, firstDown))
            {
                StandUp();
                Resets++;
            }
        }

        /// <summary>Vuelve a parar todos los bolos (sin apagar el farolito).</summary>
        public void StandUp()
        {
            for (int i = 0; i < Total; i++)
            {
                var p = pins[i];
                if (p == null) continue;
                p.linearVelocity = Vector3.zero;
                p.angularVelocity = Vector3.zero;
                p.position = startPos[i];
                p.rotation = startRot[i];
                p.transform.SetPositionAndRotation(startPos[i], startRot[i]);
                p.Sleep();
            }
            firstDown = -1f;
            Down = 0;
        }

        /// <summary>Reinicio del mundo: bolos parados y farolito apagado.</summary>
        public void ResetAll()
        {
            StandUp();
            Done = false;
            if (guide != null) guide.MarkDone(false);
        }
    }
}
