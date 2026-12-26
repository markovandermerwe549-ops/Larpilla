using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using Larpilla.Cosmetics;
using Larpilla.GameModes;
using Larpilla.Moderation;
using Larpilla.Protocol;
using UnityEngine;

namespace Larpilla.Room
{
    public sealed class RoomRules
    {
        public int MaxPlayers = 16;
        public string RoomId = "", Code = "";
        public bool Private, AllowDesktop = true;
        /// <summary>A pass from the backend is required to get in. On for public rooms once the backend is set up.</summary>
        public bool RequirePass;
        /// <summary>Local network tests have no backend, so trophies are taken on trust there. Rights never are.</summary>
        public bool TrustClaims;
        /// <summary>Public key of the backend. Without one nobody can prove anything, so nobody has rights or trophies.</summary>
        public RSAParameters ServerKey;
        public Func<long> UnixNow = () => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public GameModeId Mode;
    }

    /// <summary>
    /// The room's referee. One machine runs it; everyone, including that machine's own player, talks to it through
    /// messages. It decides who gets in, relays movement it believes, runs the round, and never takes a client's word
    /// for a tag, an outfit or a privilege.
    /// </summary>
    public sealed class RoomHost
    {
        public const int Seats = 16;
        public const int FirstSpawnedProp = 2048;

        public sealed class Seat
        {
            public ulong Client; public PlayerCard Card; public bool HasPose;
            public readonly MovementValidator Check = new MovementValidator();
            internal readonly byte[] raw = new byte[RigSnapshot.Size];
            internal float sentTime = -1f, tokens = 30f, refill, lava, heldFor, abuse, speech = 30f, spokeAt; internal int fresh, vote = -1, spawned; internal Vector3 heldAt; internal bool held;
            internal readonly int[] shown = new int[Seats];
        }

        sealed class Guest { public ulong Client; public PlayerCard Card; public string Challenge; public float Until; }
        readonly List<Guest> guests = new List<Guest>();
        readonly IRoomLink link; readonly RoomRules rules; readonly WorldFacts world; readonly NameFilter names; readonly System.Random rng;
        readonly Seat[] seats = new Seat[Seats];
        readonly HashSet<string> removed = new HashSet<string>();
        readonly Dictionary<ushort, PropState> props = new Dictionary<ushort, PropState>();
        readonly Dictionary<ushort, (byte kind, string owner)> spawned = new Dictionary<ushort, (byte, string)>();
        readonly NetWriter w = new NetWriter(1400);
        readonly List<(ulong, Vector3, float)> prey = new List<(ulong, Vector3, float)>(Seats);
        readonly byte[] vars = { 2 };
        GameMode mode; CreatureBrain creature; int sentVersion = -1, tick, nextProp = FirstSpawnedProp; float now, poseClock, modeClock, syncClock, creatureClock, lastSwitch = -99f; bool woke;

        public GameMode Mode => mode;
        public CreatureBrain Creature => creature;
        public RoomRules Rules => rules;
        public int Count { get { int n = 0; foreach (var s in seats) if (s != null) n++; return n; } }
        public IReadOnlyList<Seat> Everyone => seats;
        public IReadOnlyDictionary<ushort, PropState> Props => props;
        /// <summary>What the host did and why, newest last. Shown in the developer panel.</summary>
        public readonly Queue<string> Log = new Queue<string>();
        public long BytesOut { get; private set; }
        public long BytesIn { get; private set; }

        public RoomHost(IRoomLink link, RoomRules rules, WorldFacts world, NameFilter names, int seed)
        {
            this.link = link; this.rules = rules; this.world = world; this.names = names; rng = new System.Random(seed);
            SetMode(rules.Mode);
        }

        public void Note(string line) { Log.Enqueue($"{now,7:0.0}  {line}"); while (Log.Count > 200) Log.Dequeue(); }
        public Seat Find(ulong client) { foreach (var s in seats) if (s != null && s.Client == client) return s; return null; }
        Seat ById(ulong id) => id >= 1 && id <= Seats ? seats[id - 1] : null;

        // ---- the door ----------------------------------------------------------------------------------------------

