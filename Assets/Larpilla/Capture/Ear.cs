using System;
using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.Capture
{
    /// <summary>Listens in on everything the game plays. Voices of other players go straight to the headset and are not in here.</summary>
    [AddComponentMenu("")]
    public sealed class Ear : MonoBehaviour
    {
        public int Channels = 2; readonly Queue<(float[] data, int count)> heard = new Queue<(float[], int)>(); readonly Stack<float[]> spare = new Stack<float[]>(); float[] lent;
        void OnAudioFilterRead(float[] data, int channels)
        {   // on the audio thread
            lock (heard)
            {
                if (heard.Count > 64) return; int n = data.Length / channels * Channels; var b = spare.Count > 0 && spare.Peek().Length >= n ? spare.Pop() : new float[n];
                if (channels == Channels) Array.Copy(data, b, n); else for (int i = 0, k = 0; i < data.Length; i += channels) for (int c = 0; c < Channels; c++) b[k++] = data[i + Mathf.Min(c, channels - 1)]; heard.Enqueue((b, n));
            }
        }
        /// <summary>The next block, good until this is called again.</summary>
        public bool Take(out float[] block, out int count) { lock (heard) { if (lent != null) { spare.Push(lent); lent = null; } if (heard.Count == 0) { block = null; count = 0; return false; } (block, count) = heard.Dequeue(); lent = block; return true; } }
    }
}
