using System.Collections;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Player.Spectator;
using SpellSimulator.Trailer;

namespace SpellSimulator.EditorTools.Trailer
{
    /// <summary>
    /// Smoke del trailer (Docs/TRAILER_PLAN.md): una toma mínima con un actor que dibuja fuego y lanza. Revisa que el actor se registre
    /// como jugador no local (lo ve el espectador), que tenga cuerpo, lienzo y trazos, que el hechizo salga activo y que al terminar se
    /// borre todo y se salga del modo espectador. Lo corre HarnessPlaySmoke.
    /// </summary>
    public static class HarnessTrailer
    {
        private const int MaxFrames = 900;

        public static IEnumerator Run(System.Action<bool, string> check)
        {
            var shot = new TrailerShot
            {
                id = "smoke",
                seconds = 1f,
                preroll = 0f,
                anchor = "world",
                offset = new[] { -6f, 0f, -33f },
                camera = new TrailerCameraSpec { mode = "spectator", shot = "Group" },
                actors = new[]
                {
                    new TrailerActorSpec
                    {
                        name = "Smoke",
                        look = new[] { 1, 1, 1, 1, 1, 1 },
                        actions = new[]
                        {
                            new TrailerActionSpec { type = "draw", sigil = "fire", seconds = 0.4f,
                                signs = new[] { new TrailerSignSpec { id = "column", angle = 270f }, new TrailerSignSpec { id = "column", angle = 90f } } },
                            new TrailerActionSpec { type = "cast" },
                        },
                    },
                },
            };
            int before = PlayerRegistry.Count;
            TrailerDirector director = TrailerDirector.Run(shot);
            TrailerActor actor = director.Actors.Count > 0 ? director.Actors[0] : null;
            yield return null;
            bool registered = actor != null && PlayerRegistry.ById(actor.OwnerId) == (IPlayerContext)actor && !actor.IsLocal;
            bool body = actor != null && actor.transform.Find("CuerpoRemoto") != null && actor.transform.Find("CuerpoRemoto").childCount > 0;
            check(registered && body && actor.Canvas != null,
                $"trailer: el actor se registra como jugador no local, con cuerpo y lienzo (registrado {registered}, cuerpo {body}, lienzo {actor != null && actor.Canvas != null})");
            if (actor == null) { director.Stop(); yield break; }

            int frames = 0;
            while (actor.Casts == 0 && frames++ < MaxFrames) yield return null;
            int strokes = actor.Canvas != null ? actor.Canvas.Session.Strokes.Count : 0;
            check(actor.Casts == 1 && actor.LastCastValid == 1 && strokes >= 3,
                $"trailer: el actor dibuja el sello y lanza un hechizo activo ({strokes} trazos, {actor.Casts} lanzamientos, válido {actor.LastCastValid}, {frames} cuadros)");
            check(SpectatorState.Active && SpectatorCamera.Instance != null && !SpectatorCamera.Instance.Overlay,
                "trailer: la toma entra al modo espectador sin el cartel de ayuda");

            director.Stop();
            yield return null;
            yield return null;
            check(PlayerRegistry.Count == before && !SpectatorState.Active && GameObject.Find("Trailer_Smoke") == null,
                $"trailer: al terminar se borran los actores y sale del espectador (jugadores {PlayerRegistry.Count}/{before}, espectador {SpectatorState.Active})");
            if (SpectatorCamera.Instance != null) SpectatorCamera.Instance.Overlay = true;
        }
    }
}
