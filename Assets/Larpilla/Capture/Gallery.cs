using System;
using System.IO;
using UnityEngine;

namespace Larpilla.Capture
{
    /// <summary>Where photos and films end up: the headset's own Pictures and Movies, or the same folders on a PC.</summary>
    public static class Gallery
    {
        public const string Folder = "LARPILLA";
        public static string Name(string kind) => $"larpilla_{kind}_{DateTime.Now:yyyyMMdd_HHmmss}";

#if UNITY_ANDROID && !UNITY_EDITOR
        internal static AndroidJavaObject Activity { get { using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); return player.GetStatic<AndroidJavaObject>("currentActivity"); } }
        public static string SavePhoto(byte[] jpg, string name)
        {
            using var java = new AndroidJavaClass("com.larpilla.vr.LarpRecorder"); using var activity = Activity; bool ok = java.CallStatic<bool>("savePhoto", activity, (sbyte[])(Array)jpg, name + ".jpg"); if (!ok) throw new IOException("the headset refused"); return "PICTURES/" + Folder;
        }
#else
        public static string SavePhoto(byte[] jpg, string name) { string path = Path.Combine(Place(Environment.SpecialFolder.MyPictures), name + ".jpg"); File.WriteAllBytes(path, jpg); return path; }
        internal static string Place(Environment.SpecialFolder kind)
        {
            string root = Environment.GetEnvironmentVariable("LARPILLA_GALLERY"); if (string.IsNullOrEmpty(root)) root = Environment.GetFolderPath(kind); if (string.IsNullOrEmpty(root)) root = Application.persistentDataPath; string at = Path.Combine(root, Folder); Directory.CreateDirectory(at); return at;
        }
#endif
    }
}
