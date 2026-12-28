using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using Larpilla.Arcade;
using Larpilla.Cosmetics;
using Larpilla.Fishing;
using Larpilla.GameModes;
using Larpilla.Moderation;
using Larpilla.Protocol;
using Larpilla.Training;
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
        /// <summary>Public key of the game's owner, and what the owner has decided about people. With a key, everybody has to prove who they are.</summary>
        public byte[] OwnerKey; public DecreeBook Book;
        public Func<long> UnixNow = () => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    /// <summary>
    /// The room's referee. One machine runs it; everyone, including that machine's own player, talks to it through
    /// messages. It decides who gets in, relays movement it believes, runs the Grid, and never takes a client's word
    /// for a hit, an outfit or a privilege.
    /// </summary>
    public sealed class RoomHost
    {
        public const int Seats = 16;
        public const int FirstSpawnedProp = 2048;
        /// <summary>Kind of loose thing that is a fish. A tag saying which one follows it wherever it is announced.</summary>
        public const byte FishKind = 200; const int FishEach = 6; const float LongestCast = 46f;

        public sealed class Seat
        {
            public ulong Client; public PlayerCard Card; public bool HasPose;
            public readonly MovementValidator Check = new MovementValidator();
            internal readonly byte[] raw = new byte[RigSnapshot.Size];
            internal float sentTime = -1f, tokens = 30f, refill, abuse, speech = 30f, spokeAt, wentAt = -9f, rodAt, petAt, strokeAt; internal int fresh, spawned, fish;
            internal readonly int[] shown = new int[Seats]; internal int ordered, told;
            internal Referee Run; internal float awayAt; internal int[] best = Array.Empty<int>();
            internal readonly int[] scores = new int[Machines.Count]; internal float band = 30f, bandAt, play = 30f, playAt;
        }

        sealed class Guest { public ulong Client; public PlayerCard Card; public string Challenge; public float Until; }
        readonly List<Guest> guests = new List<Guest>();
        readonly IRoomLink link; readonly RoomRules rules; readonly WorldFacts world; readonly NameFilter names; readonly System.Random rng;
        readonly Seat[] seats = new Seat[Seats];
        readonly HashSet<string> removed = new HashSet<string>();
        readonly Dictionary<ushort, PropState> props = new Dictionary<ushort, PropState>();
        readonly Dictionary<ushort, (byte kind, string owner)> spawned = new Dictionary<ushort, (byte, string)>();
        readonly Dictionary<ushort, FishTag> fishes = new Dictionary<ushort, FishTag>();
        readonly NetWriter w = new NetWriter(1400);
        int sentVersion = -1, tick, nextProp = FirstSpawnedProp; float now, poseClock, gridClock, syncClock;

        public GridRules Grid { get; } = new GridRules();
        public Angling Angling { get; }
        /// <summary>Seconds since midnight UTC: what the sky over the lake goes by.</summary>
        public Func<float> Clock = () => (float)DateTime.UtcNow.TimeOfDay.TotalSeconds;
        public WaterMap Waters = WaterMap.Shipped;
        /// <summary>The timed runs. The room watches everybody and keeps the time itself; nobody has to be believed.</summary>
        public CourseBook Courses = CourseBook.Shipped;
        public int InPlace(byte place) { int n = 0; foreach (var s in seats) if (s != null && s.Card.Place == place) n++; return n; }
        /// <summary>Whether nothing solid stands between two points of the arena. The host's own machine answers, if it has the arena loaded.</summary>
        public Func<Vector3, Vector3, bool> Clear = (a, b) => true;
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
            this.link = link; this.rules = rules; this.world = world; this.names = names; rng = new System.Random(seed); Angling = new Angling(FishBook.Shipped, rng.Next()) { Clock = () => Clock() };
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
            return new PlayerCard { AccountId = t.AccountId, Name = CleanName(t.Name, t.AccountId), AskedName = t.Name, PublicKey = t.Key, Told = t.Decree, Desktop = t.Desktop, Level = t.Level, Host = isHost, FurR = t.FurR, FurG = t.FurG, FurB = t.FurB, Wanted = t.Outfit, Unlocks = rules.TrustClaims ? t.ClaimedUnlocks & ~(1u << (int)UnlockRule.Staff) : 1u };
        }

        /// <summary>An approved player has connected. If there is a backend to vouch for them, ask for proof first.</summary>
        public void Greet(ulong client, PlayerCard card, float time)
        {
            now = time;
            if (rules.ServerKey.Modulus == null && rules.OwnerKey == null) { Admit(client, card); return; }
            var nonce = new byte[18]; using (var random = RandomNumberGenerator.Create()) random.GetBytes(nonce);
            var g = new Guest { Client = client, Card = card, Challenge = Convert.ToBase64String(nonce), Until = now + 15f }; guests.Add(g); card.Challenge = g.Challenge;
            w.Begin(RoomMessage.Challenge).Text(g.Challenge).Bool(rules.ServerKey.Modulus != null); BytesOut += w.Length; link.Send(client, w.Span, true);
        }

        void TakeAnswer(Guest g, byte[] bytes, byte[] proof, byte[] crown)
        {
            guests.Remove(g); string problem = "SIGN IN TO PLAY ONLINE"; PlayerPass pass = null; long unix = rules.UnixNow(); if (rules.OwnerKey != null && !Recognise(g, proof, crown, unix)) return;
            if (rules.ServerKey.Modulus == null) { Admit(g.Client, g.Card); return; }
            if (bytes.Length > 0 && PlayerPass.TryRead(bytes, rules.ServerKey, g.Challenge, unix, out pass, out problem) && pass.AccountId != g.Card.AccountId) { pass = null; problem = "PASS BELONGS TO SOMEONE ELSE"; }
            if (pass != null && pass.BannedUntil > unix && !g.Card.Host) { Refuse(g, "BANNED FOR " + Span(pass.BannedUntil - unix)); return; }
            // No proof: public rooms say no. Elsewhere you may stay, with no rights and no trophies. Bad proof is never let in.
            if (pass == null && !g.Card.Host && (rules.RequirePass || bytes.Length > 0)) { Refuse(g, problem); return; }
            if (pass != null) { g.Card.Rights |= pass.Rights; g.Card.Unlocks = pass.Unlocks; }
            Admit(g.Client, g.Card);
        }

        /// <summary>Who is this, and what did the owner decide about them? Nobody gets in without a key, or a banned player would simply not mention theirs.</summary>
        bool Recognise(Guest g, byte[] proof, byte[] crown, long unix)
        {
            var card = g.Card; if (card.PublicKey.Length == Ed25519.KeyBytes && Ed25519.Verify(Decree.Claim("PLAYER", g.Challenge), proof, card.PublicKey)) card.Key = Decree.IdOf(card.PublicKey);
            if (card.Key.Length == 0) { if (card.Host) return true; Refuse(g, "COULD NOT CHECK WHO YOU ARE"); return false; }
            if (removed.Contains(card.Key)) { Refuse(g, "YOU WERE REMOVED FROM THIS ROOM"); return false; }
            if (crown.Length > 0 && Ed25519.Verify(Decree.Claim("OWNER", g.Challenge), crown, rules.OwnerKey)) { card.Wear(Rank.Owner); card.Name = CleanName(card.AskedName, card.AccountId, true); return true; }
            if (card.Told.Length > 0 && Decree.TryRead(card.Told, out var told) && told.Subject == card.Key) rules.Book.Take(card.Told, out _);
            var d = rules.Book.Find(card.Key); if (d == null) return true;
            if (d.Banned(unix) && !card.Host) { Refuse(g, Banned(d, unix)); return false; }
            card.Wear(d.Rank, d.Label, d.R, d.G, d.B); return true;
        }
        public static string Banned(Decree d, long unix) => d.BannedUntil == Decree.Forever ? "BANNED FROM LARPILLA" : "BANNED FOR " + Span(d.BannedUntil - unix);
        void Refuse(Guest g, string why) { Note($"{g.Card.Name} was turned away: {why}"); link.Disconnect(g.Client, why); }

        static string Span(long seconds) => seconds > 172800 ? seconds / 86400 + " DAYS" : seconds > 7200 ? seconds / 3600 + " HOURS" : Math.Max(1, seconds / 60) + " MINUTES";
        string CleanName(string raw, string account, bool owner = false) { string n = NameFilter.Clean(raw); if (names.Check(n, owner || rules.OwnerKey == null) == NameProblem.None) return n; int h = 17; foreach (char c in account) h = h * 31 + c; return "APE" + (1000 + (h & 0x7fffffff) % 9000); }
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
            foreach (var s in seats) if (s != null && s.Client != client && card.AccountId.Length > 0 && s.Card.AccountId == card.AccountId && s.Card.Key != card.Key) card.AccountId = "key-" + card.Key; // somebody else's account: they keep their seat
            for (int i = 0; i < Seats; i++) if (seats[i] != null && seats[i].Client != client && card.AccountId.Length > 0 && seats[i].Card.AccountId == card.AccountId) { ulong old = seats[i].Client; Drop(old, "BACK ON ANOTHER CONNECTION"); link.Disconnect(old, "YOU JOINED FROM SOMEWHERE ELSE"); }
            int slot = Array.IndexOf(seats, null); if (slot < 0) { link.Disconnect(client, "ROOM IS FULL"); return null; }
            card.Slot = (byte)slot; var seat = seats[slot] = new Seat { Client = client, Card = card, refill = now };
            foreach (var s in seats) if (s != null) { s.shown[slot] = 0; if (s != seat) { w.Begin(RoomMessage.Joined); card.Write(w); To(s, true); } }
            w.Begin(RoomMessage.Welcome).Byte(slot).Bool(rules.Private).Text(rules.Code).Text(rules.RoomId).Byte(Count);
            foreach (var s in seats) s?.Card.Write(w);
            w.UShort(props.Count); foreach (var p in props) { byte kind = spawned.TryGetValue(p.Key, out var k) ? k.kind : (byte)255; w.Byte(kind); p.Value.Write(w); if (kind == FishKind) fishes[p.Key].Write(w); }
            To(seat, true); Grid.Join(card.Id); SendGrid(seat); Note($"{card.Name} joined{(card.Rank != Rank.None ? " as " + card.Label : card.Rights != 0 ? " as " + card.Rights : "")}");
            foreach (var s in seats) if (s != null) { for (int i = 0; i < s.best.Length; i++) if (s.best[i] > 0) SendRun(s, i, s.best[i], false, seat); for (int i = 0; i < s.scores.Length; i++) if (s.scores[i] > 0) SendScore(s, i, seat); }
            if (rules.Book != null) SendDecrees(seat, rules.Book.ToSpread(rules.UnixNow(), 40));
            return seat;
        }

        /// <summary>Call when a connection ends, whoever ended it.</summary>
        public void Drop(ulong client, string reason = "LEFT")
        {
            guests.RemoveAll(g => g.Client == client); var seat = Find(client); if (seat == null) return;
            int slot = seat.Card.Slot; seats[slot] = null; Grid.Leave(seat.Card.Id); Angling.Leave(seat.Card.Id); ClearFish(seat.Card.AccountId, slot); Note($"{seat.Card.Name} left: {reason}");
            foreach (ushort id in new List<ushort>(props.Keys)) if (props[id].Owner == slot) { var p = props[id]; p.Owner = PropState.Nobody; p.Held = false; props[id] = p; SendOwner(p); }
            w.Begin(RoomMessage.Left).Byte(slot).Text(reason); ToAll(true);
        }

        void Remove(Seat seat, string reason, bool remember)
        {
            if (seat.Card.Host) return;
            if (remember && seat.Card.AccountId.Length > 0) removed.Add(seat.Card.AccountId); if (remember && seat.Card.Key.Length > 0) removed.Add(seat.Card.Key);
            ulong client = seat.Client; Drop(client, reason); link.Disconnect(client, reason);
        }

        public const int MaxSpeech = 380; const float Earshot = 26f;
        /// <summary>Passes speech on to everybody near enough to hear it. Twenty-five packets a second is what talking takes.</summary>
        void TakeVoice(Seat seat, int number, byte[] said)
        {
            if (seat.Card.Silenced) return; seat.speech = Mathf.Min(30f, seat.speech + (now - seat.spokeAt) * 34f); seat.spokeAt = now; if (seat.speech < 1f) { Punish(seat, 0.1f, "talking faster than anyone can"); return; } seat.speech -= 1f;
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
            if (seat == null) { var g = guests.Find(x => x.Client == client); var a = new NetReader(message); if (g != null && a.Byte() == (byte)RoomMessage.Answer) { byte[] pass = a.Blob(PlayerPass.MaxBytes), proof = a.Blob(Ed25519.SignatureBytes), crown = a.Blob(Ed25519.SignatureBytes); TakeAnswer(g, pass, proof, crown); } return; }
            BytesIn += message.Length;
            var r = new NetReader(message); var kind = (RoomMessage)r.Byte();
            if (kind == RoomMessage.Pose) { TakePose(seat, r.Bytes(RigSnapshot.Size)); return; }
            if (kind == RoomMessage.Pet) { var ps = PetState.Read(ref r); if (!r.Failed) TakePet(seat, ps); return; }
            if (kind == RoomMessage.PetStroke) { int whose = r.Byte(); if (!r.Failed) TakeStroke(seat, whose); return; }
            if (kind == RoomMessage.Rod) { var rs = RodState.Read(ref r); if (!r.Failed) TakeRod(seat, rs); return; }
            if (kind == RoomMessage.Note) { var on = (Instrument)r.Byte(); int key = r.Byte(), hard = r.Byte(); if (!r.Failed) TakeNote(seat, on, key, hard); return; }
            if (kind == RoomMessage.Machine) { int index = r.Byte(); var act = (MachineAct)r.Byte(); var with = r.Blob(MostAtMachine); if (r.Failed || !Machines.Exists(index)) Punish(seat, 2f, "malformed Machine"); else TakeMachine(seat, index, act, with); return; }
            if (kind == RoomMessage.Voice) { int no = r.UShort(); var said = r.Blob(MaxSpeech); if (!r.Failed && said.Length > 0) TakeVoice(seat, no, said); return; }
            seat.tokens = Mathf.Min(40f, seat.tokens + (now - seat.refill) * (kind == RoomMessage.PropMove ? 60f : kind == RoomMessage.Shoot ? 25f : 15f)); seat.refill = now;
            if (seat.tokens < 1f) { Punish(seat, 0.5f, "sending too much"); return; }
            seat.tokens -= kind == RoomMessage.PropMove ? 0.5f : 1f;
            switch (kind)
            {
                case RoomMessage.Go: byte place = r.Byte(); bool stay = r.Bool(); if (r.Failed || now - seat.wentAt < 1f && !stay) break; seat.wentAt = now; TakeGo(seat, place, stay); break;
                case RoomMessage.Cast: Vector3 spot = r.Vector(); byte rod = r.Byte(), bait = r.Byte(); if (!r.Failed) TakeCast(seat, spot, rod, bait); break;
                case RoomMessage.Strike: if (Angling.Strike(seat.Card.Id, out var fish, out int grams)) { w.Begin(RoomMessage.Hooked).UShort(fish.id).UInt((uint)grams).UShort(rng.Next(65536)); To(seat, true); } break;
                case RoomMessage.Land: Vector3 tip = r.Vector(); if (!r.Failed) TakeLanding(seat, tip); break;
                case RoomMessage.Unhook: Angling.Reel(seat.Card.Id); break;
                case RoomMessage.FishOut: { var tag = FishTag.Read(ref r); Vector3 where = r.Vector(); if (!r.Failed) TakeFishOut(seat, tag, where); break; }
                case RoomMessage.FishGone: ushort gone = r.UShort(); if (!r.Failed && fishes.ContainsKey(gone) && props.TryGetValue(gone, out var it) && (it.Owner == seat.Card.Slot || spawned[gone].owner == seat.Card.AccountId)) RemoveProps(new List<ushort> { gone }); break;
                case RoomMessage.Hand: bool left = r.Bool(); if (!r.Failed) Grid.UseHand(seat.Card.Id, left); break;
                case RoomMessage.Shoot: Vector3 from = r.Vector(), way = r.Vector(); byte whom = r.Byte(); bool head = r.Bool(); if (!r.Failed) TakeShot(seat, from, way, whom, head); break;
                case RoomMessage.Reload: Grid.Reload(seat.Card.Id); break;
                case RoomMessage.Looks:
                    string name = r.Text(16); byte a = r.Byte(), b = r.Byte(), c = r.Byte(); ushort level = r.UShort(); var outfit = new ushort[Wardrobe.Slots]; for (int i = 0; i < outfit.Length; i++) outfit[i] = r.UShort(); var pet = PetLook.Read(ref r);
                    if (r.Failed) break; if (pet.Name.Length > 0) { pet.Name = NameFilter.Clean(pet.Name); if (pet.Name.Length > PetLook.Longest || names.Check(pet.Name, false) != NameProblem.None) pet.Name = ""; } seat.Card.Pet = pet;
                    seat.Card.Level = level; seat.Card.AskedName = name; seat.Card.Name = CleanName(name, seat.Card.AccountId, seat.Card.Rank == Rank.Owner); seat.Card.FurR = a; seat.Card.FurG = b; seat.Card.FurB = c; if (Dress(seat.Card, outfit) > 0) seat.abuse += 0.5f;
                    w.Begin(RoomMessage.LooksChanged); seat.Card.Write(w); ToAll(true); break;
                case RoomMessage.PropClaim: TakeClaim(seat, r.UShort(), r.Bool()); break;
                case RoomMessage.PropMove: var state = PropState.Read(ref r); if (!r.Failed) TakeMove(seat, state); break;
                case RoomMessage.PropSpawn: byte what = r.Byte(); Vector3 at = r.Vector(); if (!r.Failed) TakeSpawn(seat, what, at); break;
                case RoomMessage.PropClear: ClearSpawned(seat.Card.Host || (seat.Card.Rights & PlayerRights.Staff) != 0 ? null : seat.Card.AccountId, seat.Card.Slot); break;
                case RoomMessage.Moderate: { var act = (ModerateAction)r.Byte(); byte who = r.Byte(); Vector3 to = r.Vector(); int number = r.UShort(); var seal = r.Blob(Ed25519.SignatureBytes); if (!r.Failed) TakeModeration(seat, act, who, to, number, seal); break; }
                case RoomMessage.Decrees: int many = r.Byte(); for (int i = 0; i < many && !r.Failed; i++) { var raw = r.Blob(Decree.MaxBytes); if (!r.Failed) TakeDecree(seat, raw); } break;
                case RoomMessage.Answer: r.Blob(PlayerPass.MaxBytes); r.Blob(Ed25519.SignatureBytes); var crown = r.Blob(Ed25519.SignatureBytes); // late: only of use to an owner who typed the code after coming in
                    if (!r.Failed && rules.OwnerKey != null && crown.Length > 0 && seat.Card.Rank != Rank.Owner && Ed25519.Verify(Decree.Claim("OWNER", seat.Card.Challenge), crown, rules.OwnerKey)) { seat.Card.Wear(Rank.Owner); seat.Card.Name = CleanName(seat.Card.AskedName, seat.Card.AccountId, true); Note(seat.Card.Name + " is the owner"); Show(seat); } break;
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
            seat.sentTime = s.Time; bytes.CopyTo(seat.raw); seat.HasPose = true; seat.fresh++; if (seat.Card.Place == Places.Plaza && Courses.All.Length > 0) Stopwatch(seat, s);
        }

        void Stopwatch(Seat seat, in RigSnapshot s)
        {
            seat.Run ??= new Referee(Courses); var news = seat.Run.Watch(s.Head, s.Time); if (news == RunNews.Away) seat.awayAt = now; if (news != RunNews.Finish) return;
            var c = seat.Run.Done; int ms = seat.Run.Millis, ours = Mathf.RoundToInt((now - seat.awayAt) * 1000f); if (ours - ms > 900) ms = ours; // their clock runs slow, ours does not
            if (ms < c.Impossible) { Note($"{seat.Card.Name}: {c.name} in {CourseBook.Clock(ms)} is not possible"); return; } if (seat.best.Length != Courses.All.Length) seat.best = new int[Courses.All.Length]; if (seat.best[c.Index] == 0 || ms < seat.best[c.Index]) seat.best[c.Index] = ms;
            SendRun(seat, c.Index, ms, true, null); Note($"{seat.Card.Name} ran {c.name} in {CourseBook.Clock(ms)}");
        }
        void SendRun(Seat who, int course, int millis, bool now, Seat only) { w.Begin(RoomMessage.Ran).Byte(who.Card.Slot).Byte(course).UInt((uint)millis).Bool(now); if (only != null) To(only, true); else ToAll(true); }

        // ---- the arcade and the band ---------------------------------------------------------------------------------

        /// <summary>The most a machine may have to say at once.</summary>
        public const int MostAtMachine = 96; const float Forgotten = 8f, Around70 = 70f;
        sealed class Booth { public int Owner = -1; public float Since, Heard; }
        readonly Dictionary<int, Booth> booths = new Dictionary<int, Booth>();

        void Around(Seat seat, bool reliable, float far) { foreach (var s in seats) if (s != null && s != seat && s.HasPose && s.Card.Place == seat.Card.Place && (s.Check.Trusted.Head - seat.Check.Trusted.Head).sqrMagnitude < far * far) To(s, reliable); }
        /// <summary>A key was struck. More than two hands can play is dropped without a word.</summary>
        void TakeNote(Seat seat, Instrument on, int key, int hard)
        {
            seat.band = Mathf.Min(30f, seat.band + (now - seat.bandAt) * 20f); seat.bandAt = now; if (seat.band < 1f || seat.Card.Place != Places.Plaza || seat.Card.Silenced || key >= Machines.Keys(on)) return; seat.band -= 1f; w.Begin(RoomMessage.Noted).Byte(seat.Card.Slot).Byte((byte)on).Byte(key).Byte(hard); Around(seat, true, Around70);
        }
        /// <summary>One machine, one player. Whoever plays tells the others what to show. The room only believes a score that can be true.</summary>
        void TakeMachine(Seat seat, int index, MachineAct act, byte[] with)
        {
            seat.play = Mathf.Min(40f, seat.play + (now - seat.playAt) * 24f); seat.playAt = now; if (seat.play < 1f || seat.Card.Place != Places.Plaza) return; seat.play -= 1f; if (!booths.TryGetValue(index, out var b)) booths[index] = b = new Booth(); int me = seat.Card.Slot;
            if (act == MachineAct.Begin)
            {
                if (b.Owner >= 0 && b.Owner != me && seats[b.Owner] != null && seats[b.Owner].Card.Place == Places.Plaza && now - b.Heard < Forgotten) { SendMachine(b.Owner, index, MachineAct.Busy, Array.Empty<byte>()); To(seat, true); return; } b.Owner = me; b.Since = b.Heard = now;
            }
            else if (b.Owner != me || act == MachineAct.Busy) return; b.Heard = now;
            if (act == MachineAct.End)
            {
                int score = RoomClient.Number(with); var kind = Machines.KindOf(index); b.Owner = -1; if (!Machines.Believable(kind, score, now - b.Since)) { Note($"{seat.Card.Name}: {score} at {Machines.Of(kind).Name} after {now - b.Since:0} s is hard to believe"); with = new byte[4]; }
                else if (score > seat.scores[(int)kind]) { seat.scores[(int)kind] = score; Note($"{seat.Card.Name} made {score} at {Machines.Of(kind).Name}"); }
            }
            SendMachine(me, index, act, with); if (act == MachineAct.End) ToAll(true); else Around(seat, act != MachineAct.Move, Around70);
        }
        void SendMachine(int slot, int index, MachineAct act, byte[] with) => w.Begin(RoomMessage.MachineSeen).Byte(slot).Byte(index).Byte((byte)act).Blob(with);
        /// <summary>For somebody who has just come in: what others have managed so far.</summary>
        void SendScore(Seat who, int kind, Seat only) { var b = new byte[4]; System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(b, who.scores[kind]); SendMachine(who.Card.Slot, Machines.Index((MachineId)kind, Machines.Each - 1), MachineAct.End, b); To(only, true); }

        // ---- places and fishing ------------------------------------------------------------------------------------

        void TakeGo(Seat seat, byte place, bool stay)
        {
            if (place >= Places.Maps.Length || world.Find(Places.Maps[place]) == null) return; ulong id = seat.Card.Id; bool inGrid = Grid.TryGet(id, out var e) && e.InGrid; bool changed = seat.Card.Place != place; seat.Card.Place = place; if (place != Places.Lake) Angling.Reel(id);
            if (place == Places.Grid) { if (!stay) Grid.Go(id, true); } else { if (inGrid) Grid.Go(id, false); else if (!stay) Grid.Moves.Enqueue(id); }
            if (changed) { w.Begin(RoomMessage.Moved).Byte(seat.Card.Slot).Byte(place); ToAll(true); }
        }

        void TakeCast(Seat seat, Vector3 at, byte rod, byte bait)
        {
            if (!seat.HasPose || (at - seat.Check.Trusted.Head).magnitude > LongestCast) { Punish(seat, 0.5f, "a cast from somewhere else"); return; }
            var water = Waters.At(at); if (!water.Wet || Mathf.Abs(at.y - water.Level) > 1f) return; var g = Gear.Find(rod); Angling.Cast(seat.Card.Id, at, water.Kind, new Lure { Bait = (Bait)Mathf.Min(bait, 5), Luck = g != null && g.Kind == GearKind.Rod ? g.Luck : 0f });
        }

        /// <summary>A fish is out of the water. It becomes a thing in the world that anybody can see and carry.</summary>
        void TakeLanding(Seat seat, Vector3 tip)
        {
            if (!seat.HasPose || (tip - seat.Check.Trusted.Head).magnitude > 6f || !Angling.Land(seat.Card.Id, out var fish, out int grams)) return;
            var tag = new FishTag { Species = (ushort)fish.id, Grams = grams, Key = Guid.NewGuid().ToString("N").Substring(0, 16) }; ushort id = AddFish(seat, tag, tip); w.Begin(RoomMessage.Caught).Byte(seat.Card.Slot).UShort(id); tag.Write(w); ToAll(true); Note($"{seat.Card.Name} caught {fish.name}, {FishBook.Weight(grams)}");
        }
        void TakeFishOut(Seat seat, FishTag tag, Vector3 at)
        {
            var s = FishBook.Shipped.Find(tag.Species); if (s == null || tag.Grams < s.LeastGrams || tag.Grams > s.MostGrams || !seat.HasPose || (at - seat.Check.Trusted.Head).magnitude > 6f) { Punish(seat, 1f, "a fish that cannot be"); return; }
            foreach (var f in fishes.Values) if (f.Key == tag.Key) return; AddFish(seat, tag, at);
        }
        ushort AddFish(Seat seat, FishTag tag, Vector3 at)
        {
            if (seat.fish >= FishEach) foreach (var old in spawned) if (old.Value.kind == FishKind && old.Value.owner == seat.Card.AccountId && !props[old.Key].Held) { RemoveProps(new List<ushort> { old.Key }); break; } // the oldest one lying about makes room
            seat.fish++; ushort id = (ushort)nextProp; nextProp = nextProp >= 65000 ? FirstSpawnedProp : nextProp + 1; var p = new PropState { Id = id, Owner = seat.Card.Slot, Position = at, Rotation = Quaternion.identity }; props[id] = p; spawned[id] = (FishKind, seat.Card.AccountId); fishes[id] = tag;
            w.Begin(RoomMessage.PropSpawned).Byte(FishKind); p.Write(w); tag.Write(w); ToAll(true); return id;
        }
        void ClearFish(string account, int slot) { var gone = new List<ushort>(); foreach (var s in spawned) if (s.Value.kind == FishKind && s.Value.owner == account) gone.Add(s.Key); if (gone.Count > 0) RemoveProps(gone); }
        void RemoveProps(List<ushort> gone)
        {
            foreach (ushort id in gone) { if (spawned.TryGetValue(id, out var k)) foreach (var s in seats) if (s != null && s.Card.AccountId == k.owner) { if (k.kind == FishKind) s.fish = Mathf.Max(0, s.fish - 1); else s.spawned = Mathf.Max(0, s.spawned - 1); } props.Remove(id); spawned.Remove(id); fishes.Remove(id); }
            w.Begin(RoomMessage.PropsCleared).UShort(gone.Count); foreach (ushort id in gone) w.UShort(id); ToAll(true);
        }
        /// <summary>A pet is wherever its owner says, as long as that is near them. It cannot do anything to anybody.</summary>
        void TakePet(Seat seat, PetState pet)
        {
            bool gone = pet.Mood == PetState.Gone; if (!seat.HasPose || !gone && (now - seat.petAt < 0.07f || seat.Card.Pet.Kind == 0 || (pet.At - seat.Check.Trusted.Head).sqrMagnitude > 14f * 14f)) return; seat.petAt = now; w.Begin(RoomMessage.PetSeen).Byte(seat.Card.Slot); pet.Write(w);
            foreach (var s in seats) if (s != null && s != seat && s.HasPose && s.Card.Place == seat.Card.Place && (s.Check.Trusted.Head - seat.Check.Trusted.Head).sqrMagnitude < 45f * 45f) To(s, gone);
        }
        void TakeStroke(Seat seat, int whose)
        {
            var s = whose < seats.Length ? seats[whose] : null; if (s == null || s == seat || !seat.HasPose || !s.HasPose || now - seat.strokeAt < 0.5f || s.Card.Place != seat.Card.Place || (s.Check.Trusted.Head - seat.Check.Trusted.Head).sqrMagnitude > 14f * 14f) return; seat.strokeAt = now; w.Begin(RoomMessage.PetStroked).Byte(seat.Card.Slot); To(s, true);
        }
        void TakeRod(Seat seat, RodState rod)
        {
            if (!seat.HasPose || now - seat.rodAt < 0.05f && rod.Out) return; seat.rodAt = now; if (rod.LineOut && (rod.Float - seat.Check.Trusted.Head).magnitude > LongestCast + 8f) return;
            w.Begin(RoomMessage.RodSeen).Byte(seat.Card.Slot); rod.Write(w); foreach (var s in seats) if (s != null && s != seat && s.HasPose && s.Card.Place == seat.Card.Place && (s.Check.Trusted.Head - seat.Check.Trusted.Head).sqrMagnitude < 80f * 80f) To(s, !rod.Out);
        }

        // ---- the Grid ----------------------------------------------------------------------------------------------

        public const string Home = "Den", Arena = "Grid";

        /// <summary>Somebody pulled a trigger. Everybody else sees the bullet; whether it hurt is decided here.</summary>
        void TakeShot(Seat seat, Vector3 from, Vector3 way, byte whom, bool head)
        {
            if (!seat.HasPose || !(way.sqrMagnitude > 0.8f && way.sqrMagnitude < 1.2f) || !(from.sqrMagnitude < 480f * 480f)) { Punish(seat, 1f, "a shot from nowhere"); return; }
            way = way.normalized; float late = link.RoundTrip(seat.Client) * 0.5f;
            if (!ShotCheck.Held(seat.Check.Trusted, from, late)) { Punish(seat, 0.5f, "shot from somewhere else"); return; }
            if (!Grid.Shoot(seat.Card.Id)) return;
            var target = whom < Seats ? seats[whom] : null; bool hit = target != null && target != seat && target.HasPose;
            if (hit) { var t = target.Check.Trusted; hit = ShotCheck.CouldHit(from, way, t, head, GridRules.Range, late + link.RoundTrip(target.Client) * 0.5f) && (Clear(from, t.Head) || Clear(from, t.Head + Vector3.down * 0.3f)); if (!hit) Note($"{seat.Card.Name}: missed {target.Card.Name} after all"); }
            hit = hit && Grid.Hit(seat.Card.Id, target.Card.Id, head);
            w.Begin(RoomMessage.Shot).Byte(seat.Card.Slot).Vector(from).Vector(way).Byte(hit ? whom : 255).Bool(head);
            foreach (var s in seats) if (s != null && s != seat && Grid.TryGet(s.Card.Id, out var e) && e.InGrid) To(s, false);
        }

        /// <summary>Puts somebody where they belong: far from everybody else in the arena, or back in the room.</summary>
        void Place(ulong id)
        {
            var seat = ById(id); if (seat == null || !Grid.TryGet(id, out var e)) return; var map = world.Find(e.InGrid ? Arena : seat.Card.Place == Places.Grid ? Home : Places.Maps[seat.Card.Place]); if (map == null || map.spawns.Length == 0) return; if (!e.InGrid && seat.Card.Place == Places.Grid) { seat.Card.Place = Places.Home; }
            int best = 0; float far = -1f;
            for (int i = 0; i < map.spawns.Length; i++)
            {
                float near = 30f; foreach (var s in seats) if (s != null && s != seat && s.HasPose) near = Mathf.Min(near, (s.Check.Trusted.Head - map.spawns[i]).magnitude);
                near += (float)rng.NextDouble() * (e.InGrid ? 6f : 30f); if (near > far) { far = near; best = i; }
            }
            Vector3 at = map.spawns[best]; seat.Check.ExpectTeleport(); w.Begin(RoomMessage.Place).Vector(at).Float(e.InGrid ? Facing(at, map.Centre) : map.yaw); To(seat, true);
        }
        /// <summary>Which way to look to see the middle of the map.</summary>
        public static float Facing(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;

        void SendGrid(Seat only = null)
        {
            w.Begin(RoomMessage.Grid).Byte((int)Grid.Winner).Float(Grid.NextGame).Byte(Grid.Count);
            for (int i = 0; i < Grid.Count; i++) { var e = Grid[i]; w.Byte((int)e.Id).Byte((e.InGrid ? 1 : 0) | (e.Down ? 2 : 0) | (e.Safe ? 4 : 0) | (e.OnFire ? 8 : 0) | (e.LeftHanded ? 16 : 0)).Byte(e.Health).Byte(e.Score); }
            if (only != null) To(only, true); else ToAll(true);
        }

        /// <summary>Advances the room. Call every frame.</summary>
        public void Tick(float time, float dt)
        {
            now = time; Grid.Tick(dt); for (int i = guests.Count - 1; i >= 0; i--) if (now > guests[i].Until) TakeAnswer(guests[i], Array.Empty<byte>(), Array.Empty<byte>(), Array.Empty<byte>());
            if (rules.Book != null) Enact();
            while (Grid.Events.Count > 0) { var e = Grid.Events.Dequeue(); w.Begin(RoomMessage.GridEvent).Byte((byte)e.Kind).Byte((int)e.Actor).Byte((int)e.Subject).Byte(e.Value); ToAll(true); if (e.Kind == GridEventKind.Won) Note($"{ById(e.Actor)?.Card.Name} won"); }
            while (Grid.Moves.Count > 0) Place(Grid.Moves.Dequeue());
            Angling.Tick(dt); while (Angling.Bites.Count > 0) { var (id, bite) = Angling.Bites.Dequeue(); var angler = ById(id); if (angler == null) continue; w.Begin(RoomMessage.Bite).Byte((byte)bite); To(angler, true); }
            gridClock += dt; syncClock += dt; if ((Grid.Version != sentVersion && gridClock > 0.08f) || syncClock > 5f) { sentVersion = Grid.Version; gridClock = syncClock = 0f; SendGrid(); }
            foreach (var s in seats) if (s != null) s.abuse = Mathf.Max(0f, s.abuse - dt * 0.05f);
            poseClock += dt; if (poseClock >= 1f / InterestPolicy.FullRate) { poseClock = Mathf.Min(poseClock - 1f / InterestPolicy.FullRate, 0.05f); tick++; SendPoses(); }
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
            if ((seat.Card.Rights & PlayerRights.Staff) == 0) return; // building blocks for testing, nothing players can ask for
            if (!seat.HasPose || (at - seat.Check.Trusted.Head).magnitude > 4f || kind > 15) { Punish(seat, 0.5f, "bad spawn"); return; }
            if (seat.spawned >= 12) return;
            seat.spawned++; ushort id = (ushort)nextProp; nextProp = nextProp >= 65000 ? FirstSpawnedProp : nextProp + 1;
            var p = new PropState { Id = id, Owner = seat.Card.Slot, Position = at, Rotation = Quaternion.identity }; props[id] = p; spawned[id] = (kind, seat.Card.AccountId);
            w.Begin(RoomMessage.PropSpawned).Byte(kind); p.Write(w); ToAll(true);
        }

        /// <summary>Removes toys one player spawned, or everybody's when account is null.</summary>
        void ClearSpawned(string account, int slot)
        {
            var gone = new List<ushort>(); foreach (var s in spawned) if (s.Value.kind != FishKind && (account == null || s.Value.owner == account)) gone.Add(s.Key); if (gone.Count > 0) RemoveProps(gone);
        }

        // ---- moderation --------------------------------------------------------------------------------------------

        /// <summary>Whether somebody has this power at all, and whether it reaches this person. Menus ask too, so they only offer what will work.</summary>
        public static bool May(PlayerCard who, ModerateAction action) => action == ModerateAction.Pull ? (who.Rights & PlayerRights.Staff) != 0 : who.Rights != 0 || who.Host && action == ModerateAction.Remove;
        public static bool May(PlayerCard who, ModerateAction action, PlayerCard whom) => who != whom && May(who, action) && (whom.Rank >= Rank.Moderator ? whom.Rank < who.Rank : whom.Rights == 0 || (who.Rights & PlayerRights.Staff) != 0);
        void TakeModeration(Seat seat, ModerateAction action, byte slot, Vector3 at, int number, byte[] seal)
        {
            var target = slot < Seats ? seats[slot] : null; var rights = seat.Card.Rights; if (!May(seat.Card, action)) { Punish(seat, 3f, "tried to use moderator powers"); return; }
            // An order given because of a role has to be signed by whoever holds it. The host's own say over the room does not.
            if (seat.Card.Rank != Rank.None && !(seat.Card.Host && action == ModerateAction.Remove)) { if (number <= seat.ordered && seat.ordered - number < 30000 || !Ed25519.Verify(Decree.Order(seat.Card.Challenge, action, slot, number), seal, seat.Card.PublicKey)) { Punish(seat, 3f, "sent an order that is not theirs"); return; } seat.ordered = number; }
            if (target == null || target == seat) return; Rank mine = seat.Card.Rank; if (!May(seat.Card, action, target.Card)) { Note($"{seat.Card.Name} cannot do that to {target.Card.Name}"); return; }
            if (action == ModerateAction.Pull) { target.Check.ExpectTeleport(); w.Begin(RoomMessage.Place).Vector(at).Float(0f); To(target, true); Note($"{seat.Card.Name} pulled {target.Card.Name}"); return; }
            if (action == ModerateAction.Silence) { target.Card.Silenced = !target.Card.Silenced; Note($"{seat.Card.Name} {(target.Card.Silenced ? "silenced" : "gave the word back to")} {target.Card.Name}"); Show(target); return; }
            Note($"{seat.Card.Name} removed {target.Card.Name}"); Remove(target, "REMOVED BY " + (mine >= Rank.Moderator ? "THE " + seat.Card.Label : rights != 0 ? "A MODERATOR" : "THE HOST"), true);
        }
        void Show(Seat seat) { w.Begin(RoomMessage.LooksChanged); seat.Card.Write(w); ToAll(true); }

        /// <summary>Anybody may hand on what the owner decided: it is the signature that counts. The owner's own is checked at once, gossip when there is time.</summary>
        void TakeDecree(Seat seat, byte[] raw)
        {
            if (rules.Book == null) return; if (seat.Card.Rank != Rank.Owner) { if (seat.told++ < 80) rules.Book.Offer(raw); return; } // nobody has that much to tell: checking signatures costs time
            if (!rules.Book.Take(raw, out _)) { Punish(seat, 3f, "sent a decree that is not real"); return; } Enact();
        }
        void SendDecrees(Seat to, Decree[] all) { for (int i = 0; i < all.Length; i += RoomClient.DecreesAtOnce) { int n = Mathf.Min(RoomClient.DecreesAtOnce, all.Length - i); w.Begin(RoomMessage.Decreed).Byte(n); for (int k = 0; k < n; k++) w.Blob(all[i + k].Raw); if (to != null) To(to, true); else ToAll(true); } }

        /// <summary>The owner banned the player whose machine this room runs on.</summary>
        public event Action<Decree> HostBanned;
        /// <summary>Carries out everything newly learned, and tells the room.</summary>
        void Enact()
        {
            var news = rules.Book.TakeNews(); if (news.Length == 0) return; long unix = rules.UnixNow(); SendDecrees(null, news);
            foreach (var d in news)
            {
                Seat seat = null; foreach (var s in seats) if (s != null && s.Card.Key == d.Subject) seat = s; if (seat == null || seat.Card.Rank == Rank.Owner) continue;
                if (d.Banned(unix)) { Note($"{seat.Card.Name} is banned"); if (seat.Card.Host) HostBanned?.Invoke(d); else Remove(seat, Banned(d, unix), false); continue; }
                seat.Card.Wear(d.Rank, d.Label, d.R, d.G, d.B); Note($"{seat.Card.Name} is now {(d.Rank == Rank.None ? "without a role" : seat.Card.Label)}"); Show(seat);
            }
        }

        // ---- messages out ------------------------------------------------------------------------------------------

        void To(Seat seat, bool reliable) { BytesOut += w.Length; link.Send(seat.Client, w.Span, reliable); }
        void ToAll(bool reliable) { for (int i = 0; i < Seats; i++) if (seats[i] != null) To(seats[i], reliable); }
    }
}
