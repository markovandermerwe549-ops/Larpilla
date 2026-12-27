using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using Larpilla.Cosmetics;
using Larpilla.GameModes;
using Larpilla.Moderation;
using Larpilla.Protocol;
using Larpilla.Room;
using NUnit.Framework;
using UnityEngine;

namespace Larpilla.Tests
{
    /// <summary>Whole rooms over a simulated connection with lag, jitter and loss. Some of the players cheat.</summary>
    [Parallelizable(ParallelScope.Self | ParallelScope.Children)]
    public class RoomTests
    {
        /// <summary>Delivers messages late, loses some unreliable ones, keeps reliable ones in order.</summary>
        sealed class Net : IRoomLink
        {
            public sealed class Peer { public ulong Id; public RoomClient Client; public string Kicked; public float LastReliableDown, LastReliableUp; public Vector3 Head = new Vector3(0, 1, 0), Velocity; public float Clock; public bool Teleport, Silent; public Vector3? HandAt; }
            public readonly List<Peer> Peers = new List<Peer>(); readonly List<(float at, int order, Action deliver)> wires = new List<(float, int, Action)>(); readonly System.Random rng = new System.Random(5);
            public float Now, Lag = 0.05f, Jitter = 0.02f, Loss = 0.05f; int order; public RoomHost Host; long unix = 1_800_000_000; public long Unix => unix; public string Refusal => refusal ?? (Peers.Count > 0 ? Peers[Peers.Count - 1].Kicked : null); string refusal;

            public Net(RoomRules rules = null, WorldFacts world = null, int seed = 1) { rules ??= new RoomRules { RoomId = "r1", Private = true, Code = "TEST" }; rules.UnixNow = () => unix; Host = new RoomHost(this, rules, world ?? World(), new NameFilter(Array.Empty<byte>()), seed); }
            public static WorldFacts World() => new WorldFacts { maps = new[] { new WorldFacts.Map { name = "Hall", min = new Vector3(-60, -5, -60), max = new Vector3(60, 30, 60), lava = 0.5f, checkpoints = new[] { new Vector3(0, 1, 0), new Vector3(8, 1, 0), new Vector3(16, 1, 0) }, fuses = new[] { new Vector3(-10, 1, 0), new Vector3(-20, 1, 0), new Vector3(-20, 1, 10) }, exits = new[] { new Vector3(-30, 1, 0) }, patrol = new[] { new Vector3(-18, 0, 8), new Vector3(-12, 0, -8) }, props = new[] { new WorldFacts.PropSpot { id = 7, kind = "ball", at = new Vector3(1, 1, 1) } }, nav = Open(-40, -20, 60, 40) } } };
            public static NavGrid Open(float x, float z, int w, int h) => new NavGrid { origin = new Vector3(x, 0, z), cell = 1f, width = w, height = h, open = new string('1', w * h) };

            void Wire(Peer p, bool down, bool reliable, Action a)
            {
                if (!reliable && rng.NextDouble() < Loss) return;
                float at = Now + Lag + (float)rng.NextDouble() * Jitter; if (reliable) { ref float last = ref down ? ref p.LastReliableDown : ref p.LastReliableUp; at = last = Mathf.Max(at, last); }
                wires.Add((at, order++, a));
            }
            public void Send(ulong to, ReadOnlySpan<byte> m, bool reliable) { var p = Peers.Find(q => q.Id == to); if (p == null || p.Kicked != null) return; var b = m.ToArray(); Wire(p, true, reliable, () => { if (p.Kicked == null) p.Client.Receive(b, Now); }); }
            public void Disconnect(ulong id, string why) { var p = Peers.Find(q => q.Id == id); if (p != null) p.Kicked = why; }
            public float RoundTrip(ulong c) => Lag * 2f;
            public void SendUp(Peer p, byte[] b, bool reliable) => Wire(p, false, reliable, () => { if (p.Kicked == null) Host.Receive(p.Id, b, Now); });