        /// <summary>Reads a join request. Returns a card with no seat yet, or null and the reason shown to the player.</summary>
        public PlayerCard Approve(ReadOnlySpan<byte> payload, bool isHost, out string refusal)
        {
            refusal = "BAD REQUEST";
            if (!JoinTicket.TryRead(payload, out var t)) return null;
            if (t.Version != JoinTicket.ProtocolVersion) { refusal = t.Version < JoinTicket.ProtocolVersion ? "UPDATE YOUR GAME TO JOIN" : "THIS ROOM RUNS AN OLDER VERSION"; return null; }
            if (t.Desktop && !rules.AllowDesktop && !isHost) { refusal = "HEADSETS ONLY IN THIS ROOM"; return null; }
            if (removed.Contains(t.AccountId)) { refusal = "YOU WERE REMOVED FROM THIS ROOM"; return null; }
            bool returning = false; foreach (var s in seats) if (s != null && s.Card.AccountId == t.AccountId && t.AccountId.Length > 0) returning = true;
            if (Count + guests.Count >= Mathf.Min(rules.MaxPlayers, Seats) && !returning) { refusal = "ROOM IS FULL"; return null; }
            refusal = null;
            return new PlayerCard { AccountId = t.AccountId, Name = CleanName(t.Name, t.AccountId), Desktop = t.Desktop, Host = isHost, FurR = t.FurR, FurG = t.FurG, FurB = t.FurB, Wanted = t.Outfit, Unlocks = rules.TrustClaims ? t.ClaimedUnlocks & ~(1u << (int)UnlockRule.Staff) : 1u };
        }

        /// <summary>An approved player has connected. If there is a backend to vouch for them, ask for proof first.</summary>
        public void Greet(ulong client, PlayerCard card, float time)
        {
            now = time;
            if (rules.ServerKey.Modulus == null) { Admit(client, card); return; }
            var nonce = new byte[18]; using (var random = RandomNumberGenerator.Create()) random.GetBytes(nonce);
            var g = new Guest { Client = client, Card = card, Challenge = Convert.ToBase64String(nonce), Until = now + 15f }; guests.Add(g);
            w.Begin(RoomMessage.Challenge).Text(g.Challenge); BytesOut += w.Length; link.Send(client, w.Span, true);
        }

        void TakeAnswer(Guest g, byte[] bytes)
        {
            guests.Remove(g); string problem = "SIGN IN TO PLAY ONLINE"; PlayerPass pass = null; long unix = rules.UnixNow();
            if (bytes.Length > 0 && PlayerPass.TryRead(bytes, rules.ServerKey, g.Challenge, unix, out pass, out problem) && pass.AccountId != g.Card.AccountId) { pass = null; problem = "PASS BELONGS TO SOMEONE ELSE"; }
            if (pass != null && pass.BannedUntil > unix && !g.Card.Host) { Refuse(g, "BANNED FOR " + Span(pass.BannedUntil - unix)); return; }
            // No proof: public rooms say no. Elsewhere you may stay, with no rights and no trophies. Bad proof is never let in.
            if (pass == null && !g.Card.Host && (rules.RequirePass || bytes.Length > 0)) { Refuse(g, problem); return; }
            if (pass != null) { g.Card.Rights = pass.Rights; g.Card.Unlocks = pass.Unlocks; }
            Admit(g.Client, g.Card);
        }
        void Refuse(Guest g, string why) { Note($"{g.Card.Name} was turned away: {why}"); link.Disconnect(g.Client, why); }

        static string Span(long seconds) => seconds > 172800 ? seconds / 86400 + " DAYS" : seconds > 7200 ? seconds / 3600 + " HOURS" : Math.Max(1, seconds / 60) + " MINUTES";
        string CleanName(string raw, string account) { string n = NameFilter.Clean(raw); if (names.Check(n) == NameProblem.None) return n; int h = 17; foreach (char c in account) h = h * 31 + c; return "APE" + (1000 + (h & 0x7fffffff) % 9000); }
        int Dress(PlayerCard card, IReadOnlyList<ushort> outfit)
        {
            var wardrobe = new Wardrobe(); int refused = wardrobe.Import(outfit, new Unlocks(card.Unlocks)); wardrobe.Export().CopyTo(card.Outfit, 0);
            if (refused > 0) Note($"{card.Name}: {refused} unauthorised cosmetic(s) taken off");
            return refused;
        }

