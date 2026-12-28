using System;
using System.Collections.Generic;

namespace Larpilla.Arcade
{
    /// <summary>A game played on a small screen of coloured lamps. It only knows its lamps and one handle or stick.</summary>
    public interface IScreenGame
    {
        /// <summary>Colours of the lamps, 0 is dark. Row 0 is at the bottom.</summary>
        byte[] Lamps { get; } bool Running { get; } int Score { get; } int Level { get; } int Lives { get; }
        void Start(int seed);
        /// <summary>x is where the handle is, or which way the stick is pushed, -1 to 1. Returns what there is to hear.</summary>
        Beep Step(float dt, float x, float y);
    }
    [Flags] public enum Beep : byte { None, Bounce = 1, Break = 2, Eat = 4, Lost = 8, Level = 16, Over = 32 }
    public static class LampScreen { public const int W = 24, H = 18; }

    /// <summary>The eel grows with every shrimp. The sea ends at the edge.</summary>
    public sealed class EelRules : IScreenGame
    {
        public byte[] Lamps { get; } = new byte[LampScreen.W * LampScreen.H]; public bool Running { get; private set; } public int Score { get; private set; } public int Level => 1 + Score / 5; public int Lives => Running ? 1 : 0;
        readonly LinkedList<int> body = new LinkedList<int>(); Random dice = new Random(); int dx = 1, dy, nx = 1, ny, shrimp; float clock; public int Shrimp => shrimp; public int Head => body.First.Value; public (int x, int y) Way => (dx, dy); public bool On(int cell) => Array.IndexOf(Taken(), cell) >= 0; int[] Taken() { var a = new int[body.Count]; body.CopyTo(a, 0); return a; }
        /// <summary>Seconds for one cell. Faster with every shrimp, but never faster than an arm.</summary>
        public float Pace => Math.Max(0.095f, 0.210f - 0.0042f * Score);

        public void Start(int seed) { dice = new Random(seed); body.Clear(); for (int i = 0; i < 4; i++) body.AddLast(LampScreen.H / 2 * LampScreen.W + 8 - i); dx = nx = 1; dy = ny = 0; Score = 0; clock = 0f; Running = true; Place(); Draw(); }
        void Place() { if (body.Count >= LampScreen.W * LampScreen.H) { Running = false; return; } do shrimp = dice.Next(LampScreen.W * LampScreen.H); while (body.Contains(shrimp)); }
        public Beep Step(float dt, float x, float y)
        {
            if (!Running) return Beep.None; if (Math.Max(Math.Abs(x), Math.Abs(y)) > 0.35f) { int tx = Math.Abs(x) >= Math.Abs(y) ? Math.Sign(x) : 0, ty = tx == 0 ? Math.Sign(y) : 0; if (tx != -dx || ty != -dy) { nx = tx; ny = ty; } }
            var said = Beep.None; clock += Math.Min(dt, 0.1f); while (clock >= Pace && Running) { clock -= Pace; said |= Move(); } if (said != Beep.None || clock < dt) Draw(); return said;
        }
        Beep Move()
        {
            dx = nx; dy = ny; int h = body.First.Value, hx = h % LampScreen.W + dx, hy = h / LampScreen.W + dy, to = hy * LampScreen.W + hx; bool eats = to == shrimp; if (hx < 0 || hy < 0 || hx >= LampScreen.W || hy >= LampScreen.H || body.Contains(to) && !(to == body.Last.Value && !eats)) { Running = false; return Beep.Over; }
            if (!eats) body.RemoveLast(); body.AddFirst(to); if (!eats) return Beep.None; Score++; Place(); return Score % 5 == 0 ? Beep.Eat | Beep.Level : Beep.Eat;
        }
        void Draw() { Array.Clear(Lamps, 0, Lamps.Length); if (shrimp >= 0 && shrimp < Lamps.Length) Lamps[shrimp] = 5; int i = 0; foreach (int c in body) Lamps[c] = (byte)(i++ == 0 ? 3 : i % 2 == 0 ? 2 : 1); if (!Running) foreach (int c in body) Lamps[c] = 4; }
    }

    /// <summary>A wall of bricks, one ball, three lives, and a paddle that is wherever your hand is.</summary>
    public sealed class BricksRules : IScreenGame
    {
        public const int Rows = 6, Cols = 12; const float PaddleY = 1.0f; public byte[] Lamps { get; } = new byte[LampScreen.W * LampScreen.H]; public bool Running { get; private set; } public int Score { get; private set; } public int Level { get; private set; } public int Lives { get; private set; }
        readonly byte[] wall = new byte[Rows * Cols]; float px, bx, by, vx, vy, wait; int combo, left, full; public float Paddle => px; public float BallX => bx; public float BallY => by; public bool Falling => vy < 0f; public int BricksLeft => left; Random dice = new Random();
        public float Half => Level >= 4 ? 1.6f : 2.1f; float Speed => Math.Min(17.5f + 2.0f * (Level - 1) + 0.08f * (full - left), 30f);