            public JoinTicket Ticket(string account, string name) => new JoinTicket { AccountId = account, Name = name, FurR = 3, FurG = 4, FurB = 5, Outfit = new ushort[Wardrobe.Slots] };
            public Peer Join(string name, Action<JoinTicket> edit = null, Func<string, byte[]> sign = null)
            {
                var t = Ticket("acc-" + name, name); edit?.Invoke(t);
                var card = Host.Approve(t.Pack(), Peers.Count == 0, out refusal); if (card == null) return null;
                var p = new Peer { Id = (ulong)(100 + Peers.Count) }; p.Client = new RoomClient((m, rel) => SendUp(p, m.ToArray(), rel)); p.Client.Challenged += c => p.Client.Answer(sign != null ? sign(c) : Array.Empty<byte>()); Peers.Add(p); Host.Greet(p.Id, card, Now); return p;
            }
            public void Run(float seconds, Action<float> each = null)
            {
                const float dt = 1f / 72f; float pose = 0;
                for (float end = Now + seconds; Now < end;)
                {
                    Now += dt; each?.Invoke(Now); pose += dt; bool send = pose >= 1f / 24f; if (send) pose = 0;
                    foreach (var p in Peers) if (p.Kicked == null) { p.Head += p.Velocity * dt; p.Clock += dt; p.Client.Tick(dt); if (send && !p.Silent) { p.Client.SendPose(Pose(p)); p.Teleport = false; } }
                    Host.Tick(Now, dt);
                    foreach (var w in wires.Where(q => q.at <= Now).OrderBy(q => q.at).ThenBy(q => q.order).ToList()) { wires.Remove(w); w.deliver(); }
                }
            }
            public static RigSnapshot Pose(Peer p) => new RigSnapshot { Time = p.Clock + 1f, Head = p.Head, Velocity = p.Velocity, HeadRotation = Quaternion.identity, LeftRotation = Quaternion.identity, RightRotation = Quaternion.identity, Left = p.HandAt ?? p.Head + new Vector3(-.3f, -.4f, .2f), Right = p.HandAt ?? p.Head + new Vector3(.3f, -.4f, .2f), Teleported = p.Teleport };
        }

        static Net Crowd(int n, GameModeId mode = GameModeId.Casual, bool isPrivate = true) { var net = new Net(new RoomRules { RoomId = "r1", Private = isPrivate, Code = "TEST", Mode = mode }); for (int i = 0; i < n; i++) { var p = net.Join("APE" + i); p.Head = new Vector3(i * 2f, 1, 0); } return net; }

        [Test] public void SixteenPlayersSeeEachOtherMove()
        {
            var net = Crowd(16); int k = 0; foreach (var p in net.Peers) p.Velocity = new Vector3(0, 0, 1 + k++ * .2f); net.Run(4f);
            Assert.AreEqual(16, net.Host.Count); float worst = 0f;
            foreach (var viewer in net.Peers) { Assert.IsTrue(viewer.Client.Joined); Assert.AreEqual(16, viewer.Client.Count); foreach (var other in net.Peers) if (other != viewer) { var m = viewer.Client.MotionOf(net.Host.Find(other.Id).Card.Slot); Assert.IsTrue(m.Sample(net.Now, 0f, out var pose), "no movement arrived"); worst = Mathf.Max(worst, (pose.Head - other.Head).magnitude); } }
            TestContext.Progress.WriteLine($"MEASURE 16 players: worst lag behind the truth {worst:0.00} m, host sent {net.Host.BytesOut / 4000f:0} kB/s"); Assert.Less(worst, 2.2f); Assert.Less(net.Host.BytesOut / 4f, 260_000f);
        }

        [Test] public void TheSeventeenthPlayerIsTurnedAway() { var net = Crowd(16); Assert.IsNull(net.Join("LATE")); Assert.AreEqual("ROOM IS FULL", net.Refusal); }

        [Test] public void LeavingFreesTheSeatAndTellsEveryone()
        {
            var net = Crowd(3); net.Run(.5f); string who = null; net.Peers[0].Client.PlayerLeft += (c, why) => who = c.Name; net.Peers[1].Kicked = "gone"; net.Host.Drop(net.Peers[1].Id); net.Run(.5f);
            Assert.AreEqual("APE1", who); Assert.AreEqual(2, net.Peers[0].Client.Count); var p = net.Join("NEW"); net.Run(.5f); Assert.AreEqual(1, net.Host.Find(p.Id).Card.Slot, "slot is reused"); Assert.AreEqual("NEW", net.Peers[0].Client.Cards[1].Name); Assert.AreEqual(3, p.Client.Count);
        }