        /// <summary>Gives a player a seat and tells everybody.</summary>
        Seat Admit(ulong client, PlayerCard card)
        {
            Dress(card, card.Wanted);
            for (int i = 0; i < Seats; i++) if (seats[i] != null && seats[i].Client != client && card.AccountId.Length > 0 && seats[i].Card.AccountId == card.AccountId) { ulong old = seats[i].Client; Drop(old, "BACK ON ANOTHER CONNECTION"); link.Disconnect(old, "YOU JOINED FROM SOMEWHERE ELSE"); }
            int slot = Array.IndexOf(seats, null); if (slot < 0) { link.Disconnect(client, "ROOM IS FULL"); return null; }
            card.Slot = (byte)slot; var seat = seats[slot] = new Seat { Client = client, Card = card, refill = now };
            foreach (var s in seats) if (s != null) { s.shown[slot] = 0; if (s != seat) { w.Begin(RoomMessage.Joined); card.Write(w); To(s, true); } }
            w.Begin(RoomMessage.Welcome).Byte(slot).Bool(rules.Private).Text(rules.Code).Text(rules.RoomId).Byte(Count);
            foreach (var s in seats) s?.Card.Write(w);
            w.UShort(props.Count); foreach (var p in props) { w.Byte(spawned.TryGetValue(p.Key, out var k) ? k.kind : 255); p.Value.Write(w); }
            To(seat, true); mode.Join(card.Id); SendMode(seat); for (int i = 0; i < vars.Length; i++) { w.Begin(RoomMessage.Var).Byte(i).Byte(vars[i]); To(seat, true); } Note($"{card.Name} joined{(card.Rights != 0 ? " as " + card.Rights : "")}");
            return seat;
        }

        /// <summary>Call when a connection ends, whoever ended it.</summary>
        public void Drop(ulong client, string reason = "LEFT")
        {
            guests.RemoveAll(g => g.Client == client); var seat = Find(client); if (seat == null) return;
            int slot = seat.Card.Slot; seats[slot] = null; mode.Leave(seat.Card.Id); Note($"{seat.Card.Name} left: {reason}");
            foreach (ushort id in new List<ushort>(props.Keys)) if (props[id].Owner == slot) { var p = props[id]; p.Owner = PropState.Nobody; p.Held = false; props[id] = p; SendOwner(p); }
            w.Begin(RoomMessage.Left).Byte(slot).Text(reason); ToAll(true); CountVotes();
        }

        void Remove(Seat seat, string reason, bool remember)
        {
            if (seat.Card.Host) return;
            if (remember && seat.Card.AccountId.Length > 0) removed.Add(seat.Card.AccountId);
            ulong client = seat.Client; Drop(client, reason); link.Disconnect(client, reason);
        }

        public const int MaxSpeech = 380; const float Earshot = 26f;
        /// <summary>Passes speech on to everybody near enough to hear it. Twenty-five packets a second is what talking takes.</summary>
        void TakeVoice(Seat seat, int number, byte[] said)
        {
            seat.speech = Mathf.Min(30f, seat.speech + (now - seat.spokeAt) * 34f); seat.spokeAt = now; if (seat.speech < 1f) { Punish(seat, 0.1f, "talking faster than anyone can"); return; } seat.speech -= 1f;
            w.Begin(RoomMessage.Said).Byte(seat.Card.Slot).UShort(number).Blob(said);
            foreach (var s in seats) if (s != null && s != seat && (!s.HasPose || !seat.HasPose || (s.Check.Trusted.Head - seat.Check.Trusted.Head).sqrMagnitude < Earshot * Earshot)) To(s, false);
        }

        void Punish(Seat seat, float weight, string why)
        {
            seat.abuse += weight; Note($"{seat.Card.Name}: {why}");
            if (seat.abuse >= 10f) Remove(seat, "SENT BAD DATA", true);
        }

        // ---- messages in -------------------------------------------------------------------------------------------

