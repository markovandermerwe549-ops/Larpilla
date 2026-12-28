using System;
using System.Collections.Generic;
using Larpilla.Arcade;
using Larpilla.Cosmetics;
using Larpilla.Fishing;
using Larpilla.GameModes;
using Larpilla.Protocol;
using UnityEngine;

namespace Larpilla.Room
{
    /// <summary>One player's side of the room: who is here, where they are, what happens in the Grid.</summary>
    public sealed class RoomClient
    {
        /// <summary>Hands a finished message to the host. The bytes are only valid during the call.</summary>
        public delegate void Sender(ReadOnlySpan<byte> message, bool reliable);
        readonly Sender send; readonly NetWriter w = new NetWriter(256);
        readonly PlayerCard[] cards = new PlayerCard[RoomHost.Seats];
        readonly SnapshotBuffer[] motion = new SnapshotBuffer[RoomHost.Seats];

        public int Slot { get; private set; } = -1;
        public bool Joined => Slot >= 0;
        public bool Private { get; private set; }
        public string Code { get; private set; } = "";
        public string RoomId { get; private set; } = "";
        public IReadOnlyList<PlayerCard> Cards => cards;
        public PlayerCard Me => Slot >= 0 ? cards[Slot] : null;
        public int Count { get { int n = 0; foreach (var c in cards) if (c != null) n++; return n; } }

        public readonly List<GridEntry> Grid = new List<GridEntry>(16);
        public ulong Winner { get; private set; }
        public float NextGame;
        /// <summary>This player's own line in the Grid.</summary>
        public GridEntry Mine { get { foreach (var e in Grid) if (e.Id == (ulong)(Slot + 1)) return e; return default; } }
        /// <summary>Smoothed round trip in seconds.</summary>
        public float Ping { get; private set; }
        public long BytesIn { get; private set; }
        public long BytesOut { get; private set; }

        public event Action Welcomed, GridChanged;
        public event Action<PlayerCard> PlayerJoined, LooksChanged;
        public event Action<PlayerCard, string> PlayerLeft;
        public event Action<GridEvent> Raised;
        public event Action<ulong, Shot> Fired;                     // who, and the bullet
        public event Action<PropState, bool> PropChanged;           // state, ownership message
        public event Action<PropState, int> PropSpawned;            // state, kind
        public event Action<ushort> PropRemoved;
        /// <summary>The host puts us somewhere, looking that way.</summary>
        public event Action<Vector3, float> Placed;
        /// <summary>The host wants proof of who we are: get this signed and answer.</summary>
        public event Action<string> Challenged;
        /// <summary>The host passes on something the owner decided. Check it before believing it.</summary>
        public event Action<byte[]> Decreed;
        /// <summary>Somebody spoke: who, the packet's number, and the packet.</summary>
        public event Action<int, int, byte[]> Spoke;
        /// <summary>Something is at our hook: a nibble, a bite, or it has lost interest.</summary>
        public event Action<BiteKind> Bitten;
        /// <summary>The hook is set: what it is, how heavy, and a number so the fight can be repeated.</summary>
        public event Action<int, int, int> Hooked;
        /// <summary>Somebody caught something: who, what, and which loose thing it has become.</summary>
        public event Action<PlayerCard, FishTag, ushort> Caught;
        public event Action<PlayerCard, RodState> RodSeen;
        /// <summary>Somebody's pet is here or there. And: somebody stroked ours.</summary>
        public event Action<PlayerCard, PetState> PetSeen; public event Action<PlayerCard> PetStroked;
        public event Action<PropState, FishTag> FishSpawned;
        /// <summary>Somebody went to another map.</summary>
        public event Action<PlayerCard> Moved;
        /// <summary>Somebody finished a timed run just now: who, which one, and milliseconds by the room's own clock.</summary>
        public event Action<PlayerCard, int, int> Ran;
        readonly int[,] best = new int[RoomHost.Seats, 16];
        /// <summary>Somebody's best time on a course since they came into this room. 0 if they have none.</summary>
        public int BestOf(int slot, int course) => slot >= 0 && slot < RoomHost.Seats && course >= 0 && course < 16 ? best[slot, course] : 0;
        void Forget(int slot) { for (int i = 0; i < 16; i++) best[slot, i] = scores[slot, i] = 0; }
        readonly int[,] scores = new int[RoomHost.Seats, 16];
        /// <summary>Somebody's best score on a kind of machine since they came into this room.</summary>
        public int ScoreOf(int slot, MachineId kind) => slot >= 0 && slot < RoomHost.Seats && (int)kind < 16 ? scores[slot, (int)kind] : 0;
        /// <summary>Something happened at a machine: who, which one, what, and what belongs to it.</summary>
        public event Action<PlayerCard, int, MachineAct, byte[]> MachineSeen;
        /// <summary>Somebody else played a note: who, on what, which key, how hard.</summary>
        public event Action<PlayerCard, Instrument, int, float> Noted;
        /// <summary>How many people are in a map right now, us included.</summary>
        public int InPlace(byte place) { int n = 0; foreach (var c in cards) if (c != null && c.Place == place) n++; return n; }