        [Test] public void ReconnectingReplacesTheOldGhost() { var net = Crowd(3); net.Run(.3f); var again = net.Join("APE1"); net.Run(.3f); Assert.IsNotNull(again); Assert.IsNotNull(net.Peers[1].Kicked); Assert.AreEqual(3, net.Host.Count); }

        [Test] public void TagsNeedARealTouch()
        {
            var net = Crowd(3, GameModeId.Tag); net.Run(7f); Assert.AreEqual(RoundPhase.Playing, net.Host.Mode.State.Phase); ulong it = net.Host.Mode.State.Any(PlayerRole.Tagger); var tagger = net.Peers[(int)it - 1]; var victim = net.Peers.First(p => p != tagger); ulong vid = net.Host.Find(victim.Id).Card.Id;
            victim.Head = tagger.Head + new Vector3(0, 0, 0); victim.Head = new Vector3(tagger.Head.x + 5f, 1, 0); victim.Teleport = true; net.Host.Find(victim.Id).Check.ExpectTeleport(); net.Run(.5f);
            tagger.Client.ReportTouch(vid); net.Run(.4f); Assert.AreEqual(PlayerRole.Tagger, net.Host.Mode.State.RoleOf(it), "five metres is not a tag");
            victim.Velocity = new Vector3(-4f, 0, 0); net.Run(1.1f); victim.Velocity = Vector3.zero; net.Run(3f); tagger.HandAt = victim.Head + Vector3.down * .3f; if ((tagger.HandAt.Value - tagger.Head).magnitude > 1.2f) tagger.HandAt = tagger.Head + (tagger.HandAt.Value - tagger.Head).normalized * 1.2f; net.Run(.4f); tagger.Client.ReportTouch(vid); net.Run(.4f);
            Assert.AreEqual(PlayerRole.Tagger, net.Host.Mode.State.RoleOf(vid)); Assert.AreEqual(PlayerRole.Tagger, net.Peers[0].Client.Players.First(e => e.Id == vid).Role, "everyone sees the new tagger");
        }

        [Test] public void SpeedHackersAreRemovedAndCannotReturn()
        {
            var net = Crowd(3); net.Run(1f); var cheat = net.Peers[2]; cheat.Velocity = new Vector3(0, 0, 40f); net.Run(1.2f); cheat.Velocity = new Vector3(0, 0, -40f); net.Run(1.2f); cheat.Velocity = new Vector3(40f, 0, 0); net.Run(1.5f);
            Assert.AreEqual("MOVEMENT CHECK FAILED", cheat.Kicked); Assert.AreEqual(2, net.Host.Count); Assert.IsNull(net.Join("APE2")); Assert.AreEqual("YOU WERE REMOVED FROM THIS ROOM", net.Refusal);
        }

        [Test] public void TeleportersAreRemoved() { var net = Crowd(2); net.Run(1f); var cheat = net.Peers[1]; for (int i = 0; i < 6 && cheat.Kicked == null; i++) { cheat.Head += new Vector3(i % 2 == 0 ? 30 : -30, 0, 0); cheat.Teleport = i % 2 == 0; net.Run(.4f); } Assert.IsNotNull(cheat.Kicked); }

        [Test] public void LongIceSlidesAreNotCheating()
        {   // 34 metres down the mountain pipe at up to 17 m/s
            var net = Crowd(2); net.Run(.5f); var p = net.Peers[1]; p.Head = new Vector3(0, 38, -50); p.Teleport = true; net.Host.Find(p.Id).Check.ExpectTeleport(); net.Run(.2f); float v = 2f;
            net.Run(11f, _ => { v = Mathf.Min(17f, v + 2.2f / 72f); p.Velocity = p.Head.y > 4f ? new Vector3(v * Mathf.Cos(net.Now * .7f), -v * .24f, v * Mathf.Sin(net.Now * .7f)) : Vector3.zero; }); Assert.IsNull(p.Kicked); Assert.Less(net.Host.Find(p.Id).Check.Strikes, 1f);
        }