        public void Receive(ulong client, ReadOnlySpan<byte> message, float time)
        {
            now = time; if (message.Length == 0) return; var seat = Find(client);
            if (seat == null) { var g = guests.Find(x => x.Client == client); var a = new NetReader(message); if (g != null && a.Byte() == (byte)RoomMessage.Answer) TakeAnswer(g, a.Blob(PlayerPass.MaxBytes)); return; }
            BytesIn += message.Length;
            var r = new NetReader(message); var kind = (RoomMessage)r.Byte();
            if (kind == RoomMessage.Pose) { TakePose(seat, r.Bytes(RigSnapshot.Size)); return; }
            if (kind == RoomMessage.Voice) { int no = r.UShort(); var said = r.Blob(MaxSpeech); if (!r.Failed && said.Length > 0) TakeVoice(seat, no, said); return; }
            seat.tokens = Mathf.Min(40f, seat.tokens + (now - seat.refill) * (kind == RoomMessage.PropMove ? 60f : 15f)); seat.refill = now;
            if (seat.tokens < 1f) { Punish(seat, 0.5f, "sending too much"); return; }
            seat.tokens -= kind == RoomMessage.PropMove ? 0.5f : 1f;
            switch (kind)
            {
                case RoomMessage.Report: TakeReport(seat, (WorldReport)r.Byte(), r.Byte()); break;
                case RoomMessage.Vote: TakeVote(seat, (GameModeId)r.Byte()); break;
                case RoomMessage.Looks:
                    string name = r.Text(16); byte a = r.Byte(), b = r.Byte(), c = r.Byte(); var outfit = new ushort[Wardrobe.Slots]; for (int i = 0; i < outfit.Length; i++) outfit[i] = r.UShort();
                    if (r.Failed) break;
                    seat.Card.Name = CleanName(name, seat.Card.AccountId); seat.Card.FurR = a; seat.Card.FurG = b; seat.Card.FurB = c; if (Dress(seat.Card, outfit) > 0) seat.abuse += 0.5f;
                    w.Begin(RoomMessage.LooksChanged); seat.Card.Write(w); ToAll(true); break;
                case RoomMessage.PropClaim: TakeClaim(seat, r.UShort(), r.Bool()); break;
                case RoomMessage.PropMove: var state = PropState.Read(ref r); if (!r.Failed) TakeMove(seat, state); break;
                case RoomMessage.PropSpawn: byte what = r.Byte(); Vector3 at = r.Vector(); if (!r.Failed) TakeSpawn(seat, what, at); break;
                case RoomMessage.PropClear: ClearSpawned(seat.Card.Host || (seat.Card.Rights & PlayerRights.Staff) != 0 ? null : seat.Card.AccountId, seat.Card.Slot); break;
                case RoomMessage.Moderate: TakeModeration(seat, (ModerateAction)r.Byte(), r.Byte(), r.Vector()); break;
                case RoomMessage.SetVar: byte which = r.Byte(), value = r.Byte(); if (which < vars.Length && value <= 15 && ((rules.Private && mode is SandboxMode) || (seat.Card.Rights & PlayerRights.Staff) != 0)) { vars[which] = value; w.Begin(RoomMessage.Var).Byte(which).Byte(value); ToAll(true); } break;
                case RoomMessage.Answer: r.Blob(PlayerPass.MaxBytes); break; // late, and no longer needed
                case RoomMessage.Ping: float sent = r.Float(); w.Begin(RoomMessage.Pong).Float(sent); To(seat, false); break;
                default: Punish(seat, 2f, "unknown message " + (byte)kind); return;
            }
            if (r.Failed) Punish(seat, 2f, "malformed " + kind);
        }

        void TakePose(Seat seat, ReadOnlySpan<byte> bytes)
        {
            if (!RigSnapshot.TryRead(bytes, out var s)) { Punish(seat, 2f, "malformed pose"); return; }
            if ((seat.Card.Rights & PlayerRights.Staff) != 0) seat.Check.ExpectTeleport();
            var verdict = seat.Check.Check(s, now);
            if (verdict != Violation.None)
            {
                Note($"{seat.Card.Name}: movement {verdict} ({seat.Check.Strikes:0.0} of {seat.Check.Limit:0})");
                if (seat.Check.ShouldRemove) Remove(seat, "MOVEMENT CHECK FAILED", true);
                return;
            }
            if (s.Time <= seat.sentTime && seat.sentTime - s.Time < 2f) return;
            // Frozen and downed players may fall or be carried by the world, but not run around.
            if (seat.held) { Vector3 d = s.Head - seat.heldAt; d.y = 0f; if (d.magnitude > 2.6f && now - seat.heldFor > 1f) { seat.heldFor = now; Punish(seat, 1.5f, "moving while held"); } }
            seat.sentTime = s.Time; bytes.CopyTo(seat.raw); seat.HasPose = true; seat.fresh++;
        }

