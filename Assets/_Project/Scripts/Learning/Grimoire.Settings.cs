using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Glyphs;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;
using SpellSimulator.Rendering;

namespace SpellSimulator.Learning
{
    /// <summary>Grimorio (ver Grimoire.cs): parte «Settings».</summary>
    public partial class Grimoire
    {
        private void ShowOptions()
        {
            // Izquierda: el mundo, el progreso y la mano principal.
            SetTitle(Left, "Opciones");
            float w = ContentWidth * 0.86f;
            Label(Left, 0f, 0.098f, ContentWidth, 0.02f, GrimoireTexts.Heading("Mundo"), SmallSize * 1.1f, TextAlignmentOptions.Center);
            Place(Left, 0f, 0.068f, w, 0.031f, PauseMenuMath.ResetLabel(resetArmed), ButtonSize, PressResetWorld);
            Note(Left, 0.04f, "Todo vuelve a su lugar.");
            Place(Left, 0f, 0.008f, w, 0.031f, "Olvidar lo aprendido", ButtonSize, () =>
            {
                Discovery.Instance?.ResetProgress();
                RefreshGlyphs();
                Go(GrimoireScreen.Menu);
            });
            Note(Left, -0.019f, "El grimorio vuelve al inicio.");
            // Regeneracion (FISICAS_PLAN D4, KI-158): paredes y terreno por bloques vuelven solos a los 2 min.
            Place(Left, 0f, -0.048f, w, 0.031f, World.Regrowth.On ? "Se rehace solo: sí" : "Se rehace solo: no", ButtonSize, () =>
            {
                World.Regrowth.Toggle();
                Refresh();
            });
            Note(Left, -0.075f, "Lo roto vuelve a los 2 minutos.");
            bool rightHand = PlayerSettings.MainHandRight;
            Place(Left, 0f, -0.104f, w, 0.031f, rightHand ? "Mano principal: derecha" : "Mano principal: izquierda", ButtonSize, () =>
            {
                PlayerSettings.MainHandRight = !PlayerSettings.MainHandRight;
                Refresh();
            });
            Note(Left, -0.131f, "La que lleva la pluma y la barra.");

            // Derecha: control y sonido.
            SetTitle(Right, "Ajustes");
            Label(Right, 0f, 0.098f, ContentWidth, 0.02f, GrimoireTexts.Heading("Control"), SmallSize * 1.1f, TextAlignmentOptions.Center);
            Stepper(0.074f, "Sensibilidad", GrimoireOptions.Multiplier(PlayerSettings.LookSensitivity), dir =>
                PlayerSettings.LookSensitivity = GrimoireOptions.StepSensitivity(PlayerSettings.LookSensitivity, dir));
            TurnOrInvertRow();
            RowLabel(0.010f, "Calidad");
            Place(Right, 0.058f, 0.010f, 0.09f, 0.028f, GraphicsQuality.Label(GraphicsQuality.Current), ButtonSize, () =>
            {
                GraphicsQuality.Current = GraphicsQuality.Next(GraphicsQuality.Current);
                Refresh();
            });
            // VR: como se leen los libros de la biblioteca (en la mano como libro 3D, o en el panel); el sonido se aprieta un poco.
            bool vrBooks = PlatformDetector.IsVR;
            if (vrBooks)
            {
                RowLabel(-0.022f, "Libros");
                Place(Right, 0.058f, -0.022f, 0.09f, 0.028f, PlayerSettings.VrBooksInHand ? "En la mano" : "En panel", ButtonSize * 0.9f, () =>
                {
                    PlayerSettings.VrBooksInHand = !PlayerSettings.VrBooksInHand;
                    Refresh();
                });
            }
            float soundY = vrBooks ? -0.050f : -0.026f, soundStep = vrBooks ? 0.025f : 0.032f;
            Label(Right, 0f, soundY, ContentWidth, 0.02f, GrimoireTexts.Heading("Sonido"), SmallSize * 1.1f, TextAlignmentOptions.Center);
            Stepper(soundY - soundStep + 0.001f, "General", GrimoireOptions.Percent(GrimoireOptions.MasterVolume), dir =>
                GrimoireOptions.MasterVolume = GrimoireOptions.StepVolume(GrimoireOptions.MasterVolume, dir));
            Stepper(soundY - 2f * soundStep + 0.001f, "Música", GrimoireOptions.Percent(GrimoireOptions.MusicVolume), dir =>
                GrimoireOptions.MusicVolume = GrimoireOptions.StepVolume(GrimoireOptions.MusicVolume, dir));
            Stepper(soundY - 3f * soundStep + 0.001f, "Efectos", GrimoireOptions.Percent(GrimoireOptions.EffectsVolume), dir =>
                GrimoireOptions.EffectsVolume = GrimoireOptions.StepVolume(GrimoireOptions.EffectsVolume, dir));

            // Abajo a la derecha (la barra de esta pantalla esta libre): volver al menu principal.
            if (MainMenuRequested != null)
                Place(Right, 0.044f, BarY, 0.13f, BarHeight, "Menú principal", ButtonSize * 0.9f, () =>
                {
                    Close();
                    MainMenuRequested?.Invoke();
                });
        }