        [Test] public void FloodsAndGarbageGetNowhere()
        {
            var net = Crowd(3); net.Run(.5f); var flood = net.Peers[1]; var junk = net.Peers[2]; var rng = new System.Random(3);
            net.Run(3f, _ => { if (flood.Kicked == null) for (int i = 0; i < 5; i++) flood.Client.Vote(GameModeId.Tag); if (junk.Kicked == null) { var b = new byte[rng.Next(1, 90)]; rng.NextBytes(b); net.SendUp(junk, b, true); } });
            Assert.IsNotNull(flood.Kicked); Assert.IsNotNull(junk.Kicked); Assert.AreEqual(1, net.Host.Count); Assert.IsNull(net.Peers[0].Kicked);
        }

        [Test] public void NothingAPlayerSendsCanThrow()
        {
            var net = Crowd(4); net.Run(.3f); var rng = new System.Random(11);
            for (int i = 0; i < 20000; i++) { var b = new byte[rng.Next(0, 80)]; rng.NextBytes(b); if (b.Length > 0) b[0] = (byte)rng.Next(0, 14); Assert.DoesNotThrow(() => net.Host.Receive(net.Peers[0].Id, b, net.Now + i * .1f)); var c = new byte[rng.Next(0, 200)]; rng.NextBytes(c); if (c.Length > 0) c[0] = (byte)rng.Next(30, 50); Assert.DoesNotThrow(() => net.Peers[1].Client.Receive(c, net.Now)); Assert.DoesNotThrow(() => net.Host.Approve(b, false, out _)); }
        }

        [Test] public void VoicesReachEverybodyElseAndNobodyCanFloodTheRoom()
        {
            var net = new Net(); net.Join("HOST"); net.Join("ANNA"); net.Join("BOB"); net.Run(.5f); net.Loss = 0f; var heard = new int[3]; var last = new byte[3][]; int[] from = new int[3];
            for (int i = 0; i < 3; i++) { int k = i; net.Peers[i].Client.Spoke += (slot, no, data) => { heard[k]++; from[k] = slot; last[k] = data; }; }
            for (int i = 0; i < 25; i++) { net.Peers[1].Client.SendVoice(i, new byte[] { 2, 9, (byte)i, 0 }); net.Run(.04f); } net.Run(.4f);
            Assert.AreEqual(0, heard[1], "nobody hears themselves"); Assert.AreEqual(25, heard[0], 3, "the host"); Assert.AreEqual(25, heard[2], 3, "the other guest"); Assert.AreEqual(1, from[2]); Assert.AreEqual(9, last[2][1]); Assert.AreEqual(3, net.Host.Count);
            heard[2] = 0; for (int i = 0; i < 100; i++) { for (int j = 0; j < 10; j++) net.Peers[1].Client.SendVoice(i * 10 + j, new byte[100]); net.Run(.01f); } Assert.Less(heard[2], 90, "ten times too much is cut down to what talking takes"); net.Run(1f); Assert.AreEqual(2, net.Host.Count, "and does not go on for ever");
            net.Peers[2].Client.SendVoice(1, new byte[RoomHost.MaxSpeech + 1]); net.Run(.3f); Assert.AreEqual(2, net.Host.Count, "one oversized packet is ignored, not fatal");
        }

        [Test] public void EverybodySeesWhoHasLegs()
        {
            var net = new Net(); net.Join("HOST"); var p = net.Join("WALKER", t => t.Outfit[(int)CosmeticSlot.Legs] = CosmeticCatalog.Legs); net.Run(.3f); Assert.AreEqual(CosmeticCatalog.Legs, net.Peers[0].Client.Cards[1].Outfit[(int)CosmeticSlot.Legs]); Assert.AreEqual(0, p.Client.Cards[0].Outfit[(int)CosmeticSlot.Legs]);
            p.Client.SendLooks("WALKER", 1, 2, 3, new ushort[Wardrobe.Slots]); net.Run(.3f); Assert.AreEqual(0, net.Peers[0].Client.Cards[1].Outfit[(int)CosmeticSlot.Legs], "taken off");
        }