        void TakeReport(Seat seat, WorldReport what, byte arg)
        {
            if (!seat.HasPose) return;
            var me = seat.Check.Trusted;
            switch (what)
            {
                case WorldReport.Touched:
                    var other = arg < Seats ? seats[arg] : null;
                    if (other == null || !other.HasPose || other == seat) return;
                    if (MovementValidator.CanTouch(me, other.Check.Trusted, 0.1f + (link.RoundTrip(seat.Client) + link.RoundTrip(other.Client)) * 0.5f)) mode.Touched(seat.Card.Id, other.Card.Id);
                    else if ((me.Head - other.Check.Trusted.Head).magnitude > 6f) Punish(seat, 0.5f, "claimed a touch from across the map");
                    break;
                case WorldReport.Lava: mode.TouchedLava(seat.Card.Id); break;
                case WorldReport.Checkpoint: if (world.NearCheckpoint(arg, me.Head)) mode.ReachedCheckpoint(seat.Card.Id, arg); break;
                case WorldReport.Objective: int i = arg == 255 ? -1 : arg; if (world.NearObjective(i, me.Head)) mode.CompletedObjective(seat.Card.Id, i); break;
                default: Punish(seat, 1f, "unknown report"); break;
            }
        }

        // ---- modes -------------------------------------------------------------------------------------------------

        void TakeVote(Seat seat, GameModeId want)
        {
            if (!world.Holds(want)) { Punish(seat, 1f, "voted for something we cannot play here"); return; }
            if (want == mode.Id) { seat.vote = -1; CountVotes(); return; }
            bool decides = (rules.Private && seat.Card.Host) || (seat.Card.Rights & PlayerRights.Staff) != 0 || Count == 1;
            if (decides) { SetMode(want); return; }
            seat.vote = (int)want; CountVotes();
        }

        void CountVotes()
        {
            if (Count == 0) return;
            int need = Count / 2 + 1, best = -1, most = 0;
            for (int m = 0; m <= (int)GameModeId.FreezeTag; m++) { int n = 0; foreach (var s in seats) if (s != null && s.vote == m) n++; if (n > most) { most = n; best = m; } }
            if (most >= need && now - lastSwitch > 5f) { SetMode((GameModeId)best); return; }
            w.Begin(RoomMessage.Votes).Byte(best < 0 ? 255 : best).Byte(most).Byte(need); ToAll(true);
        }

        public void SetMode(GameModeId id)
        {
            if (mode != null && mode.Id == GameModeId.Sandbox && id != GameModeId.Sandbox) ClearSpawned(null, -1);
            mode = GameMode.Create(id, rng.Next()); sentVersion = -1; lastSwitch = now; creature = null; woke = false;
            foreach (var s in seats) if (s != null) { s.vote = -1; s.held = false; mode.Join(s.Card.Id); }
            if (id == GameModeId.Horror) { var m = world.With(x => x.patrol.Length > 0 && x.nav != null && x.nav.Ready); if (m != null) { creature = new CreatureBrain(m.nav, m.patrol, rng.Next()); creature.Caught += p => mode.CaughtByCreature(p); } }
            if (id == GameModeId.Parkour) { var m = world.With(x => x.checkpoints.Length > 1); if (m != null) ((ParkourMode)mode).SetCourse(m.checkpoints.Length - 1); }
            Note("mode is now " + id);
        }

        void SendMode(Seat only = null)
        {
            var s = mode.State; w.Begin(RoomMessage.Mode).Byte((byte)mode.Id).Byte((byte)s.Phase).Float(s.Remaining).UShort(s.Round).UShort(s.Progress).UShort(s.Goal).UInt(s.Flags).Byte(s.Count);
            foreach (var p in s.Players) w.Byte((int)p.Id).Byte((byte)p.Role).Byte((int)p.Target).UShort(Mathf.Clamp(p.Score, 0, 65535)).Float(p.Clock);
            if (only != null) To(only, true); else ToAll(true);
        }

