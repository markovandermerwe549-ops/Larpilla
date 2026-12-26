#if !UNITY_ANDROID || UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Larpilla.Capture
{
    /// <summary>Motion JPEG with plain sound in an AVI file. Every PC can play it, and it needs no encoder that might be missing. All the work happens on another thread.</summary>
    public sealed class AviSink : IVideoSink
    {
        readonly int w, h, fps, rate, channels; readonly string path; readonly FileStream file; readonly BinaryWriter o; readonly BlockingCollection<(byte[] data, int count, int frame)> work = new BlockingCollection<(byte[], int, int)>(48); readonly ConcurrentBag<byte[]> spare = new ConcurrentBag<byte[]>(); readonly Thread thread; readonly List<(bool picture, int at, int size)> index = new List<(bool, int, int)>();
        int frames, biggest; long samples, start; bool closed; Exception broken;
        public bool Packed => false;

        public AviSink(string name, int w, int h, int fps, int rate, int channels)
        {
            this.w = w; this.h = h; this.fps = fps; this.rate = rate; this.channels = channels; path = Path.Combine(Gallery.Place(Environment.SpecialFolder.MyVideos), name + ".avi"); file = new FileStream(path, FileMode.Create); o = new BinaryWriter(file); Head(); thread = new Thread(Write) { IsBackground = true, Name = "Film" }; thread.Start();
        }

        public void Frame(NativeArray<byte> pixels, double seconds) { int n = pixels.Length; if (!spare.TryTake(out var b) || b.Length != n) b = new byte[n]; pixels.CopyTo(b); if (!work.TryAdd((b, n, (int)(seconds * fps)))) spare.Add(b); }
        public void Sound(float[] s, int count) { var b = new byte[count * 2]; for (int i = 0; i < count; i++) { short v = (short)(Mathf.Clamp(s[i], -1f, 1f) * 32767f); b[i * 2] = (byte)v; b[i * 2 + 1] = (byte)(v >> 8); } work.TryAdd((b, b.Length, -1)); }

        void Write()
        {
            try
            {
                foreach (var (data, count, frame) in work.GetConsumingEnumerable())
                {
                    if (frame < 0) { Chunk(false, data, count); samples += count / 2 / channels; continue; }
                    if (frame < frames) { spare.Add(data); continue; } while (frames < frame && frames > 0) { Chunk(true, data, 0); frames++; } // an empty picture means: keep showing the last one
                    byte[] jpg = ImageConversion.EncodeArrayToJPG(data, GraphicsFormat.R8G8B8A8_SRGB, (uint)w, (uint)h, 0, 88); spare.Add(data); Chunk(true, jpg, jpg.Length); frames = Math.Max(frames + 1, frame + 1); biggest = Math.Max(biggest, jpg.Length);
                }
            }
            catch (Exception e) { broken = e; }
        }

        void Chunk(bool picture, byte[] data, int size) { index.Add((picture, (int)(file.Position - start), size)); o.Write(Encoding.ASCII.GetBytes(picture ? "00dc" : "01wb")); o.Write(size); o.Write(data, 0, size); if ((size & 1) == 1) o.Write((byte)0); }
        void Tag(string t) => o.Write(Encoding.ASCII.GetBytes(t));
        void Head()
        {   // written twice: once to make room, once more with the real numbers
            file.Position = 0; int film = Math.Max(frames, 1), block = channels * 2; Tag("RIFF"); o.Write((int)Math.Max(0, file.Length - 8)); Tag("AVI "); Tag("LIST"); o.Write(4 + 64 + 124 + 102); Tag("hdrl"); // sizes of the three parts below
            Tag("avih"); o.Write(56); o.Write(1000000 / fps); o.Write(biggest * fps); o.Write(0); o.Write(0x10 | 0x100); o.Write(film); o.Write(0); o.Write(2); o.Write(biggest); o.Write(w); o.Write(h); for (int i = 0; i < 4; i++) o.Write(0);
            Tag("LIST"); o.Write(116); Tag("strl"); Tag("strh"); o.Write(56); Tag("vids"); Tag("MJPG"); o.Write(0); o.Write(0); o.Write(0); o.Write(1); o.Write(fps); o.Write(0); o.Write(film); o.Write(biggest); o.Write(-1); o.Write(0); o.Write((short)0); o.Write((short)0); o.Write((short)w); o.Write((short)h);
            Tag("strf"); o.Write(40); o.Write(40); o.Write(w); o.Write(h); o.Write((short)1); o.Write((short)24); Tag("MJPG"); o.Write(w * h * 3); for (int i = 0; i < 4; i++) o.Write(0);
            Tag("LIST"); o.Write(94); Tag("strl"); Tag("strh"); o.Write(56); Tag("auds"); o.Write(0); o.Write(0); o.Write(0); o.Write(0); o.Write(block); o.Write(rate * block); o.Write(0); o.Write((int)samples); o.Write(rate * block); o.Write(-1); o.Write(block); o.Write(0L);
            Tag("strf"); o.Write(18); o.Write((short)1); o.Write((short)channels); o.Write(rate); o.Write(rate * block); o.Write((short)block); o.Write((short)16); o.Write((short)0);
            Tag("LIST"); long size = file.Position; o.Write((int)Math.Max(4, file.Length > size + 4 ? movi : 4)); start = file.Position; Tag("movi");
        }
        long movi;

        public string Finish()
        {
            work.CompleteAdding(); thread.Join(20000); if (broken != null) throw broken; movi = file.Position - start; Tag("idx1"); o.Write(index.Count * 16); foreach (var (picture, at, size) in index) { Tag(picture ? "00dc" : "01wb"); o.Write(0x10); o.Write(at); o.Write(size); } o.Flush(); Head(); o.Flush(); Dispose(); return path;
        }
        public void Dispose() { if (closed) return; closed = true; if (!work.IsAddingCompleted) work.CompleteAdding(); o.Dispose(); file.Dispose(); }
    }
}
#endif