        [Test] public void TrophiesCannotBeFaked()
        {
            var net = new Net(); net.Join("HOST"); var p = net.Join("LIAR", t => { t.ClaimedUnlocks = uint.MaxValue; t.Outfit[0] = 2; t.Outfit[11] = 122; }); net.Run(.3f); var c = net.Peers[0].Client.Cards[1]; Assert.AreEqual(0, c.Outfit[0], "the real crown"); Assert.AreEqual(0, c.Outfit[11], "staff lights");
            p.Client.SendLooks("LIAR", 1, 2, 3, new ushort[] { 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 113, 0 }); net.Run(.3f); c = net.Peers[0].Client.Cards[1]; Assert.AreEqual(1, c.Outfit[0], "cardboard crown is free"); Assert.AreEqual(0, c.Outfit[10], "the broom staff has to be won"); Assert.IsTrue(net.Host.Log.Any(l => l.Contains("unauthorised")));
        }

        /// <summary>RSA.Create(size) quietly makes a smaller key in Unity's runtime. This one asks for the size and gets it.</summary>
        static RSA NewKey() => new RSACryptoServiceProvider(2048) { PersistKeyInCsp = false };
        static readonly Lazy<RSA> Server = new Lazy<RSA>(NewKey);
        static byte[] Sign(PlayerPass p, RSA key = null) { var b = p.Body(); return b.Concat((key ?? Server.Value).SignData(b, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)).ToArray(); }
        static Net Guarded() { var net = new Net(new RoomRules { RoomId = "room-9", Code = "", ServerKey = Server.Value.ExportParameters(false), RequirePass = true }); net.Join("HOST", null, c => Sign(Pass("HOST", net, c))); net.Run(.3f); return net; }
        static PlayerPass Pass(string name, Net net, string challenge, PlayerRights rights = PlayerRights.None) => new PlayerPass { AccountId = "acc-" + name, Challenge = challenge, Rights = rights, Unlocks = 0b11, Expires = (uint)net.Unix + 600 };
        static Net.Peer Try(Net net, string name, Func<string, byte[]> sign, Action<JoinTicket> edit = null) { var p = net.Join(name, edit, sign); net.Run(.4f); return p; }

        [Test] public void OnlyTheServerCanGrantRights()
        {
            var net = Guarded(); Assert.AreEqual("SIGN IN TO PLAY ONLINE", Try(net, "NOPASS", null).Kicked);
            using (var other = NewKey()) Assert.AreEqual("BAD PASS", Try(net, "FORGER", c => Sign(Pass("FORGER", net, c, PlayerRights.Staff), other)).Kicked);
            Assert.AreEqual("BAD PASS", Try(net, "TAMPER", c => { var b = Sign(Pass("TAMPER", net, c)); b[1] = (byte)PlayerRights.Staff; return b; }).Kicked); Assert.AreEqual("PASS BELONGS TO SOMEONE ELSE", Try(net, "THIEF", c => Sign(Pass("STAFFER", net, c, PlayerRights.Staff))).Kicked);
            byte[] kept = null; Assert.IsNull(Try(net, "DEV", c => kept = Sign(Pass("DEV", net, c, PlayerRights.Staff))).Kicked); Assert.AreEqual("PASS IS FOR ANOTHER ROOM", Try(net, "DEV", _ => kept).Kicked, "a pass a host has seen cannot be used again");
            Assert.AreEqual("PASS EXPIRED", Try(net, "OLD", c => { var p = Pass("OLD", net, c); p.Expires = (uint)net.Unix - 1; return Sign(p); }).Kicked); StringAssert.StartsWith("BANNED FOR 3 DAYS", Try(net, "BANNED", c => { var p = Pass("BANNED", net, c); p.BannedUntil = (uint)net.Unix + 3 * 86400; return Sign(p); }).Kicked);
            var honest = Try(net, "HONEST", c => Sign(Pass("HONEST", net, c)), t => t.Outfit[0] = 2); Assert.IsNull(honest.Kicked); var seen = net.Peers[0].Client.Cards.First(c => c != null && c.Name == "HONEST"); Assert.AreEqual(2, seen.Outfit[0], "a signed trophy is accepted"); Assert.AreEqual(PlayerRights.None, seen.Rights);
        }