        public RoomClient(Sender send) { this.send = send; for (int i = 0; i < motion.Length; i++) motion[i] = new SnapshotBuffer(); }
        public SnapshotBuffer MotionOf(int slot) => motion[slot];

        // ---- out ---------------------------------------------------------------------------------------------------

        void Out(bool reliable) { BytesOut += w.Length; send(w.Span, reliable); }
        public void SendPose(in RigSnapshot s) { w.Begin(RoomMessage.Pose); s.Write(w.Space(RigSnapshot.Size)); Out(false); }
        public void Go(bool grid) => Go(grid ? Places.Grid : Places.Home);
        /// <summary>To another map. stay: we are there already and only say so, for instance after joining a room.</summary>
        public void Go(byte place, bool stay = false) { w.Begin(RoomMessage.Go).Byte(place).Bool(stay); Out(true); }
        public void Cast(Vector3 at, int rod, Bait bait) { w.Begin(RoomMessage.Cast).Vector(at).Byte(rod).Byte((byte)bait); Out(true); }
        public void Strike() { w.Begin(RoomMessage.Strike); Out(true); }
        public void Land(Vector3 tip) { w.Begin(RoomMessage.Land).Vector(tip); Out(true); }
        public void Unhook() { w.Begin(RoomMessage.Unhook); Out(true); }
        /// <summary>Tells the room what we do at a machine. End carries the score, four bytes.</summary>
        public void Machine(int index, MachineAct act, ReadOnlySpan<byte> with = default) { w.Begin(RoomMessage.Machine).Byte(index).Byte((byte)act).Blob(with.ToArray()); Out(act != MachineAct.Move); }
        public void Machine(int index, MachineAct act, int number) { Span<byte> b = stackalloc byte[4]; System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(b, number); Machine(index, act, b); }
        public static int Number(byte[] with) => with != null && with.Length >= 4 ? System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(with) : 0;
        public void Note(Instrument on, int key, float hard) { w.Begin(RoomMessage.Note).Byte((byte)on).Byte(key).Byte(Mathf.RoundToInt(Mathf.Clamp01(hard) * 255f)); Out(true); }
        /// <summary>Where our pet is. Leaving one at home matters, so that one gets there for sure.</summary>
        public void ShowPet(in PetState s) { w.Begin(RoomMessage.Pet); s.Write(w); Out(s.Mood == PetState.Gone); }
        /// <summary>We stroke somebody else's pet.</summary>
        public void StrokePet(int slot) { w.Begin(RoomMessage.PetStroke).Byte(slot); Out(true); }
        public void ShowRod(in RodState s) { w.Begin(RoomMessage.Rod); s.Write(w); Out(!s.Out); }
        /// <summary>Puts one of our own fish from the cooler into the world, and takes one out of it.</summary>
        public void FishOut(in FishTag tag, Vector3 at) { w.Begin(RoomMessage.FishOut); tag.Write(w); w.Vector(at); Out(true); }
        public void FishGone(ushort id) { w.Begin(RoomMessage.FishGone).UShort(id); Out(true); }
        public void UseHand(bool left) { w.Begin(RoomMessage.Hand).Bool(left); Out(true); }
        public void Shoot(in Shot s) { w.Begin(RoomMessage.Shoot).Vector(s.From).Vector(s.Direction).Byte(s.Victim >= 1 && s.Victim <= RoomHost.Seats ? (int)s.Victim - 1 : 255).Bool(s.Head); Out(true); }
        public void Reload() { w.Begin(RoomMessage.Reload); Out(true); }
        public void SendLooks(string name, int r, int g, int b, IReadOnlyList<ushort> outfit, int level = 1, PetLook pet = default) { w.Begin(RoomMessage.Looks).Text(name).Byte(r).Byte(g).Byte(b).UShort(level); for (int i = 0; i < Wardrobe.Slots; i++) w.UShort(i < outfit.Count ? outfit[i] : 0); pet.Write(w); Out(true); }
        public void ClaimProp(ushort id, bool leftHand) { w.Begin(RoomMessage.PropClaim).UShort(id).Bool(leftHand); Out(true); }
        public void MoveProp(in PropState s, bool reliable) { w.Begin(RoomMessage.PropMove); s.Write(w); Out(reliable); }
        public void SpawnProp(int kind, Vector3 at) { w.Begin(RoomMessage.PropSpawn).Byte(kind).Vector(at); Out(true); }
        public void ClearProps() { w.Begin(RoomMessage.PropClear); Out(true); }
        /// <summary>Signs orders with this player's key. Without one, only hosts and the old kind of staff are obeyed.</summary>
        public Func<byte[], byte[]> Seal = _ => Array.Empty<byte>();
        string challenge = ""; int orders;
        /// <summary>What the host asked us at the door.</summary>
        public string Challenge => challenge;
        /// <summary>The host wants to hear from the backend about us as well.</summary>
        public bool WantsPass { get; private set; }
        void Order(ModerateAction action, int slot, Vector3 at) { int no = ++orders & 0xffff; w.Begin(RoomMessage.Moderate).Byte((byte)action).Byte(slot).Vector(at).UShort(no).Blob(Seal(Decree.Order(challenge, action, slot, no))); Out(true); }
        public void Remove(int slot) => Order(ModerateAction.Remove, slot, Vector3.zero);
        public void Pull(int slot, Vector3 to) => Order(ModerateAction.Pull, slot, to);
        public void Silence(int slot) => Order(ModerateAction.Silence, slot, Vector3.zero);
        public void Answer(byte[] pass) => Answer(pass, Array.Empty<byte>(), Array.Empty<byte>());
        /// <summary>Who we are: the backend's pass if there is one, proof of our own key, and proof of the owner's key for the one who has it.</summary>
        public void Answer(byte[] pass, byte[] proof, byte[] crown) { w.Begin(RoomMessage.Answer).Blob(pass).Blob(proof).Blob(crown); Out(true); }
        public const int DecreesAtOnce = 8;
        /// <summary>Hands on what the owner decided. Rooms check every signature themselves.</summary>
        public void SendDecrees(IReadOnlyList<Decree> all) { for (int i = 0; i < all.Count; i += DecreesAtOnce) { int n = Mathf.Min(DecreesAtOnce, all.Count - i); w.Begin(RoomMessage.Decrees).Byte(n); for (int k = 0; k < n; k++) w.Blob(all[i + k].Raw); Out(true); } }
        public void SendVoice(int number, byte[] packet) { w.Begin(RoomMessage.Voice).UShort(number).Blob(packet); Out(false); }
        public void SendPing(float now) { w.Begin(RoomMessage.Ping).Float(now); Out(false); }