        /// <summary>Primer clic arma la confirmacion (3 s); el segundo, dentro de ese plazo, reinicia el mundo y cierra el libro.</summary>
        private void PressResetWorld()
        {
            if (PauseMenuMath.IsArmed(resetArmedAt, Time.unscaledTime))
            {
                resetArmed = false;
                resetArmedAt = PauseMenuMath.Disarmed;
                ResetWorldRequested?.Invoke();
                Close();
                return;
            }
            resetArmed = true;
            resetArmedAt = Time.unscaledTime;
            Refresh();
        }

        /// <summary>Salir: al menu principal si hay oyente (MainMenu); si no, cierra la aplicacion (o detiene el Play en el Editor).</summary>
        private void PressExit()
        {
            Close();
            if (MainMenuRequested != null) { MainMenuRequested.Invoke(); return; }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>
        /// Pausa (Esc abre el libro aca): Reanudar, Reiniciar, Controles, Opciones completas y Salir, mas los ajustes
        /// rapidos de control a la derecha. El juego no se congela (Time.timeScale intacto).
        /// </summary>
        private void ShowPause()
        {
            SetTitle(Left, "Pausa");
            float w = ContentWidth * 0.86f;
            Place(Left, 0f, 0.09f, w, 0.031f, "Reanudar", ButtonSize, Close);
            Place(Left, 0f, 0.05f, w, 0.031f, PauseMenuMath.ResetLabel(resetArmed), ButtonSize, PressResetWorld);
            Place(Left, 0f, 0.01f, w, 0.031f, "Controles", ButtonSize, () => Go(GrimoireScreen.Controls));
            Place(Left, 0f, -0.03f, w, 0.031f, "Opciones y sonido", ButtonSize, () => Go(GrimoireScreen.Options));
            Place(Left, 0f, -0.07f, w, 0.031f, MainMenuRequested != null ? "Salir al menú principal" : "Salir del juego", ButtonSize, PressExit);
            Note(Left, -0.108f, "El mundo sigue mientras leés.");

            SetTitle(Right, "Ajustes rápidos");
            Label(Right, 0f, 0.098f, ContentWidth, 0.02f, GrimoireTexts.Heading("Control"), SmallSize * 1.1f, TextAlignmentOptions.Center);
            Stepper(0.074f, "Sensibilidad", GrimoireOptions.Multiplier(PlayerSettings.LookSensitivity), dir =>
                PlayerSettings.LookSensitivity = GrimoireOptions.StepSensitivity(PlayerSettings.LookSensitivity, dir));
            TurnOrInvertRow();
            RowLabel(0.010f, "Calidad");
            Place(Right, 0.058f, 0.010f, 0.09f, 0.028f, GraphicsQuality.Label(GraphicsQuality.Current), ButtonSize, () =>
            {
                GraphicsQuality.Current = GraphicsQuality.Next(GraphicsQuality.Current);
                Refresh();
            });
            RowLabel(-0.022f, "Mano principal");
            Place(Right, 0.058f, -0.022f, 0.09f, 0.028f, PlayerSettings.MainHandRight ? "Derecha" : "Izquierda", ButtonSize * 0.9f, () =>
            {
                PlayerSettings.MainHandRight = !PlayerSettings.MainHandRight;
                Refresh();
            });
            PlaceAvatarEntry();
        }

        /// <summary>PC: invertir eje Y. VR (no aplica): tipo de giro del stick derecho.</summary>
        private void TurnOrInvertRow()
        {
            bool vr = PlatformDetector.IsVR;
            RowLabel(0.042f, vr ? "Giro" : "Invertir eje Y");
            string value = vr ? (PlayerSettings.VrSmoothTurn ? "Suave" : "A saltos") : (PlayerSettings.InvertY ? "Sí" : "No");
            Place(Right, 0.058f, 0.042f, 0.09f, 0.028f, value, ButtonSize * 0.9f, () =>
            {
                if (vr) PlayerSettings.VrSmoothTurn = !PlayerSettings.VrSmoothTurn;
                else PlayerSettings.InvertY = !PlayerSettings.InvertY;
                Refresh();
            });
        }
    }
}