        [Test] public void SilentGuestsAreNotLetIn() { var net = Guarded(); var card = net.Host.Approve(net.Ticket("acc-MUTE", "MUTE").Pack(), false, out _); var p = new Net.Peer { Id = 500 }; p.Client = new RoomClient((m, rel) => net.SendUp(p, m.ToArray(), rel)); net.Peers.Add(p); net.Host.Greet(p.Id, card, net.Now); net.Run(1f); Assert.AreEqual(1, net.Host.Count); p.Client.Vote(GameModeId.Tag); net.Run(16f); Assert.AreEqual("SIGN IN TO PLAY ONLINE", p.Kicked); }

        [Test] public void ModeratorPowersAreCheckedByTheHost()
        {
            var net = Guarded(); var mod = Try(net, "MOD", c => Sign(Pass("MOD", net, c, PlayerRights.Moderator))); var plain = Try(net, "PLAIN", c => Sign(Pass("PLAIN", net, c))); var rude = Try(net, "RUDE", c => Sign(Pass("RUDE", net, c))); var staff = Try(net, "DEV", c => Sign(Pass("DEV", net, c, PlayerRights.Staff)));
            plain.Client.Remove(3); net.Run(.3f); Assert.IsNull(rude.Kicked); Assert.IsTrue(net.Host.Log.Any(l => l.Contains("tried to use moderator powers")));
            mod.Client.Remove(4); net.Run(.3f); Assert.IsNull(staff.Kicked, "moderators cannot remove staff"); mod.Client.Remove(3); net.Run(.3f); Assert.AreEqual("REMOVED BY A MODERATOR", rude.Kicked);
            Vector3? pulled = null; plain.Client.Pulled += v => pulled = v; mod.Client.Pull(2, Vector3.up); net.Run(.3f); Assert.IsNull(pulled, "pulling is for staff"); staff.Client.Pull(2, new Vector3(1, 2, 3)); net.Run(.3f); Assert.AreEqual(new Vector3(1, 2, 3), pulled);
        }

        [Test] public void PublicRoomsVoteAndPrivateHostsDecide()
        {
            var net = Crowd(5, isPrivate: false); net.Run(6f); net.Peers[0].Client.Vote(GameModeId.Infection); net.Run(.3f); Assert.AreEqual(GameModeId.Casual, net.Host.Mode.Id); Assert.AreEqual((GameModeId.Infection, 1, 3), net.Peers[4].Client.Ballot);
            net.Peers[1].Client.Vote(GameModeId.Infection); net.Peers[2].Client.Vote(GameModeId.Infection); net.Run(.4f); Assert.AreEqual(GameModeId.Infection, net.Host.Mode.Id); Assert.AreEqual(GameModeId.Infection, net.Peers[4].Client.Mode);
            var mine = Crowd(3); mine.Run(.3f); mine.Peers[1].Client.Vote(GameModeId.Hunt); mine.Run(.3f); Assert.AreEqual(GameModeId.Casual, mine.Host.Mode.Id); mine.Peers[0].Client.Vote(GameModeId.Hunt); mine.Run(.3f); Assert.AreEqual(GameModeId.Hunt, mine.Host.Mode.Id);
        }

        [Test] public void InfectionRunsToAWinnerOverABadConnection()
        {
            var net = Crowd(6, GameModeId.Infection); net.Lag = .12f; net.Jitter = .06f; net.Loss = .15f; int ended = 0; var dice = new System.Random(9); net.Peers[3].Client.Raised += e => { if (e.Kind == ModeEventKind.RoundEnded) ended++; };
            net.Run(60f, _ =>
            {
                if (net.Host.Mode.State.Phase != RoundPhase.Playing) return;
                foreach (var p in net.Peers) { if (p.Client.Role != PlayerRole.Tagger) { p.Velocity = Vector3.zero; continue; } var prey = net.Peers.Where(q => q.Client.Role == PlayerRole.Runner).OrderBy(q => (q.Head - p.Head).magnitude).FirstOrDefault(); if (prey == null) { p.Velocity = Vector3.zero; continue; } Vector3 d = prey.Head - p.Head; p.Velocity = d.magnitude > .9f ? d.normalized * 5f : Vector3.zero; if (d.magnitude < 1.1f) { p.HandAt = null; if (dice.NextDouble() < .1) p.Client.ReportTouch((ulong)(prey.Client.Slot + 1)); } }
            });
            Assert.GreaterOrEqual(ended, 1); Assert.IsTrue(net.Peers.All(p => p.Kicked == null), "nobody honest is removed: " + string.Join("; ", net.Host.Log));
        }