        /// <summary>Advances the room. Call every frame.</summary>
        public void Tick(float time, float dt)
        {
            now = time; mode.Tick(dt); for (int i = guests.Count - 1; i >= 0; i--) if (now > guests[i].Until) TakeAnswer(guests[i], Array.Empty<byte>());
            while (mode.State.Events.Count > 0) { var e = mode.State.Events.Dequeue(); w.Begin(RoomMessage.ModeEvent).Byte((byte)e.Kind).Byte((int)e.Actor).Byte((int)e.Subject).Float(e.Value); ToAll(true); }
            modeClock += dt; syncClock += dt;
            if ((mode.State.Version != sentVersion && modeClock > 0.1f) || syncClock > 5f) { sentVersion = mode.State.Version; modeClock = syncClock = 0f; SendMode(); }
            foreach (var s in seats)
            {
                if (s == null) continue;
                s.abuse = Mathf.Max(0f, s.abuse - dt * 0.05f);
                bool held = mode.IsHeld(mode.State.RoleOf(s.Card.Id)) && mode.State.Phase == RoundPhase.Playing;
                if (held && !s.held && s.HasPose) { s.heldAt = s.Check.Trusted.Head; s.heldFor = now; }
                s.held = held && s.HasPose;
                if (mode is FloorIsLavaMode lava && lava.Stage == FloorIsLavaMode.Wave.Burning && s.HasPose)
                {   // players report their own burns; this is for those who forget to
                    var p = s.Check.Trusted; s.lava = world.InLava(p.Head, p.Left, p.Right) ? s.lava + dt : 0f; if (s.lava > 0.4f) { s.lava = 0f; mode.TouchedLava(s.Card.Id); }
                }
            }
            TickCreature(dt);
            poseClock += dt; if (poseClock >= 1f / InterestPolicy.FullRate) { poseClock = Mathf.Min(poseClock - 1f / InterestPolicy.FullRate, 0.05f); tick++; SendPoses(); }
        }

        void TickCreature(float dt)
        {
            if (creature == null) return;
            bool playing = mode.State.Phase == RoundPhase.Playing;
            if (playing != woke) { woke = playing; if (playing) creature.Wake(); else creature.Sleep(); }
            prey.Clear(); foreach (var s in seats) if (s != null && s.HasPose && mode.State.RoleOf(s.Card.Id) == PlayerRole.Runner) { var p = s.Check.Trusted; prey.Add((s.Card.Id, p.Head, p.Velocity.magnitude)); }
            creature.Anger = mode.State.Goal > 0 ? mode.State.Progress / (float)mode.State.Goal : 0f; creature.Tick(dt, prey);
            creatureClock += dt; if (creatureClock > 0.1f) { creatureClock = 0f; w.Begin(RoomMessage.Creature).Byte((byte)creature.Mood).Vector(creature.Position).Float(creature.Yaw); ToAll(false); }
        }

        void SendPoses()
        {
            for (int v = 0; v < Seats; v++)
            {
                var viewer = seats[v]; if (viewer == null) continue;
                Vector3 eye = viewer.HasPose ? viewer.Check.Trusted.Head : Vector3.zero; int n = 0; w.Begin(RoomMessage.Poses).Byte(0);
                for (int i = 0; i < Seats; i++)
                {
                    var s = seats[i]; if (s == null || i == v || !s.HasPose || viewer.shown[i] == s.fresh) continue;
                    if (!InterestPolicy.IsDue(tick, i, InterestPolicy.RateFor(eye, s.Check.Trusted.Head))) continue;
                    viewer.shown[i] = s.fresh; w.Byte(i).Bytes(s.raw); n++;
                }
                if (n > 0) { w.Patch(1, (byte)n); To(viewer, false); }
            }
        }

        // ---- loose things ------------------------------------------------------------------------------------------

        void SendOwner(PropState p) { w.Begin(RoomMessage.PropOwner); p.Write(w); ToAll(true); }

        void TakeClaim(Seat seat, ushort id, bool leftHand)
        {
            if (!props.TryGetValue(id, out var p)) { if (!world.TryProp(id, out var spot)) { Punish(seat, 1f, "claimed a prop that does not exist"); return; } p = new PropState { Id = id, Owner = PropState.Nobody, Position = spot.at, Rotation = Quaternion.identity }; }
            bool taken = p.Held && p.Owner != seat.Card.Slot && p.Owner < Seats && seats[p.Owner] != null;
            var me = seat.Check.Trusted; float reach = seat.HasPose ? Mathf.Min((me.Left - p.Position).magnitude, (me.Right - p.Position).magnitude) : 99f;
            if (taken || reach > 3.5f) { w.Begin(RoomMessage.PropOwner); p.Write(w); To(seat, true); return; } // tell them who really has it
            p.Owner = seat.Card.Slot; p.Held = true; p.LeftHand = leftHand; props[id] = p; SendOwner(p);
        }

