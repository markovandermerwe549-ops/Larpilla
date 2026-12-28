using System;
using System.Globalization;
using UnityEngine;

namespace Larpilla.Training
{
    /// <summary>One timed run: the pad it starts from and the rings to go through, in order. Written by the map's own script, see yard.py.</summary>
    [Serializable]
    public sealed class Course
    {
        public string id = "", name = "", level = "", map = ""; public Vector3 start; public Vector3[] rings = Array.Empty<Vector3>();
        /// <summary>Seconds.</summary>
        public float gold, silver, bronze; public int pay;
        [NonSerialized] public int Index;

        /// <summary>3 for gold, 2 for silver, 1 for bronze, 0 for the honour of taking part.</summary>
        public int Medal(int millis) => millis <= 0 ? 0 : millis <= gold * 1000f ? 3 : millis <= silver * 1000f ? 2 : millis <= bronze * 1000f ? 1 : 0;
        public float SecondsFor(int medal) => medal switch { 3 => gold, 2 => silver, 1 => bronze, _ => 0f };
        /// <summary>From the pad through every ring, in a straight line each time.</summary>
        public float Length { get { float l = 0f; Vector3 p = start; foreach (var r in rings) { l += (r - p).magnitude; p = r; } return l; } }
        /// <summary>Milliseconds nobody can beat, whatever they do: rings may be cut at the edge, and arms cannot throw an ape faster than this.</summary>
        public int Impossible => Mathf.RoundToInt(Mathf.Max(0f, Length - 2f * Referee.RingRadius * rings.Length) / 9f * 1000f);
        public static readonly string[] Medals = { "", "BRONZE", "SILVER", "GOLD" };
    }

    public sealed class CourseBook
    {
        [Serializable] sealed class File { public Course[] courses = Array.Empty<Course>(); }
        public readonly Course[] All; public CourseBook(Course[] all) { All = all; for (int i = 0; i < all.Length; i++) all[i].Index = i; }
        public static CourseBook Parse(string json) => new CourseBook(string.IsNullOrEmpty(json) ? Array.Empty<Course>() : JsonUtility.FromJson<File>(json).courses);
        public Course Find(string id) { foreach (var c in All) if (c.id == id) return c; return null; }
        static CourseBook shipped; public static CourseBook Shipped { get { if (shipped == null) { var t = Resources.Load<TextAsset>("Courses"); shipped = Parse(t != null ? t.text : null); } return shipped; } set => shipped = value; }

        /// <summary>28.41 or 1:04.20</summary>
        public static string Clock(int millis) => millis <= 0 ? "--.--" : (millis >= 60000 ? millis / 60000 + ":" : "") + (millis % 60000 / 1000f).ToString(millis >= 60000 ? "00.00" : "0.00", CultureInfo.InvariantCulture);
    }

    public enum RunNews : byte { None, /**<summary>Standing on a pad.</summary>*/ Ready, /**<summary>Off the pad: the clock runs.</summary>*/ Away, /**<summary>Through a ring, more to come.</summary>*/ Ring, Finish, /**<summary>Given up, or somewhere else altogether.</summary>*/ Off }

    /// <summary>
    /// Watches one ape. The clock starts when its head leaves the pad and stops in the last ring, both worked out between two
    /// sightings, so a slow headset is no slower than a fast one. Every player has one, and so does every seat in a room.
    /// </summary>
    public sealed class Referee
    {
        public const float PadRadius = 0.80f, RingRadius = 1.25f, LongestStep = 9f, LongestGap = 60f;
        readonly CourseBook book; Vector3 last; double lastAt, started, passed; bool seen, ready;
        public Referee(CourseBook book) { this.book = book; }

        /// <summary>What we are standing at or running.</summary>
        public Course Course { get; private set; } public bool Running { get; private set; }
        /// <summary>Which ring comes next.</summary>
        public int Next { get; private set; }
        /// <summary>What was finished last, and how long it took.</summary>
        public Course Done { get; private set; } public int Millis { get; private set; }
        public float Elapsed(double now) => Running ? (float)(now - started) : 0f;
        public void Stop() { Running = ready = false; Course = null; Next = 0; }

        Course PadUnder(Vector3 p) { foreach (var c in book.All) { Vector3 d = p - c.start; if (d.x * d.x + d.z * d.z < PadRadius * PadRadius && d.y > -0.3f && d.y < 1.9f) return c; } return null; }

        /// <summary>Tell it where the head is, as often as you know.</summary>
        public RunNews Watch(Vector3 at, double now)
        {
            Vector3 from = last; double then = lastAt; bool jump = seen && (now < then || (at - from).sqrMagnitude > LongestStep * LongestStep); if (seen && now == then) return RunNews.None; bool first = !seen || jump; last = at; lastAt = now; seen = true;
            if (jump && Course != null) { Stop(); return RunNews.Off; } var pad = PadUnder(at);
            if (Running)
            {
                if (pad != null && now - started > 1.2) { Course = pad; Running = false; ready = true; Next = 0; return RunNews.Ready; } if (now - passed > LongestGap) { Stop(); return RunNews.Off; } // they have gone for an ice cream
                var news = RunNews.None; while (Through(from, at, Course.rings[Next], out float t)) { news = RunNews.Ring; passed = now; if (++Next < Course.rings.Length) continue; Millis = Mathf.Max(1, (int)Math.Round((then + (now - then) * t - started) * 1000.0)); Done = Course; Stop(); return RunNews.Finish; } return news;
            }
            if (pad != null) { ready = true; if (pad == Course) return RunNews.None; Course = pad; Next = 0; return pad.rings.Length > 0 ? RunNews.Ready : RunNews.None; }
            if (!ready || first || Course == null) return RunNews.None; ready = false; started = then + (now - then) * Leaving(from, at, Course.start); passed = now; Running = true; Next = 0; return RunNews.Away;
        }

        /// <summary>Did the way from a to b come close enough to the middle of a ring, and at which part of it?</summary>
        static bool Through(Vector3 a, Vector3 b, Vector3 ring, out float t)
        {
            Vector3 d = b - a, m = a - ring; float A = d.sqrMagnitude, B = 2f * Vector3.Dot(m, d), C = m.sqrMagnitude - RingRadius * RingRadius; t = 0f; if (C <= 0f) return true; if (A < 1e-9f) return false; float D = B * B - 4f * A * C; if (D < 0f) return false; t = (-B - Mathf.Sqrt(D)) / (2f * A); return t >= 0f && t <= 1f;
        }
        /// <summary>The part of the step after which the edge of the pad was behind us.</summary>
        static float Leaving(Vector3 a, Vector3 b, Vector3 pad)
        {
            float ax = a.x - pad.x, az = a.z - pad.z, dx = b.x - a.x, dz = b.z - a.z, A = dx * dx + dz * dz, B = 2f * (ax * dx + az * dz), C = ax * ax + az * az - PadRadius * PadRadius, D = B * B - 4f * A * C; return A < 1e-9f || D < 0f ? 0f : Mathf.Clamp01((-B + Mathf.Sqrt(D)) / (2f * A));
        }
    }
}
