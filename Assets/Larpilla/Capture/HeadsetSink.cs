#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.IO;
using Unity.Collections;
using UnityEngine;

namespace Larpilla.Capture
{
    /// <summary>The headset's own video chip, through LarpRecorder.java. Films land in Movies/LARPILLA as MP4.</summary>
    public sealed class HeadsetSink : IVideoSink
    {
        readonly AndroidJavaObject java; readonly int rate, channels; long samples; short[] pcm = Array.Empty<short>(); bool closed;
        public bool Packed => true;

        public HeadsetSink(string name, int w, int h, int fps, int rate, int channels)
        {
            this.rate = rate; this.channels = channels; java = new AndroidJavaObject("com.larpilla.vr.LarpRecorder"); using var activity = Gallery.Activity;
            string error = java.Call<string>("start", activity, name + ".mp4", w, h, fps, 9000000, rate, channels); if (!string.IsNullOrEmpty(error)) { java.Dispose(); throw new IOException(error); }
        }

        public void Frame(NativeArray<byte> pixels, double seconds)
        {
            IntPtr raw = AndroidJNI.NewDirectByteBuffer(pixels); if (raw == IntPtr.Zero) return; // Java copies it before this returns
            try { using var buffer = new AndroidJavaObject(raw); java.Call<bool>("frame", buffer, (long)(seconds * 1000000)); } finally { AndroidJNI.DeleteLocalRef(raw); }
        }
        public void Sound(float[] s, int count)
        {
            if (pcm.Length != count) pcm = new short[count]; for (int i = 0; i < count; i++) pcm[i] = (short)(Mathf.Clamp(s[i], -1f, 1f) * 32767f);
            java.Call("sound", pcm, samples * 1000000L / rate); samples += count / channels;
        }
        public string Finish() { string error = java.Call<string>("finish"); Dispose(); if (!string.IsNullOrEmpty(error)) throw new IOException(error); return "MOVIES/" + Gallery.Folder; }
        public void Dispose() { if (closed) return; closed = true; java.Call("close"); java.Dispose(); }
    }
}
#endif
