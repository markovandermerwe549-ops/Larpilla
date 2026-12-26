using System;
using System.Collections.Generic;
using Larpilla.Cosmetics;
using Larpilla.GameModes;
using Larpilla.Protocol;
using UnityEngine;

namespace Larpilla.Room
{
    /// <summary>One player's side of the room: who is here, where they are, what the round is doing.</summary>
    public sealed class RoomClient
    {
        /// <summary>Hands a finished message to the host. The bytes are only valid during the call.</summary>
        public delegate void Sender(ReadOnlySpan<byte> message, bool reliable);
        readonly Sender send; readonly NetWriter w = new NetWriter(256);
        readonly PlayerCard[] cards = new PlayerCard[RoomHost.Seats];
        readonly SnapshotBuffer[] motion = new SnapshotBuffer[RoomHost.Seats];
        GameMode rules = GameMode.Create(GameModeId.Casual, 0);

        public int Slot { get; private set; } = -1;
        public bool Joined => Slot >= 0;
        public bool Private { get; private set; }
        public string Code { get; private set; } = "";
        public string RoomId { get; private set; } = "";
        public IReadOnlyList<PlayerCard> Cards => cards;
        public PlayerCard Me => Slot >= 0 ? cards[Slot] : null;
        public int Count { get { int n = 0; foreach (var c in cards) if (c != null) n++; return n; } }

        public GameModeId Mode { get; private set; }
        public RoundPhase Phase { get; private set; }
        public float Remaining;
        public int Round, Progress, Goal; public uint Flags;
        public readonly List<PlayerEntry> Players = new List<PlayerEntry>(16);
        public PlayerRole Role { get { foreach (var p in Players) if (p.Id == (ulong)(Slot + 1)) return p.Role; return PlayerRole.Free; } }
        public bool Held => Phase == RoundPhase.Playing && rules.IsHeld(Role);
        public float SpeedFactor => rules.SpeedFactor(Role);
        public (GameModeId mode, int votes, int needed)? Ballot { get; private set; }
        public (CreatureMood mood, Vector3 position, float yaw, float at) Creature { get; private set; }
        /// <summary>Smoothed round trip in seconds.</summary>
        public float Ping { get; private set; }
        public long BytesIn { get; private set; }
        public long BytesOut { get; private set; }

        public event Action Welcomed, ModeChanged;
        public event Action<PlayerCard> PlayerJoined, LooksChanged;
        public event Action<PlayerCard, string> PlayerLeft;
        public event Action<ModeEvent> Raised;
        public event Action<PropState, bool> PropChanged;           // state, ownership message
        public event Action<PropState, int> PropSpawned;            // state, kind
        public event Action<ushort> PropRemoved;
        public event Action<Vector3> Pulled;
        public event Action<RoomVar, int> VarChanged;
        /// <summary>The host wants proof of who we are: get this signed and answer.</summary>
        public event Action<string> Challenged;
        /// <summary>Somebody spoke: who, the packet's number, and the packet.</summary>
        public event Action<int, int, byte[]> Spoke;

        public RoomClient(Sender send) { this.send = send; for (int i = 0; i < motion.Length; i++) motion[i] = new SnapshotBuffer(); }
        public SnapshotBuffer MotionOf(int slot) => motion[slot];

        // ---- out ---------------------------------------------------------------------------------------------------

