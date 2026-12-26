using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Larpilla.Capture
{
    /// <summary>Somewhere pictures and sound can go to become a video.</summary>
    public interface IVideoSink : IDisposable
    {
        /// <summary>True for NV12, which video hardware wants. False for plain RGBA, top row last.</summary>
        bool Packed { get; }
        void Frame(NativeArray<byte> pixels, double seconds);
        void Sound(float[] samples, int count);
        /// <summary>Closes the file and says where it is.</summary>
        string Finish();
    }

    /// <summary>Films a texture thirty times a second without making the game wait: the picture is fetched from the graphics chip a moment later, when it is ready.</summary>
    public sealed class Recorder : IDisposable
    {
        public const int Wide = 1280, High = 720; public const float Rate = 30f;
        readonly IVideoSink sink; readonly RenderTexture packed; readonly Material pack; readonly Ear ear; readonly double began; readonly Queue<(AsyncGPUReadbackRequest ask, double at)> coming = new Queue<(AsyncGPUReadbackRequest, double)>(); bool closed;

        public double Seconds => Time.unscaledTimeAsDouble - began;

        public Recorder(string name)
        {
            var listener = UnityEngine.Object.FindAnyObjectByType<AudioListener>(); int rate = AudioSettings.outputSampleRate; AudioSettings.GetDSPBufferSize(out _, out _); int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
#if UNITY_ANDROID && !UNITY_EDITOR
            sink = new HeadsetSink(name, Wide, High, (int)Rate, rate, channels);
#else
            sink = new AviSink(name, Wide, High, (int)Rate, rate, channels);
#endif
            if (sink.Packed) { var s = Resources.Load<Shader>("LarpillaNv12"); if (s == null) throw new InvalidOperationException("the video shader is missing"); pack = new Material(s) { hideFlags = HideFlags.DontSave }; packed = new RenderTexture(Wide, High * 3 / 2, 0, RenderTextureFormat.R8, RenderTextureReadWrite.Linear) { name = "Video Frame", filterMode = FilterMode.Point }; packed.Create(); }
            if (listener != null) { ear = listener.gameObject.AddComponent<Ear>(); ear.Channels = channels; } began = Time.unscaledTimeAsDouble;
        }

        public void Frame(RenderTexture picture)
        {
            if (closed || coming.Count > 4) return; // the chip is behind: skip one rather than queue forever
            if (sink.Packed) { pack.SetVector("_Size", new Vector4(Wide, High)); Graphics.Blit(picture, packed, pack); coming.Enqueue((AsyncGPUReadback.Request(packed, 0, TextureFormat.R8), Seconds)); }
            else coming.Enqueue((AsyncGPUReadback.Request(picture, 0, TextureFormat.RGBA32), Seconds));
        }

        /// <summary>Hands over whatever has arrived. Call every frame.</summary>
        public void Pump()
        {
            while (coming.Count > 0 && coming.Peek().ask.done) { var (ask, at) = coming.Dequeue(); if (!ask.hasError) sink.Frame(ask.GetData<byte>(), at); }
            if (ear != null) while (ear.Take(out float[] block, out int n)) sink.Sound(block, n);
        }

        public string Finish() { while (coming.Count > 0) { coming.Peek().ask.WaitForCompletion(); Pump(); } Pump(); string where = sink.Finish(); Dispose(); return where; }
        public void Dispose() { if (closed) return; closed = true; sink.Dispose(); if (ear != null) UnityEngine.Object.Destroy(ear); if (packed != null) { packed.Release(); UnityEngine.Object.Destroy(packed); } if (pack != null) UnityEngine.Object.Destroy(pack); }
    }
}