        // ---- in ----------------------------------------------------------------------------------------------------

        public void Receive(ReadOnlySpan<byte> message, float now)
        {
            if (message.Length == 0) return;
            BytesIn += message.Length; var r = new NetReader(message);
            switch ((RoomMessage)r.Byte())
            {
                case RoomMessage.Welcome:
                {
                    Array.Clear(cards, 0, cards.Length); Array.Clear(best, 0, best.Length); Array.Clear(scores, 0, scores.Length); foreach (var m in motion) m.Clear();
                    int slot = r.Byte(); Private = r.Bool(); Code = r.Text(16); RoomId = r.Text(96); int n = r.Byte();
                    for (int i = 0; i < n && !r.Failed; i++) { var c = PlayerCard.Read(ref r); if (c.Slot < cards.Length) cards[c.Slot] = c; }
                    if (r.Failed || slot >= cards.Length || cards[slot] == null) return;
                    Slot = slot; Welcomed?.Invoke();
                    int count = r.UShort(); for (int i = 0; i < count && !r.Failed; i++) { int kind = r.Byte(); var p = PropState.Read(ref r); if (r.Failed) break; if (kind == RoomHost.FishKind) { var tag = FishTag.Read(ref r); if (!r.Failed) FishSpawned?.Invoke(p, tag); } else if (kind != 255) PropSpawned?.Invoke(p, kind); else PropChanged?.Invoke(p, true); }
                    break;
                }
                case RoomMessage.Joined: { var c = PlayerCard.Read(ref r); if (r.Failed || c.Slot >= cards.Length) return; cards[c.Slot] = c; motion[c.Slot].Clear(); Forget(c.Slot); PlayerJoined?.Invoke(c); break; }
                case RoomMessage.LooksChanged: { var c = PlayerCard.Read(ref r); if (r.Failed || c.Slot >= cards.Length || cards[c.Slot] == null) return; cards[c.Slot] = c; LooksChanged?.Invoke(c); break; }
                case RoomMessage.Left: { int s = r.Byte(); string why = r.Text(64); if (s >= cards.Length || cards[s] == null) return; var c = cards[s]; cards[s] = null; motion[s].Clear(); Forget(s); PlayerLeft?.Invoke(c, why); break; }
                case RoomMessage.Poses:
                {
                    int n = r.Byte();
                    for (int i = 0; i < n; i++) { int s = r.Byte(); var b = r.Bytes(RigSnapshot.Size); if (r.Failed || s >= cards.Length) return; if (cards[s] != null && RigSnapshot.TryRead(b, out var pose)) motion[s].Add(pose, now); }
                    break;
                }
                case RoomMessage.Grid:
                {
                    ulong winner = r.Byte(); float next = r.Float(); int n = r.Byte(); if (r.Failed) return; Winner = winner; NextGame = next; Grid.Clear();
                    for (int i = 0; i < n; i++) { var e = new GridEntry { Id = r.Byte() }; int f = r.Byte(); e.InGrid = (f & 1) != 0; e.Down = (f & 2) != 0; e.Safe = (f & 4) != 0; e.OnFire = (f & 8) != 0; e.LeftHanded = (f & 16) != 0; e.Health = r.Byte(); e.Score = r.Byte(); if (r.Failed) break; Grid.Add(e); }
                    GridChanged?.Invoke(); break;
                }
                case RoomMessage.GridEvent: { var e = new GridEvent((GridEventKind)r.Byte(), r.Byte(), r.Byte(), r.Byte()); if (!r.Failed) Raised?.Invoke(e); break; }
                case RoomMessage.Shot: { int s = r.Byte(); var b = new Shot { From = r.Vector(), Direction = r.Vector() }; int v = r.Byte(); b.Victim = v == 255 ? 0ul : (ulong)v + 1; b.Head = r.Bool(); if (!r.Failed && s < cards.Length && cards[s] != null) Fired?.Invoke((ulong)s + 1, b); break; }
                case RoomMessage.PropOwner: { var p = PropState.Read(ref r); if (!r.Failed) PropChanged?.Invoke(p, true); break; }
                case RoomMessage.PropMoved: { var p = PropState.Read(ref r); if (!r.Failed) PropChanged?.Invoke(p, false); break; }
                case RoomMessage.PropSpawned: { int kind = r.Byte(); var p = PropState.Read(ref r); if (kind == RoomHost.FishKind) { var tag = FishTag.Read(ref r); if (!r.Failed) FishSpawned?.Invoke(p, tag); } else if (!r.Failed) PropSpawned?.Invoke(p, kind); break; }
                case RoomMessage.PropsCleared: { int n = r.UShort(); for (int i = 0; i < n; i++) { ushort id = r.UShort(); if (r.Failed) return; PropRemoved?.Invoke(id); } break; }
                case RoomMessage.Pong: { float rtt = now - r.Float(); if (!r.Failed && rtt >= 0f && rtt < 10f) Ping = Ping <= 0f ? rtt : Mathf.Lerp(Ping, rtt, 0.25f); break; }
                case RoomMessage.Said: { int s = r.Byte(), no = r.UShort(); var d = r.Blob(RoomHost.MaxSpeech); if (!r.Failed && s < cards.Length && cards[s] != null && s != Slot) Spoke?.Invoke(s, no, d); break; }
                case RoomMessage.Challenge: { string c = r.Text(96); WantsPass = r.Bool(); if (!r.Failed) { challenge = c; Challenged?.Invoke(c); } break; }
                case RoomMessage.Decreed: { int n = r.Byte(); for (int i = 0; i < n; i++) { var d = r.Blob(Decree.MaxBytes); if (r.Failed) return; Decreed?.Invoke(d); } break; }
                case RoomMessage.Bite: { var b = (BiteKind)r.Byte(); if (!r.Failed) Bitten?.Invoke(b); break; }
                case RoomMessage.Hooked: { int fish = r.UShort(), grams = (int)Math.Min(r.UInt(), 100000000u), seed = r.UShort(); if (!r.Failed) Hooked?.Invoke(fish, grams, seed); break; }
                case RoomMessage.Caught: { int s = r.Byte(); ushort id = r.UShort(); var tag = FishTag.Read(ref r); if (!r.Failed && s < cards.Length && cards[s] != null) Caught?.Invoke(cards[s], tag, id); break; }
                case RoomMessage.PetSeen: { int s = r.Byte(); var pet = PetState.Read(ref r); if (!r.Failed && s < cards.Length && cards[s] != null && s != Slot) PetSeen?.Invoke(cards[s], pet); break; }
                case RoomMessage.PetStroked: { int s = r.Byte(); if (!r.Failed && s < cards.Length && cards[s] != null) PetStroked?.Invoke(cards[s]); break; }
                case RoomMessage.RodSeen: { int s = r.Byte(); var rod = RodState.Read(ref r); if (!r.Failed && s < cards.Length && cards[s] != null && s != Slot) RodSeen?.Invoke(cards[s], rod); break; }
                case RoomMessage.Moved: { int s = r.Byte(); byte to = r.Byte(); if (!r.Failed && s < cards.Length && cards[s] != null) { cards[s].Place = to; Moved?.Invoke(cards[s]); } break; }
                case RoomMessage.Noted: { int s = r.Byte(); var on = (Instrument)r.Byte(); int key = r.Byte(); float hard = r.Byte() / 255f; if (!r.Failed && s < cards.Length && cards[s] != null && key < Machines.Keys(on)) Noted?.Invoke(cards[s], on, key, hard); break; }
                case RoomMessage.MachineSeen:
                {
                    int s = r.Byte(), index = r.Byte(); var act = (MachineAct)r.Byte(); var with = r.Blob(RoomHost.MostAtMachine); if (r.Failed || s >= cards.Length || cards[s] == null || !Machines.Exists(index)) break;
                    if (act == MachineAct.End) { int got = Number(with), k = (int)Machines.KindOf(index); if (got > scores[s, k]) scores[s, k] = got; } MachineSeen?.Invoke(cards[s], index, act, with); break;
                }
                case RoomMessage.Ran: { int s = r.Byte(), course = r.Byte(), ms = (int)Math.Min(r.UInt(), 3600000u); bool fresh = r.Bool(); if (r.Failed || s >= cards.Length || cards[s] == null || course >= 16 || ms <= 0) break; if (best[s, course] == 0 || ms < best[s, course]) best[s, course] = ms; if (fresh) Ran?.Invoke(cards[s], course, ms); break; }
                case RoomMessage.Place: { Vector3 to = r.Vector(); float yaw = r.Float(); if (!r.Failed) Placed?.Invoke(to, yaw); break; }
            }
        }

        /// <summary>Runs the clock down between updates from the host.</summary>
        public void Tick(float dt) { if (NextGame > 0f) NextGame = Mathf.Max(0f, NextGame - dt); }
    }
}