        [Test] public void LavaCannotBeIgnored() { var net = Crowd(1, GameModeId.FloorIsLava); net.Join("MATE").Head = new Vector3(4, 5, 0); net.Peers[0].Head = new Vector3(0, .6f, 0); net.Run(5f + 14f + 5f); Assert.Less(net.Host.Mode.State.Players[0].Clock, 3f, "stood in lava and said nothing"); Assert.AreEqual(3f, net.Host.Mode.State.Players[1].Clock); }

        [Test] public void CheckpointsNeedYouToBeThere() { var net = Crowd(1, GameModeId.Parkour); net.Run(.5f); var p = net.Peers[0]; p.Client.Report(WorldReport.Checkpoint, 0); p.Client.Report(WorldReport.Checkpoint, 1); p.Client.Report(WorldReport.Checkpoint, 2); net.Run(1f); Assert.AreEqual(0f, net.Host.Mode.State.Players[0].Clock); p.Client.Report(WorldReport.Checkpoint, 0); p.Velocity = new Vector3(6, 0, 0); net.Run(8f / 6f); p.Client.Report(WorldReport.Checkpoint, 1); net.Run(8f / 6f); p.Velocity = Vector3.zero; p.Client.Report(WorldReport.Checkpoint, 2); net.Run(.5f); Assert.Greater(net.Host.Mode.State.Players[0].Clock, 2f); }

        [Test] public void LooseThingsHaveOneOwner()
        {
            var net = Crowd(3); net.Peers[0].Head = new Vector3(1, 1.2f, .6f); net.Peers[1].Head = new Vector3(1, 1.2f, 1.6f); net.Peers[2].Head = new Vector3(40, 1, 0); var seen = new Dictionary<int, PropState>(); for (int i = 0; i < 3; i++) { int k = i; net.Peers[i].Client.PropChanged += (s, own) => seen[k] = s; } net.Run(.4f);
            net.Peers[2].Client.ClaimProp(7, true); net.Run(.3f); Assert.AreEqual(PropState.Nobody, seen[2].Owner, "too far away"); net.Peers[0].Client.ClaimProp(7, true); net.Run(.3f); Assert.IsTrue(seen.Values.All(s => s.Owner == 0 && s.Held)); net.Peers[1].Client.ClaimProp(7, false); net.Run(.3f); Assert.AreEqual(0, seen[1].Owner, "already held");
            net.Peers[1].Client.MoveProp(new PropState { Id = 7, Position = Vector3.up, Rotation = Quaternion.identity }, true); net.Run(.3f); Assert.AreEqual(0, net.Host.Props[7].Owner); net.Peers[0].Client.MoveProp(new PropState { Id = 7, Held = false, Position = new Vector3(1, 1.5f, 1), Velocity = new Vector3(0, 3, 6), Rotation = Quaternion.identity }, true); net.Run(.3f); Assert.IsFalse(seen[1].Held); Assert.AreEqual(6f, seen[1].Velocity.z, .01f);
            net.Peers[1].Client.ClaimProp(7, false); net.Run(.3f); Assert.AreEqual(1, seen[0].Owner); var late = net.Join("LATE"); PropState got = default; late.Client.PropChanged += (s, own) => got = s; net.Run(.3f); Assert.AreEqual(1, got.Owner, "late joiners are told"); net.Host.Drop(net.Peers[1].Id); net.Run(.3f); Assert.AreEqual(PropState.Nobody, seen[0].Owner);
        }

