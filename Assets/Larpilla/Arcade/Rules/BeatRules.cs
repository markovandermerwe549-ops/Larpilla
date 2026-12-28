using System;
using System.Collections.Generic;

namespace Larpilla.Arcade
{
    /// <summary>One song and the notes that fall in it. A note is its time in milliseconds times four, plus which of the four drums it lands on.</summary>
    [Serializable] public sealed class Song { public string id = "", name = "", clip = ""; public float bpm = 120f, length = 60f; public int[] notes = Array.Empty<int>(); public float At(int i) => (notes[i] >> 2) * 0.001f; public int Lane(int i) => notes[i] & 3; }
    [Serializable] public sealed class SongBook { public Song[] songs = Array.Empty<Song>(); }
    public enum Judge : byte { None, Late, Good, Perfect }

    /// <summary>Hit the drum when the note lands on it. The longer the row, the more each note is worth.</summary>
    public sealed class BeatRules
    {
        public const float Perfect = 0.055f, Good = 0.105f, Late = 0.165f; Song song; bool[] done = Array.Empty<bool>(); readonly int[] next = new int[4]; int gone;
        public Song Song => song; public bool Running { get; private set; } public int Score { get; private set; } public int Row { get; private set; } public int BestRow { get; private set; } public int Missed { get; private set; } public int[] Judged { get; } = new int[4]; public int Times => 1 + Math.Min(Row / 10, 3);
        public void Start(Song s) { song = s; done = new bool[s.notes.Length]; gone = Score = Row = BestRow = Missed = 0; Array.Clear(next, 0, 4); Array.Clear(Judged, 0, 4); Running = true; }

        /// <summary>A hand came down on a drum, t seconds into the song.</summary>
        public Judge Strike(int lane, float t, out int note)
        {
            note = -1; if (!Running) return Judge.None; float best = Late; for (int i = gone; i < song.notes.Length; i++) { float d = song.At(i) - t; if (d > Late) break; if (done[i] || song.Lane(i) != lane || Math.Abs(d) > best) continue; best = Math.Abs(d); note = i; }
            if (note < 0) return Judge.None; done[note] = true; var j = best <= Perfect ? Judge.Perfect : best <= Good ? Judge.Good : Judge.Late; Row++; BestRow = Math.Max(BestRow, Row); Judged[(int)j]++; Score += (j == Judge.Perfect ? 100 : j == Judge.Good ? 60 : 25) * Times; return j;
        }
        /// <summary>Lets time pass. Returns how many notes went by unanswered.</summary>
        public int Advance(float t)
        {
            if (!Running) return 0; int lost = 0; while (gone < song.notes.Length && song.At(gone) < t - Late) { if (!done[gone]) { lost++; Missed++; Row = 0; } gone++; } if (t >= song.length) Running = false; return lost;
        }
        public bool Done(int note) => done[note];
        /// <summary>What a machine would get.</summary>
        public static int Most(Song s) { int p = 0; for (int i = 1; i <= s.notes.Length; i++) p += 100 * (1 + Math.Min(i / 10, 3)); return p; }
    }
}
