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
    /// <summary>Grimorio (ver Grimoire.cs): parte «Object».</summary>
    public partial class Grimoire
    {
        // ---------------------------------------------------------------- abrir / cerrar

        /// <summary>Lo más cerca que se abre el grimorio delante de una pared (más cerca no entra en la vista; paneles24).</summary>
        private const float OpenMinDistance = 0.45f;

        public void Open()
        {
            if (labFixed) return;
            if (viewer == null) viewer = Camera.main;
            if (viewer == null) return;
            Transform cam = viewer.transform;
            root.SetParent(transform, true); // por si se cerro mientras estaba en la mano
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            }
            // En un interior se acerca delante de la pared o se gira al lado libre (paneles24). No se achica: es un objeto del mundo
            // que después se agarra; más cerca solo se ve más grande.
            Player.PanelSpot spot = Player.PanelWallGuard.Place(cam.position, Player.PanelPlacementMath.YawOf(cam.forward), openDistance, OpenMinDistance);
            Vector3 flat = spot.Forward;
            // A la altura de la vista y un poco abajo: la barra de objetos (abajo al centro) no lo tapa.
            root.position = cam.position + flat * spot.Distance + Vector3.down * openDrop;
            // Abierto hacia el jugador, inclinado como sobre un atril.
            root.rotation = Quaternion.LookRotation(flat, Vector3.up) * Quaternion.Euler(openTilt, 0f, 0f);
            root.gameObject.SetActive(true);
            wasUsingTool = input != null && input.IsUsingTool;
            RefreshGlyphs();
            RefreshSpells();
            // Si el glifo abierto ya no esta descubierto (se olvido todo), vuelve al menu.
            GrimoireScreen s = screen;
            string g = glyph;
            if (s == GrimoireScreen.GlyphDetail && !glyphs.Contains(g)) { s = GrimoireScreen.Menu; g = null; }
            if (s == GrimoireScreen.SpellDetail && (spell == null || !spells.Contains(spell))) { s = GrimoireScreen.Spells; g = null; }
            Show(s, g);
            Opened?.Invoke();
        }

        /// <summary>Abre el libro directamente fijo a la camara (pantalla completa). Lo usa "Información" del menu principal.</summary>
        public void OpenFullscreen()
        {
            if (!IsOpen) Open();
            if (IsOpen && !focused) EnterFocus();
        }

        /// <summary>True si el libro está fijo delante de la cámara.</summary>
        public bool IsFocused => focused;

        /// <summary>
        /// Fija el libro delante de la cámara o lo suelta, como la B de PC (lo abre si estaba cerrado). Lo usa «Fijar grimorio» del menú
        /// de la muñeca derecha en VR (VrWristActions, munecas21).
        /// </summary>
        public void ToggleFocus()
        {
            if (!IsOpen) OpenFullscreen();
            else if (!focused) EnterFocus();
            else ExitFocus();
        }

        public void Close()
        {
            if (labFixed) return; // la copia del laboratorio no se cierra
            // El editor de personaje solo se abre desde el espejo (MirrorWardrobe): el libro no vuelve a abrir ahi.
            if (screen == GrimoireScreen.Character) screen = GrimoireScreen.Menu;
            if (renaming) EndRename(false);
            namePickFor = null;
            if (handHeld) ReleaseFromHand(false);
            if (!IsOpen) return;
            if (remoteHeld && mover != null) mover.End(true);
            remoteHeld = false;
            ExitFocus();
            SetHover(null);
            root.gameObject.SetActive(false);
            Closed?.Invoke();
        }

        // ---------------------------------------------------------------- agarre (movedor)

        // Cuerpo dinamico sin gravedad: lo empujan el jugador y los hechizos y se frena solo; el movedor lo sigue por velocidad.
        public bool DriveKinematic => false;

        public void OnRemoteGrab()
        {
            if (focused) ExitFocus();
            remoteHeld = true;
            if (body != null)
            {
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.constraints = RigidbodyConstraints.None;
            }
        }

        /// <summary>Con pin o sin pin queda flotando donde esta: es un libro, no cae.</summary>
        public void OnRemoteRelease(bool pin)
        {
            remoteHeld = false;
            if (body != null)
            {
                body.interpolation = RigidbodyInterpolation.None;
                body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            }
        }

        // ---------------------------------------------------------------- en la mano (VR: libro del cinturon)

        /// <summary>Altura (m) del centro del libro sobre la mano que lo sostiene: la mano queda en el borde de abajo.</summary>
        private const float HandLift = 0.16f;
        private bool handHeld;

        /// <summary>[VR] True mientras se sostiene en la mano tras sacarlo del cinturon (<see cref="Player.VrInventoryBelt"/>).</summary>
        public bool IsInHand => handHeld;

        /// <summary>
        /// [VR] Lo abre (si estaba cerrado) y lo pone en esa mano, de frente a los ojos: desde ahi sigue a la mano. Mientras tanto
        /// es cinematico y no se puede agarrar con el rayo (si no, el movedor lo arrancaria de la mano).
        /// </summary>
        public void HoldInHand(Transform hand)
        {
            if (hand == null) return;
            if (!IsOpen) Open();
            if (!IsOpen) return;
            if (focused) ExitFocus();
            if (remoteHeld && mover != null) mover.End(true);
            remoteHeld = false;
            if (viewer == null) viewer = Camera.main;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            SetGrabbable(false);
            Vector3 position = hand.position + Vector3.up * HandLift;
            Vector3 away = viewer != null ? position - viewer.transform.position : hand.forward;
            if (away.sqrMagnitude < 0.0004f) away = Vector3.forward;
            root.SetParent(hand, true);
            // Cara visible = -Z local: con +Z alejandose de los ojos, el libro queda de frente.
            root.SetPositionAndRotation(position, Quaternion.LookRotation(away, Vector3.up));
            handHeld = true;
        }

        /// <summary>[VR] Suelta el libro de la mano: queda flotando donde esta (como al abrirlo) o, con <paramref name="close"/>, se cierra.</summary>
        public void ReleaseFromHand(bool close)
        {
            if (!handHeld) return;
            handHeld = false;
            root.SetParent(transform, true);
            body.isKinematic = false;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            SetGrabbable(true);
            if (close) Close();
        }

        // ---------------------------------------------------------------- modo fijo (B)

        /// <summary>
        /// Fija el libro delante de la camara, centrado y del tamano que lo deja ocupar ~90% de la pantalla.
        /// Guarda la pose anterior para restaurarla al salir.
        /// </summary>
        private void EnterFocus()
        {
            if (viewer == null) viewer = Camera.main;
            if (viewer == null) return;
            if (remoteHeld && mover != null) mover.End(true);
            // Sostenido en la mano (VR): se suelta antes, asi al salir del modo fijo no queda un cuerpo dinamico colgado de la mano.
            if (handHeld) ReleaseFromHand(false);
            savedParent = root.parent;
            savedPosition = root.position;
            savedRotation = root.rotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true; // fijo a la camara: la fisica no lo toca
            root.SetParent(viewer.transform, false);
            // Con identity el libro queda de cara a la camara (su cara visible es -Z local, igual que los quads).
            root.localPosition = new Vector3(0f, 0f, FocusDistance(viewer));
            root.localRotation = Quaternion.identity;
            // Mientras esta fijo no se puede agarrar (E podria arrancarlo de la camara).
            SetGrabbable(false);
            focused = true;
            FocusMode.Enter();
        }

        private void ExitFocus()
        {
            if (!focused) return;
            focused = false;
            SetGrabbable(true);
            Transform parent = savedParent != null ? savedParent : transform;
            root.SetParent(parent, true);
            root.SetPositionAndRotation(savedPosition, savedRotation);
            body.isKinematic = false;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            FocusMode.Exit();
        }

        private void SetGrabbable(bool on)
        {
            for (int i = 0; i < grabColliders.Count; i++) grabColliders[i].enabled = on;
        }

        /// <summary>Distancia para que el libro (con tapas) ocupe ~90% de la vista, limitada a 0.3..1.2 m.</summary>
        private static float FocusDistance(Camera cam)
        {
            float halfTan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float byHeight = (PageHeight + 2f * CoverMargin + 0.02f) / FocusFill / (2f * halfTan);
            float byWidth = (2f * PageWidth + 2f * CoverMargin + 0.06f) / FocusFill / (2f * halfTan * cam.aspect);
            return Mathf.Clamp(Mathf.Max(byHeight, byWidth), 0.3f, 1.2f);
        }

        /// <summary>Presiona el primer IPressable bajo el puntero de escritorio.</summary>
        private void PressUnderPointer()
        {
            if (viewer == null) return;
            Ray ray = FocusMode.GetRay(viewer);
            if (!Physics.Raycast(ray, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Collide)) return;
            var pressable = hit.collider.GetComponentInParent<IPressable>();
            pressable?.Press();
        }

        /// <summary>Resalta el boton apuntado: el del puntero en modo fijo, o el que mira el interactor.</summary>
        private void UpdateHover()
        {
            GrimoireButton target = null;
            if (focused && !PlatformDetector.IsVR)
            {
                if (viewer != null && Physics.Raycast(FocusMode.GetRay(viewer), out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Collide))
                    hit.collider.TryGetComponent(out target);
            }
            else if (interactor != null)
            {
                GameObject go = interactor.HoveredObject;
                if (go != null) go.TryGetComponent(out target);
            }
            if (target != null && !Owns(target.GetComponent<Collider>())) target = null;
            SetHover(target);
        }

        private void SetHover(GrimoireButton target)
        {
            if (target == hoveredButton) return;
            if (hoveredButton != null) hoveredButton.SetHovered(false);
            hoveredButton = target;
            if (hoveredButton != null) hoveredButton.SetHovered(true);
        }
    }
}