        [Test] public void SandboxToysAreLimitedAndCleanedUp() { var net = Crowd(2, GameModeId.Sandbox); net.Run(.3f); int alive = 0; net.Peers[1].Client.PropSpawned += (s, k) => alive++; net.Peers[1].Client.PropRemoved += id => alive--; for (int i = 0; i < 9; i++) { net.Peers[0].Client.SpawnProp(1, net.Peers[0].Head + Vector3.up); net.Run(.2f); } Assert.AreEqual(SandboxMode.ObjectsPerPlayer, alive); net.Peers[0].Client.ClearProps(); net.Run(.3f); Assert.AreEqual(0, alive); net.Peers[0].Client.SpawnProp(2, net.Peers[0].Head); net.Run(.2f); Assert.AreEqual(1, alive); net.Peers[0].Client.Vote(GameModeId.Casual); net.Run(.3f); Assert.AreEqual(0, alive); }

        [Test] public void TheUnderstudyHuntsAndFriendsHelp()
        {
            var net = Crowd(2, GameModeId.Horror); var a = net.Peers[0]; var b = net.Peers[1]; a.Head = new Vector3(-16, 1, 4); b.Head = new Vector3(-15, 1, 3.4f); net.Run(60f, _ => { }); var s = net.Host.Mode.State; bool caught = net.Host.Log.Count > 0 && (s.CountRole(PlayerRole.Downed) + s.CountRole(PlayerRole.Out) > 0 || s.Phase != RoundPhase.Playing); Assert.IsTrue(caught, "stood still in its patrol for a minute and was never found; mood " + net.Host.Creature.Mood + " at " + net.Host.Creature.Position); Assert.Greater(b.Client.Creature.at, 0f);
        }

        [Test] public void PathsGoAroundWalls() { var g = Net.Open(0, 0, 12, 12); var c = g.open.ToCharArray(); for (int y = 0; y < 10; y++) c[y * 12 + 6] = '0'; g.open = new string(c); var path = new List<Vector3>(); Assert.IsTrue(g.FindPath(new Vector3(2, 0, 2), new Vector3(10, 0, 2), path)); Assert.IsTrue(path.All(p => { var q = g.Cell(p); return g.IsOpen(q.x, q.y); })); Assert.Greater(path.Max(p => p.z), 10f); Assert.IsFalse(g.CanSee(new Vector3(2, 0, 2), new Vector3(10, 0, 2))); for (int y = 0; y < 12; y++) c[y * 12 + 6] = '0'; g.open = new string(c); Assert.IsFalse(g.FindPath(new Vector3(2, 0, 2), new Vector3(10, 0, 2), path)); }

        [Test] public void GravityIsSharedOnlyInPrivateSandboxes() { var net = Crowd(2, GameModeId.Sandbox); int seen = -1; net.Peers[1].Client.VarChanged += (v, n) => seen = n; net.Run(.3f); net.Peers[0].Client.SetVar(RoomVar.GravityTenths, 7); net.Run(.3f); Assert.AreEqual(7, seen); net.Peers[0].Client.Vote(GameModeId.Casual); net.Run(.3f); net.Peers[0].Client.SetVar(RoomVar.GravityTenths, 3); net.Run(.3f); Assert.AreEqual(7, seen); var open = Crowd(2, GameModeId.Sandbox, false); int o = -1; open.Peers[1].Client.VarChanged += (v, n) => o = n; open.Run(.3f); open.Peers[0].Client.SetVar(RoomVar.GravityTenths, 9); open.Run(.3f); Assert.AreEqual(2, o); }

        [Test] public void BadNamesAreReplacedNotRefused() { var net = new Net(); net.Join("HOST"); net.Join("X", t => t.Name = "<b>\u0001!!"); net.Run(.2f); string n = net.Peers[0].Client.Cards[1].Name; Assert.IsTrue(n.All(char.IsLetterOrDigit), n); Assert.Greater(n.Length, 0); }

        [Test] public void OldVersionsAreToldToUpdate() { var net = new Net(); net.Join("HOST"); Assert.IsNull(net.Join("OLD", t => t.Version = 1)); Assert.AreEqual("UPDATE YOUR GAME TO JOIN", net.Refusal); }
        [Test] public void DesktopStaysOutOfHeadsetRooms() { var net = new Net(new RoomRules { RoomId = "r1", AllowDesktop = false }); net.Join("HOST"); Assert.IsNull(net.Join("DESK", t => t.Desktop = true)); Assert.AreEqual("HEADSETS ONLY IN THIS ROOM", net.Refusal); }
    }
}