        public void Start(int seed) { dice = new Random(seed); Score = 0; Lives = 3; Level = 1; Running = true; px = LampScreen.W * 0.5f; Build(); Serve(); Draw(); }
        void Build() { left = 0; for (int r = 0; r < Rows; r++) for (int c = 0; c < Cols; c++) { bool there = Level == 1 ? r > 1 : Level % 3 == 1 ? r != 2 : Level % 3 == 2 ? (r + c) % 2 == 0 || r > 3 : Math.Abs(c - 5.5f) + r > 3.5f; wall[r * Cols + c] = (byte)(there ? 1 + r : 0); if (there) left++; } full = left; }
        void Serve() { bx = px; by = PaddleY + 1f; float a = (float)(dice.NextDouble() - 0.5) * 0.9f; vx = (float)Math.Sin(a); vy = (float)Math.Cos(a); wait = 0.9f; combo = 0; }

        public Beep Step(float dt, float x, float y)
        {
            if (!Running) return Beep.None; dt = Math.Min(dt, 0.1f); px = Math.Max(Half, Math.Min(LampScreen.W - Half, (x * 0.5f + 0.5f) * LampScreen.W)); var said = Beep.None; if (wait > 0f) { wait -= dt; bx = px; Draw(); return said; }
            float go = Speed * dt; while (go > 0f && Running && wait <= 0f) { float s = Math.Min(go, 0.20f); go -= s; said |= Move(s); } Draw(); return said;
        }
        Beep Move(float s)
        {
            var said = Beep.None; float ox = bx, oy = by; bx += vx * s; by += vy * s; if (bx < 0.5f) { bx = 0.5f; vx = Math.Abs(vx); said |= Beep.Bounce; } if (bx > LampScreen.W - 0.5f) { bx = LampScreen.W - 0.5f; vx = -Math.Abs(vx); said |= Beep.Bounce; } if (by > LampScreen.H - 0.5f) { by = LampScreen.H - 0.5f; vy = -Math.Abs(vy); said |= Beep.Bounce; }
            int c = (int)(bx / 2f), r = (int)by - (LampScreen.H - 2 - Rows); if (r >= 0 && r < Rows && c >= 0 && c < Cols && wall[r * Cols + c] != 0)
            {   // turn round where it came from: from the side or from above or below
                int oc = (int)(ox / 2f), or = (int)oy - (LampScreen.H - 2 - Rows); if (or != r) vy = -vy; else vx = -vx; if (or == r && oc == c) vy = -vy; bx = ox; by = oy; Score += 5 + r * 2 + Math.Min(combo, 10); combo++; wall[r * Cols + c] = 0; left--; said |= Beep.Break; if (left == 0) { Level++; Score += 100; Build(); Serve(); said |= Beep.Level; } return said;
            }
            if (vy < 0f && by <= PaddleY + 0.75f && oy >= PaddleY + 0.35f && Math.Abs(bx - px) <= Half + 0.4f) { float k = Math.Max(-1f, Math.Min(1f, (bx - px) / (Half + 0.4f))), a = k * 1.02f; if (Math.Abs(a) < 0.14f) a = vx < 0f || vx == 0f && dice.Next(2) == 0 ? -0.14f : 0.14f; vx = (float)Math.Sin(a); vy = (float)Math.Cos(a); by = PaddleY + 0.76f; combo = 0; said |= Beep.Bounce; }
            else if (by < -0.5f) { Lives--; said |= Beep.Lost; if (Lives <= 0) { Running = false; said |= Beep.Over; } else Serve(); }
            return said;
        }
        void Draw()
        {
            Array.Clear(Lamps, 0, Lamps.Length); for (int r = 0; r < Rows; r++) for (int c = 0; c < Cols; c++) if (wall[r * Cols + c] != 0) { int y = r + LampScreen.H - 2 - Rows; byte k = (byte)(6 + r); Lamps[y * LampScreen.W + c * 2] = k; Lamps[y * LampScreen.W + c * 2 + 1] = k; }
            for (int x = (int)Math.Round(px - Half); x < (int)Math.Round(px + Half); x++) if (x >= 0 && x < LampScreen.W) Lamps[(int)PaddleY * LampScreen.W + x] = 3; int ix = (int)bx, iy = (int)by; if (ix >= 0 && ix < LampScreen.W && iy >= 0 && iy < LampScreen.H) Lamps[iy * LampScreen.W + ix] = 5;
        }
    }
}
