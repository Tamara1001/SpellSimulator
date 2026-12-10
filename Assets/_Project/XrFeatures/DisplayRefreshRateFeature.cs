using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using SpellSimulator.Rendering;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.XR.OpenXR.Features;
#endif

namespace SpellSimulator.XrFeatures
{
    /// <summary>
    /// rendimiento26 (V4): pide la frecuencia del visor con la extensión de OpenXR XR_FB_display_refresh_rate (Quest 2, 3, Pro).
    /// Hay que prenderla una vez en Project Settings → XR Plug-in Management → OpenXR → Android → «SpellSimulator: frecuencia del visor».
    /// Al crear la sesión busca las funciones de la extensión y se registra en <see cref="VrRefreshRate"/>; si el runtime no tiene la
    /// extensión, no se registra y la fila «Frecuencia» de Ajustes no aparece. Sin código nativo: llama a las funciones de OpenXR por
    /// puntero (xrGetInstanceProcAddr).
    /// </summary>
#if UNITY_EDITOR
    [OpenXRFeature(UiName = "SpellSimulator: frecuencia del visor",
        Desc = "Permite elegir 72/80/90/120 Hz en Ajustes → Rendimiento (XR_FB_display_refresh_rate).",
        Company = "SpellSimulator",
        OpenxrExtensionStrings = ExtensionName,
        Version = "1.0.0",
        BuildTargetGroups = new[] { BuildTargetGroup.Android },
        FeatureId = FeatureId)]
#endif
    public sealed class DisplayRefreshRateFeature : OpenXRFeature, VrRefreshRate.IBackend
    {
        public const string FeatureId = "com.spellsimulator.displayrefreshrate";
        public const string ExtensionName = "XR_FB_display_refresh_rate";

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetInstanceProcAddrFn(ulong instance, [MarshalAs(UnmanagedType.LPStr)] string name, out IntPtr function);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int EnumerateRatesFn(ulong session, uint capacity, out uint count, IntPtr rates);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int RequestRateFn(ulong session, float rate);

        private ulong instance, session;
        private EnumerateRatesFn enumerate;
        private RequestRateFn request;
        private float[] rates = new float[0];

        protected override bool OnInstanceCreate(ulong xrInstance)
        {
            instance = xrInstance;
            enumerate = null;
            request = null;
            if (!OpenXRRuntime.IsExtensionEnabled(ExtensionName)) return true;   // el visor no la tiene: la fila no aparece
            try
            {
                var getProc = Marshal.GetDelegateForFunctionPointer<GetInstanceProcAddrFn>(xrGetInstanceProcAddr);
                if (getProc(instance, "xrEnumerateDisplayRefreshRatesFB", out IntPtr e) == 0 && e != IntPtr.Zero)
                    enumerate = Marshal.GetDelegateForFunctionPointer<EnumerateRatesFn>(e);
                if (getProc(instance, "xrRequestDisplayRefreshRateFB", out IntPtr r) == 0 && r != IntPtr.Zero)
                    request = Marshal.GetDelegateForFunctionPointer<RequestRateFn>(r);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning("[Rendimiento] No se pudo preparar la frecuencia del visor: " + ex.Message);
                enumerate = null;
                request = null;
            }
            return true;
        }

        protected override void OnSessionCreate(ulong xrSession)
        {
            session = xrSession;
            if (enumerate != null && request != null) VrRefreshRate.SetBackend(this);
        }

        protected override void OnSessionDestroy(ulong xrSession)
        {
            if (session != xrSession) return;
            session = 0;
            VrRefreshRate.SetBackend(null);
        }

        protected override void OnInstanceDestroy(ulong xrInstance)
        {
            instance = 0;
            enumerate = null;
            request = null;
        }

        bool VrRefreshRate.IBackend.TryGetSupported(List<float> into)
        {
            if (enumerate == null || session == 0) return false;
            if (enumerate(session, 0, out uint count, IntPtr.Zero) != 0 || count == 0) return false;
            if (rates.Length < count) rates = new float[count];
            GCHandle pin = GCHandle.Alloc(rates, GCHandleType.Pinned);
            try
            {
                if (enumerate(session, count, out count, pin.AddrOfPinnedObject()) != 0) return false;
            }
            finally
            {
                pin.Free();
            }
            for (int i = 0; i < count; i++) into.Add(rates[i]);
            return into.Count > 0;
        }

        bool VrRefreshRate.IBackend.Request(float hz) => request != null && session != 0 && request(session, hz) == 0;
    }
}