        void TakeMove(Seat seat, PropState p)
        {
            if (!props.TryGetValue(p.Id, out var old) || old.Owner != seat.Card.Slot) return;
            if (p.Position.magnitude > 480f || p.Velocity.magnitude > 30f || p.Spin.magnitude > 60f || (p.Held && seat.HasPose && (p.Position - seat.Check.Trusted.Head).magnitude > 3f) || (!p.Held && (p.Position - old.Position).magnitude > 12f && !old.Held)) { Punish(seat, 0.5f, "impossible prop movement"); return; }
            p.Owner = seat.Card.Slot; bool changed = p.Held != old.Held; props[p.Id] = p;
            w.Begin(RoomMessage.PropMoved); p.Write(w);
            foreach (var s in seats) if (s != null && s != seat && (changed || !s.HasPose || (s.Check.Trusted.Head - p.Position).magnitude < 60f)) To(s, changed);
        }

        void TakeSpawn(Seat seat, byte kind, Vector3 at)
        {
            bool staff = (seat.Card.Rights & PlayerRights.Staff) != 0;
            if (!(mode is SandboxMode sandbox) && !staff) return;
            if (!seat.HasPose || (at - seat.Check.Trusted.Head).magnitude > 4f || kind > 15) { Punish(seat, 0.5f, "bad spawn"); return; }
            if (mode is SandboxMode sb ? !sb.TrySpawn(seat.Card.Id) : seat.spawned >= 12) return;
            seat.spawned++; ushort id = (ushort)nextProp; nextProp = nextProp >= 65000 ? FirstSpawnedProp : nextProp + 1;
            var p = new PropState { Id = id, Owner = seat.Card.Slot, Position = at, Rotation = Quaternion.identity }; props[id] = p; spawned[id] = (kind, seat.Card.AccountId);
            w.Begin(RoomMessage.PropSpawned).Byte(kind); p.Write(w); ToAll(true);
        }

        /// <summary>Removes toys one player spawned, or everybody's when account is null.</summary>
        void ClearSpawned(string account, int slot)
        {
            var gone = new List<ushort>(); foreach (var s in spawned) if (account == null || s.Value.owner == account) gone.Add(s.Key);
            if (gone.Count == 0) return;
            foreach (ushort id in gone) { if (mode is SandboxMode sb) foreach (var s in seats) if (s != null && s.Card.AccountId == spawned[id].owner) { sb.Despawned(s.Card.Id); break; } props.Remove(id); spawned.Remove(id); }
            foreach (var s in seats) if (s != null && (account == null || s.Card.AccountId == account)) s.spawned = 0;
            w.Begin(RoomMessage.PropsCleared).UShort(gone.Count); foreach (ushort id in gone) w.UShort(id); ToAll(true);
        }

        // ---- moderation --------------------------------------------------------------------------------------------

        void TakeModeration(Seat seat, ModerateAction action, byte slot, Vector3 at)
        {
            var target = slot < Seats ? seats[slot] : null; var rights = seat.Card.Rights;
            bool may = action == ModerateAction.Pull ? (rights & PlayerRights.Staff) != 0 : seat.Card.Host || rights != 0;
            if (!may) { Punish(seat, 3f, "tried to use moderator powers"); return; }
            if (target == null || target == seat) return;
            if (action == ModerateAction.Pull) { target.Check.ExpectTeleport(); w.Begin(RoomMessage.Pull).Vector(at); To(target, true); Note($"{seat.Card.Name} pulled {target.Card.Name}"); return; }
            if (target.Card.Rights != 0 && (rights & PlayerRights.Staff) == 0) return;
            Note($"{seat.Card.Name} removed {target.Card.Name}"); Remove(target, "REMOVED BY " + (rights != 0 ? "A MODERATOR" : "THE HOST"), true);
        }

        // ---- messages out ------------------------------------------------------------------------------------------

        void To(Seat seat, bool reliable) { BytesOut += w.Length; link.Send(seat.Client, w.Span, reliable); }
        void ToAll(bool reliable) { for (int i = 0; i < Seats; i++) if (seats[i] != null) To(seats[i], reliable); }
    }
}
