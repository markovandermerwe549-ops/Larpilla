using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace Larpilla.Xr
{
    /// <summary>
    /// Asks the headset for a refresh rate through XR_FB_display_refresh_rate, which Unity's OpenXR package does not
    /// expose by itself. On headsets without the extension it does nothing.
    /// </summary>
#if UNITY_EDITOR
    [UnityEditor.XR.OpenXR.Features.OpenXRFeature(UiName = "LARPILLA Refresh Rate", Company = "LARPILLA", Desc = "Lets the graphics page choose 72, 80, 90 or 120 Hz.", OpenxrExtensionStrings = Extension, Version = "1.0.0", FeatureId = "com.larpilla.vr.refreshrate", BuildTargetGroups = new[] { UnityEditor.BuildTargetGroup.Android, UnityEditor.BuildTargetGroup.Standalone })]
#endif
    public sealed class RefreshRateFeature : OpenXRFeature
    {
        const string Extension = "XR_FB_display_refresh_rate";
        [UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet = CharSet.Ansi)] delegate int GetProc(ulong instance, [MarshalAs(UnmanagedType.LPStr)] string name, out IntPtr function);
        [UnmanagedFunctionPointer(CallingConvention.Winapi)] delegate int RequestRate(ulong session, float hz);
        static RequestRate request; static ulong session; static float wanted;

        protected override bool OnInstanceCreate(ulong instance)
        {
            request = null; if (!OpenXRRuntime.IsExtensionEnabled(Extension) || xrGetInstanceProcAddr == IntPtr.Zero) return true;
            var get = Marshal.GetDelegateForFunctionPointer<GetProc>(xrGetInstanceProcAddr);
            if (get(instance, "xrRequestDisplayRefreshRateFB", out IntPtr p) >= 0 && p != IntPtr.Zero) request = Marshal.GetDelegateForFunctionPointer<RequestRate>(p);
            GraphicsQuality.RequestRefreshRate = Request; return true;
        }
        protected override void OnSessionCreate(ulong s) => session = s;
        protected override void OnSessionBegin(ulong s) { session = s; if (wanted > 0f) Request(wanted); }
        protected override void OnSessionDestroy(ulong s) => session = 0;

        static bool Request(float hz) { wanted = hz; if (request == null || session == 0) return false; int result = request(session, hz); if (result < 0) Debug.Log($"The headset does not offer {hz} Hz ({result})."); return result >= 0; }
    }
}
