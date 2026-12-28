using System;
using System.Collections.Generic;
using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.Protocol;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arcade
{
    /// <summary>
    /// What every machine does: one player at a time, a score, a prize, and everybody around sees what happens. The game itself is in
    /// the machine's own class. Positions are given as the player sees them: x to the right, y up from the floor, z towards the player.
    /// </summary>
    public abstract class ArcadeMachine : MonoBehaviour
    {
        public static readonly List<ArcadeMachine> All = new List<ArcadeMachine>();
        /// <summary>We finished a game: which machine, and the score.</summary>
        public static event Action<ArcadeMachine, int> Finished;
        [Tooltip("Eight times its kind plus its number, see MachineId.")] public int index;
        public MachineId Kind => Machines.KindOf(index); public Machines.Facts Facts => Machines.Of(Kind);
        /// <summary>We are the one playing.</summary>
        public bool Mine { get; private set; }
        /// <summary>Somebody else is.</summary>
        public PlayerCard Guest { get; private set; } public bool Busy => Mine || Guest != null; public int Shown { get; private set; }
        float heard, began, told; int toldScore = -1; protected float Since => Time.time - began; protected float Far { get; private set; } = 99f; RoomClient room;

        protected struct Paw { public Vector3 At, Way; public bool Near, Grip; public float Trigger; }
        /// <summary>Both hands as the machine sees them, and how fast they move.</summary>
        protected readonly Paw[] paws = new Paw[2]; readonly Vector3[] was = new Vector3[2]; readonly Vector3[,] trail = new Vector3[2, 4]; int step;

        protected Vector3 World(Vector3 local) => transform.TransformPoint(UiKit.At(local));
        protected Vector3 Local(Vector3 world) { var q = transform.InverseTransformPoint(world); return UiKit.At(q); }
        protected Vector3 Turn(Vector3 way) => transform.TransformDirection(UiKit.At(way));

        protected virtual void OnEnable() { All.Add(this); Table.Follow(Join); } protected virtual void OnDisable() { All.Remove(this); Table.Unfollow(Join); Join(null); }
        void Join(RoomClient r) { if (room != null) room.MachineSeen -= Seen; room = r; if (room != null) room.MachineSeen += Seen; Guest = null; if (Mine) Mine = false; Stop(); }
        void Start() { Build(); Stop(); }

        // ---- what the games fill in ----------------------------------------------------------------------------------
        /// <summary>Puts together whatever moves.</summary>
        protected abstract void Build();
        /// <summary>A game begins, ours or somebody else's.</summary>
        protected abstract void Go(int seed, bool mine);
        /// <summary>Every frame while a game runs. Ends it with End.</summary>
        protected abstract void Play(float dt, bool mine);
        /// <summary>Whoever plays sent something for the others to show.</summary>
        protected virtual void Heard(byte[] with) { }
        /// <summary>Nobody plays.</summary>
        protected virtual void Idle(float dt) { }
        /// <summary>Back to how it looks when nobody has touched it.</summary>
        protected virtual void Stop() { }
        /// <summary>The game is over and this was the score.</summary>
        protected virtual void Over(int score, bool mine, RunResult? how) { }

        /// <summary>The space over the controls. A hand in there plays, it does not push its owner away.</summary>
        protected abstract Bounds Reach { get; }

        // ---- playing -------------------------------------------------------------------------------------------------

        /// <summary>Starts a game for us, unless somebody is busy here.</summary>
        public bool Begin(int seed = -1)
        {
            if (Mine) return false; if (Guest != null) { Sfx.Play("beat_miss", transform.position + Vector3.up, 0.6f); return false; } foreach (var m in All) if (m != this && m.Mine) m.End(m.Shown);
            if (seed < 0) seed = UnityEngine.Random.Range(1, 1000000); Mine = true; began = Time.time; Shown = 0; toldScore = -1; Table.Client?.Machine(index, MachineAct.Begin, seed); Go(seed, true); return true;
        }
        protected void Tell(ReadOnlySpan<byte> with) => Table.Client?.Machine(index, MachineAct.Move, with);
        protected void Score(int score) { Shown = score; if (Mine && score != toldScore && Time.time > told + 0.25f) { told = Time.time; toldScore = score; Table.Client?.Machine(index, MachineAct.Score, score); } }
        /// <summary>Our game is over. A game that cannot have been a whole one pays nothing.</summary>
        protected void End(int score)
        {
            if (!Mine) return; Mine = false; Shown = score; Table.Client?.Machine(index, MachineAct.End, score); bool whole = Machines.Believable(Kind, score, Since + 0.05f); var career = Savings.Career; RunResult? how = null;
            if (whole) { var f = Facts; var r = career.Played(Kind.ToString(), f.Name, score, Machines.Pay(Kind, score), Machines.Grade(Kind, score)); how = r; if (r.Bux > 0) career.Cheers.Enqueue(new Cheer { Kind = CheerKind.Money, Text = f.Name + "  " + score.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture), Note = r.Record && !r.First ? "YOUR BEST SO FAR" : Machines.Grade(Kind, score) == 2 ? "A GREAT GAME" : "", Bux = r.Bux, Xp = r.Xp }); }
            Over(score, true, how); Finished?.Invoke(this, score);
        }

        void Seen(PlayerCard who, int which, MachineAct act, byte[] with)
        {
            if (which != index || Table.Client == null) return; bool us = who.Slot == Table.Client.Slot; if (us) return; heard = Time.time;
            switch (act)
            {
                case MachineAct.Busy: if (Mine) { Mine = false; Stop(); } Guest = who; break;
                case MachineAct.Begin: if (Mine) { Mine = false; Stop(); } Guest = who; began = Time.time; Shown = 0; Go(RoomClient.Number(with), false); break;
                case MachineAct.Move: if (Guest == who) Heard(with); break;
                case MachineAct.Score: if (Guest == who) Shown = RoomClient.Number(with); break;
                case MachineAct.End: if (Guest == who) { Guest = null; Shown = RoomClient.Number(with); Over(Shown, false, null); } break;
            }
        }

        void Update()
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null) return; float dt = Mathf.Min(Time.deltaTime, 0.05f); Far = (p.Body.HeadPosition - transform.position).magnitude; if (Guest != null && Time.time > heard + 9f) { Guest = null; Stop(); } if (Mine && Far > 5.5f) End(Shown); if (Far > 22f && !Busy) return;
            step = (step + 1) & 3; for (int h = 0; h < 2; h++)
            {
                var c = h == 0 ? p.Body.Left : p.Body.Right; Vector3 at = Local(c.Target); trail[h, step] = at; ref var w = ref paws[h]; w.Way = (at - was[h]) / Mathf.Max(Time.deltaTime, 0.001f); if (w.Way.sqrMagnitude > 2500f) w.Way = Vector3.zero; was[h] = at; w.At = at; w.Grip = h == 0 ? p.Frame.LeftGrab : p.Frame.RightGrab; w.Trigger = h == 0 ? p.Frame.LeftTrigger : p.Frame.RightTrigger; w.Near = Far < 3.5f;
            }
            if (Far < 2.6f) for (int h = 0; h < 2; h++) if (Reach.Contains(paws[h].At)) p.KeepFree(h == 0); if (Busy) Play(dt, Mine); else Idle(dt);
        }
        /// <summary>How fast a hand has been over its last three frames. One wild frame of tracking counts for little.</summary>
        protected Vector3 Steady(int h) { Vector3 a = trail[h, step], b = trail[h, (step + 1) & 3]; var v = (a - b) / Mathf.Max(3f * Time.deltaTime, 0.003f); return v.sqrMagnitude < paws[h].Way.sqrMagnitude ? v : paws[h].Way; }
        protected static void Buzz(int h, float hard, float time = 0.03f) => LocalPlayer.Instance.Input.Rumble(h == 0, hard, time);
        /// <summary>This hand plays: it goes through things and does not push its ape away. Drawn as a fist that never sinks below a height.</summary>
        protected void Fist(int h, float floor)
        {
            var p = LocalPlayer.Instance; bool left = h == 0; p.KeepFree(left); float up = Mathf.Max(0f, floor - paws[h].At.y); p.Hold(left, left ? p.LeftHandRotation : p.RightHandRotation, Turn(new Vector3(0f, up, 0f)), new FingerPose { Index = 1f, Grip = 1f, Thumb = 1f });
        }

        // ---- things most of them have --------------------------------------------------------------------------------
        protected UiKit.Button Knob(string label, Vector3 at, Quaternion turn, Vector2 size, Color colour, Action pressed) { var b = UiKit.AddButton(transform, label, at, size, colour, pressed, size.y * 0.42f); b.Root.transform.localRotation = turn; return b; }
        protected LarpText Text(string text, Vector3 at, float size, Color colour, Align align = Align.Centre, Face face = Face.Title, float width = 0f, float lean = 0f) { var t = LarpText.Create(transform, text, at, size, colour, align, face, width); if (lean != 0f) t.transform.localRotation = Quaternion.Euler(lean, 0f, 0f); return t; }
        protected static void Set(LarpText t, string s) { if (t != null && t.Text != s) t.Text = s; }
        protected int Best => Savings.Career.ScoreOf(Kind.ToString()).best;
        protected string Playing => Guest != null ? Guest.Name : "";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { All.Clear(); Finished = null; }
    }
}