        void Out(bool reliable) { BytesOut += w.Length; send(w.Span, reliable); }
        public void SendPose(in RigSnapshot s) { w.Begin(RoomMessage.Pose); s.Write(w.Space(RigSnapshot.Size)); Out(false); }
        public void ReportTouch(ulong id) { if (id >= 1 && id <= RoomHost.Seats) Report(WorldReport.Touched, (int)id - 1); }
        public void Report(WorldReport what, int arg = 0) { w.Begin(RoomMessage.Report).Byte((byte)what).Byte(arg < 0 ? 255 : arg); Out(true); }
        public void Vote(GameModeId mode) { w.Begin(RoomMessage.Vote).Byte((byte)mode); Out(true); }
        public void SendLooks(string name, int r, int g, int b, IReadOnlyList<ushort> outfit) { w.Begin(RoomMessage.Looks).Text(name).Byte(r).Byte(g).Byte(b); for (int i = 0; i < Wardrobe.Slots; i++) w.UShort(i < outfit.Count ? outfit[i] : 0); Out(true); }
        public void ClaimProp(ushort id, bool leftHand) { w.Begin(RoomMessage.PropClaim).UShort(id).Bool(leftHand); Out(true); }
        public void MoveProp(in PropState s, bool reliable) { w.Begin(RoomMessage.PropMove); s.Write(w); Out(reliable); }
        public void SpawnProp(int kind, Vector3 at) { w.Begin(RoomMessage.PropSpawn).Byte(kind).Vector(at); Out(true); }
        public void ClearProps() { w.Begin(RoomMessage.PropClear); Out(true); }
        public void Remove(int slot) { w.Begin(RoomMessage.Moderate).Byte((byte)ModerateAction.Remove).Byte(slot).Vector(Vector3.zero); Out(true); }
        public void Pull(int slot, Vector3 to) { w.Begin(RoomMessage.Moderate).Byte((byte)ModerateAction.Pull).Byte(slot).Vector(to); Out(true); }
        public void SetVar(RoomVar which, int value) { w.Begin(RoomMessage.SetVar).Byte((byte)which).Byte(Mathf.Clamp(value, 0, 255)); Out(true); }
        public void Answer(byte[] pass) { w.Begin(RoomMessage.Answer).Blob(pass); Out(true); }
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
                    Array.Clear(cards, 0, cards.Length); foreach (var m in motion) m.Clear();
                    int slot = r.Byte(); Private = r.Bool(); Code = r.Text(16); RoomId = r.Text(96); int n = r.Byte();
                    for (int i = 0; i < n && !r.Failed; i++) { var c = PlayerCard.Read(ref r); if (c.Slot < cards.Length) cards[c.Slot] = c; }
                    if (r.Failed || slot >= cards.Length || cards[slot] == null) return;
                    Slot = slot; Welcomed?.Invoke();
                    int count = r.UShort(); for (int i = 0; i < count && !r.Failed; i++) { int kind = r.Byte(); var p = PropState.Read(ref r); if (r.Failed) break; if (kind != 255) PropSpawned?.Invoke(p, kind); else PropChanged?.Invoke(p, true); }
                    break;
                }
                case RoomMessage.Joined: { var c = PlayerCard.Read(ref r); if (r.Failed || c.Slot >= cards.Length) return; cards[c.Slot] = c; motion[c.Slot].Clear(); PlayerJoined?.Invoke(c); break; }
                case RoomMessage.LooksChanged: { var c = PlayerCard.Read(ref r); if (r.Failed || c.Slot >= cards.Length || cards[c.Slot] == null) return; cards[c.Slot] = c; LooksChanged?.Invoke(c); break; }
                case RoomMessage.Left: { int s = r.Byte(); string why = r.Text(64); if (s >= cards.Length || cards[s] == null) return; var c = cards[s]; cards[s] = null; motion[s].Clear(); PlayerLeft?.Invoke(c, why); break; }
                case RoomMessage.Poses:
                {
                    int n = r.Byte();
                    for (int i = 0; i < n; i++) { int s = r.Byte(); var b = r.Bytes(RigSnapshot.Size); if (r.Failed || s >= cards.Length) return; if (cards[s] != null && RigSnapshot.TryRead(b, out var pose)) motion[s].Add(pose, now); }
                    break;
                }
                case RoomMessage.Mode:
                {
                    var id = (GameModeId)r.Byte(); var phase = (RoundPhase)r.Byte(); float left = r.Float(); int round = r.UShort(), progress = r.UShort(), goal = r.UShort(); uint flags = r.UInt(); int n = r.Byte(); if (r.Failed || id > GameModeId.FreezeTag) return;
                    if (id != Mode || rules.Id != id) { rules = GameMode.Create(id, 0); Ballot = null; }
                    Mode = id; Phase = phase; Remaining = left; Round = round; Progress = progress; Goal = goal; Flags = flags; Players.Clear();
                    for (int i = 0; i < n; i++) { var e = new PlayerEntry { Id = r.Byte(), Role = (PlayerRole)r.Byte(), Target = r.Byte(), Score = r.UShort(), Clock = r.Float() }; if (r.Failed) break; Players.Add(e); }
                    ModeChanged?.Invoke(); break;
                }
                case RoomMessage.ModeEvent: { var e = new ModeEvent((ModeEventKind)r.Byte(), r.Byte(), r.Byte(), r.Float()); if (!r.Failed) Raised?.Invoke(e); break; }
                case RoomMessage.Votes: { int m = r.Byte(), n = r.Byte(), need = r.Byte(); Ballot = m == 255 || n == 0 ? ((GameModeId, int, int)?)null : ((GameModeId)m, n, need); ModeChanged?.Invoke(); break; }
                case RoomMessage.PropOwner: { var p = PropState.Read(ref r); if (!r.Failed) PropChanged?.Invoke(p, true); break; }
                case RoomMessage.PropMoved: { var p = PropState.Read(ref r); if (!r.Failed) PropChanged?.Invoke(p, false); break; }
                case RoomMessage.PropSpawned: { int kind = r.Byte(); var p = PropState.Read(ref r); if (!r.Failed) PropSpawned?.Invoke(p, kind); break; }
                case RoomMessage.PropsCleared: { int n = r.UShort(); for (int i = 0; i < n; i++) { ushort id = r.UShort(); if (r.Failed) return; PropRemoved?.Invoke(id); } break; }
                case RoomMessage.Pong: { float rtt = now - r.Float(); if (!r.Failed && rtt >= 0f && rtt < 10f) Ping = Ping <= 0f ? rtt : Mathf.Lerp(Ping, rtt, 0.25f); break; }
                case RoomMessage.Creature: { var mood = (CreatureMood)r.Byte(); Vector3 at = r.Vector(); float yaw = r.Float(); if (!r.Failed) Creature = (mood, at, yaw, now); break; }
                case RoomMessage.Said: { int s = r.Byte(), no = r.UShort(); var d = r.Blob(RoomHost.MaxSpeech); if (!r.Failed && s < cards.Length && cards[s] != null && s != Slot) Spoke?.Invoke(s, no, d); break; }
                case RoomMessage.Challenge: { string c = r.Text(96); if (!r.Failed) Challenged?.Invoke(c); break; }
                case RoomMessage.Var: { int which = r.Byte(), value = r.Byte(); if (!r.Failed && which < (int)RoomVar.Count) VarChanged?.Invoke((RoomVar)which, value); break; }
                case RoomMessage.Pull: { Vector3 to = r.Vector(); if (!r.Failed) Pulled?.Invoke(to); break; }
            }
        }

        /// <summary>Runs the clock down between updates from the host.</summary>
        public void Tick(float dt) { if (Remaining > 0f) Remaining = Mathf.Max(0f, Remaining - dt); }
    }
}
