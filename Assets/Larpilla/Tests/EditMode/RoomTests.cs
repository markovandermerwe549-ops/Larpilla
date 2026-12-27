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
        internal sealed class Net : IRoomLink
        {
            public sealed class Peer { public ulong Id; public RoomClient Client; public string Kicked; public float LastReliableDown, LastReliableUp; public Vector3 Head = new Vector3(0, 1, 0), Velocity; public float Clock; public bool Teleport, Silent; public Vector3? HandAt; }
            public readonly List<Peer> Peers = new List<Peer>(); readonly List<(float at, int order, Action deliver)> wires = new List<(float, int, Action)>(); readonly System.Random rng = new System.Random(5);
            public float Now, Lag = 0.05f, Jitter = 0.02f, Loss = 0.05f; int order; public RoomHost Host; long unix = 1_800_000_000; public long Unix => unix; public string Refusal => refusal ?? (Peers.Count > 0 ? Peers[Peers.Count - 1].Kicked : null); string refusal;

            public Net(RoomRules rules = null, WorldFacts world = null, int seed = 1) { rules ??= new RoomRules { RoomId = "r1", Private = true, Code = "TEST" }; rules.UnixNow = () => unix; Host = new RoomHost(this, rules, world ?? World(), new NameFilter(Array.Empty<byte>()), seed); }
            public static WorldFacts World() => new WorldFacts { maps = new[] {
                new WorldFacts.Map { name = "Den", min = new Vector3(-60, -5, -60), max = new Vector3(60, 30, 60), spawns = new[] { new Vector3(0, 1, 0), new Vector3(3, 1, 0) }, props = new[] { new WorldFacts.PropSpot { id = 7, kind = "BALL", at = new Vector3(1, 1, 1) } } },
                new WorldFacts.Map { name = "Grid", min = new Vector3(-14, -1, -214), max = new Vector3(14, 15, -186), spawns = Enumerable.Range(0, 16).Select(i => new Vector3(-9 + 6 * (i % 4), 1, -209 + 6 * (i / 4))).ToArray() } } };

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
            public Peer Join(string name, Action<JoinTicket> edit = null, Func<string, byte[]> sign = null, Func<string, (byte[] proof, byte[] crown)> prove = null)
            {
                var t = Ticket("acc-" + name, name); edit?.Invoke(t);
                var card = Host.Approve(t.Pack(), Peers.Count == 0, out refusal); if (card == null) return null;
                var p = new Peer { Id = (ulong)(100 + Peers.Count) }; p.Client = new RoomClient((m, rel) => SendUp(p, m.ToArray(), rel)); p.Client.Placed += (to, yaw) => { p.Head = to; p.Velocity = Vector3.zero; p.HandAt = null; p.Teleport = true; }; p.Client.Challenged += c => { var q = prove != null ? prove(c) : (Array.Empty<byte>(), Array.Empty<byte>()); p.Client.Answer(sign != null ? sign(c) : Array.Empty<byte>(), q.Item1, q.Item2); }; Peers.Add(p); Host.Greet(p.Id, card, Now); return p;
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

        static Net Crowd(int n, bool isPrivate = true) { var net = new Net(new RoomRules { RoomId = "r1", Private = isPrivate, Code = "TEST" }); for (int i = 0; i < n; i++) { var p = net.Join("APE" + i); p.Head = new Vector3(i * 2f, 1, 0); } return net; }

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
            net.Run(3f, _ => { if (flood.Kicked == null) for (int i = 0; i < 5; i++) flood.Client.Go(true); if (junk.Kicked == null) { var b = new byte[rng.Next(1, 90)]; rng.NextBytes(b); net.SendUp(junk, b, true); } });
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

        [Test] public void SilentGuestsAreNotLetIn() { var net = Guarded(); var card = net.Host.Approve(net.Ticket("acc-MUTE", "MUTE").Pack(), false, out _); var p = new Net.Peer { Id = 500 }; p.Client = new RoomClient((m, rel) => net.SendUp(p, m.ToArray(), rel)); net.Peers.Add(p); net.Host.Greet(p.Id, card, net.Now); net.Run(1f); Assert.AreEqual(1, net.Host.Count); p.Client.Go(true); net.Run(16f); Assert.AreEqual("SIGN IN TO PLAY ONLINE", p.Kicked); }

        [Test] public void ModeratorPowersAreCheckedByTheHost()
        {
            var net = Guarded(); var mod = Try(net, "MOD", c => Sign(Pass("MOD", net, c, PlayerRights.Moderator))); var plain = Try(net, "PLAIN", c => Sign(Pass("PLAIN", net, c))); var rude = Try(net, "RUDE", c => Sign(Pass("RUDE", net, c))); var staff = Try(net, "DEV", c => Sign(Pass("DEV", net, c, PlayerRights.Staff)));
            plain.Client.Remove(3); net.Run(.3f); Assert.IsNull(rude.Kicked); Assert.IsTrue(net.Host.Log.Any(l => l.Contains("tried to use moderator powers")));
            mod.Client.Remove(4); net.Run(.3f); Assert.IsNull(staff.Kicked, "moderators cannot remove staff"); mod.Client.Remove(3); net.Run(.3f); Assert.AreEqual("REMOVED BY A MODERATOR", rude.Kicked);
            Vector3? pulled = null; plain.Client.Placed += (v, yaw) => pulled = v; mod.Client.Pull(2, Vector3.up); net.Run(.3f); Assert.IsNull(pulled, "pulling is for staff"); staff.Client.Pull(2, new Vector3(1, 2, 3)); net.Run(.3f); Assert.AreEqual(new Vector3(1, 2, 3), pulled);
        }

        // ---- the Grid ----------------------------------------------------------------------------------------------

        static Net Arena(int n) { var net = Crowd(n); net.Run(.5f); foreach (var p in net.Peers) p.Client.Go(true); net.Run(GridRules.SafeSeconds + .8f); foreach (var p in net.Peers) Assert.IsTrue(p.Client.Mine.InGrid); return net; }
        static ulong Id(Net net, Net.Peer p) => net.Host.Find(p.Id).Card.Id;
        static GridEntry Entry(Net net, Net.Peer p) { net.Host.Grid.TryGet(Id(net, p), out var e); return e; }
        /// <summary>What an honest player sends: from the pistol in the right hand, at what they see.</summary>
        static Shot At(Net net, Net.Peer by, Net.Peer whom, bool head = false) { Vector3 from = by.Head + new Vector3(.3f, -.3f, .4f); return new Shot { From = from, Direction = (whom.Head + Vector3.down * (head ? 0f : .3f) - from).normalized, Victim = Id(net, whom), Head = head }; }

        [Test] public void TheButtonTakesYouThereAndBack()
        {
            var net = Crowd(3); net.Run(.5f); var p = net.Peers[1]; Vector3 before = p.Head; p.Client.Go(true); net.Run(.5f); Assert.AreEqual(0, Vector3.Distance(p.Head, before) < 50f ? 1 : 0); Assert.IsTrue(net.Host.Grid[1].InGrid); Assert.IsTrue(net.Peers[0].Client.Grid.First(e => e.Id == 2).InGrid, "everybody knows who is in there"); Assert.IsFalse(net.Peers[0].Client.Mine.InGrid);
            net.Run(2f); p.Client.Go(false); net.Run(.5f); Assert.Less(p.Head.magnitude, 5f); Assert.IsFalse(p.Client.Mine.InGrid); Assert.AreEqual(0f, net.Host.Find(p.Id).Check.Strikes, .01f, "the host moved them, so it is no teleport hack");
        }

        [Test] public void AHitIsAHitForEverybody()
        {
            var net = Arena(3); net.Loss = 0f; var a = net.Peers[0]; var b = net.Peers[1]; var c = net.Peers[2]; var seen = new List<GridEvent>(); c.Client.Raised += seen.Add; int streaks = 0; c.Client.Fired += (by, s) => { if (by == Id(net, a)) streaks++; };
            for (int i = 0; i < 3; i++) { a.Client.Shoot(At(net, a, b)); net.Run(.3f); } Assert.AreEqual(25, Entry(net, b).Health); Assert.AreEqual(25, b.Client.Mine.Health); Assert.AreEqual(3, streaks); a.Client.Shoot(At(net, a, b)); net.Run(.3f); Assert.IsTrue(b.Client.Mine.Down); Assert.AreEqual(1, c.Client.Grid.First(e => e.Id == Id(net, a)).Score); Assert.AreEqual(1, seen.Count(e => e.Kind == GridEventKind.Down));
            Vector3 fell = b.Head; net.Run(GridRules.DownSeconds + .5f); Assert.IsFalse(b.Client.Mine.Down); Assert.AreEqual(100, b.Client.Mine.Health); Assert.Greater((b.Head - fell).magnitude + 1f, 1f); Assert.IsNull(b.Kicked); net.Run(3f); for (int i = 0; i < 2; i++) { a.Client.Shoot(At(net, a, b, true)); net.Run(.3f); } Assert.AreEqual(2, Entry(net, a).Score, "two in the head");
        }

        [Test] public void LiarsHitNothing()
        {
            var net = Arena(3); var liar = net.Peers[1]; var b = net.Peers[2]; void Full(string why) { net.Run(.25f); Assert.AreEqual(100, Entry(net, b).Health, why); }
            var s = At(net, liar, b); s.Direction = -s.Direction; liar.Client.Shoot(s); Full("shot the other way"); s = At(net, liar, b); s.Direction = (s.Direction + new Vector3(0, .6f, 0)).normalized; liar.Client.Shoot(s); Full("shot well over their head");
            s = At(net, liar, b); s.From = b.Head + Vector3.forward; liar.Client.Shoot(s); Full("claimed to hold the pistol across the arena"); s = At(net, liar, b); s.Direction *= 9f; liar.Client.Shoot(s); Full("a direction that is none");
            net.Host.Clear = (from, to) => false; liar.Client.Shoot(At(net, liar, b)); Full("through a wall"); net.Host.Clear = (from, to) => true; b.Client.Go(false); net.Run(.5f); liar.Client.Shoot(At(net, liar, b)); net.Run(.3f); Assert.AreEqual(100, Entry(net, b).Health, "at somebody who went home"); Assert.IsNull(net.Peers[0].Kicked);
        }

        [Test] public void ARapidFireHackShootsNoFaster()
        {
            var net = Arena(3); net.Loss = 0f; var hack = net.Peers[1]; int seen = 0; net.Peers[2].Client.Fired += (by, s) => seen++; net.Run(1f, _ => { if (hack.Kicked == null) hack.Client.Shoot(At(net, hack, net.Peers[2])); }); net.Run(.3f); Assert.LessOrEqual(seen, 14, "seventy pulls a second are still nine shots");
        }

        [Test] public void MovingTargetsCanBeHitOverASlowConnection()
        {   // the shooter sees the runner a fifth of a second late and aims at what they see
            var net = Arena(2); net.Lag = .09f; net.Loss = .05f; var a = net.Peers[0]; var b = net.Peers[1]; int hits = 0; a.Client.Raised += e => { if (e.Kind == GridEventKind.Hurt) hits++; }; b.Head = a.Head + new Vector3(-3, 0, 6); b.Teleport = true; net.Host.Find(b.Id).Check.ExpectTeleport(); net.Run(.5f); int shots = 0;
            b.Velocity = new Vector3(5, 0, 0); float next = 0f; net.Run(1.2f, now => { if (now < next) return; next = now + .3f; var m = a.Client.MotionOf(net.Host.Find(b.Id).Card.Slot); if (!m.Sample(now, 0f, out var seen)) return; Vector3 from = a.Head + new Vector3(.3f, -.3f, .4f); shots++; a.Client.Shoot(new Shot { From = from, Direction = (seen.Head + Vector3.down * .3f - from).normalized, Victim = Id(net, b) }); }); net.Run(.5f);
            Assert.GreaterOrEqual(shots, 4); Assert.GreaterOrEqual(hits, 3, $"{shots} good shots, {hits} counted: {string.Join("; ", net.Host.Log)}");
        }

        [Test] public void AWholeGameOverABadConnection()
        {
            var net = Arena(5); net.Lag = .12f; net.Jitter = .06f; net.Loss = .12f; int won = 0, fresh = 0; net.Peers[4].Client.Raised += e => { if (e.Kind == GridEventKind.Won) won++; if (e.Kind == GridEventKind.NewGame) fresh++; }; var dice = new System.Random(4); var ready = new float[5]; var loaded = Enumerable.Repeat(GridRules.Magazine, 5).ToArray();
            net.Run(150f, now =>
            {
                if (fresh > 0) return;
                for (int i = 0; i < 5; i++)
                {
                    var p = net.Peers[i]; if (now < ready[i] || p.Client.Mine.Down) continue; ready[i] = now + .25f + (float)dice.NextDouble() * .3f; if (loaded[i] == 0) { p.Client.Reload(); loaded[i] = GridRules.Magazine; ready[i] = now + GridRules.ReloadSeconds; continue; }
                    var prey = net.Peers.Where((q, k) => k != i && !p.Client.Grid.First(e => e.Id == Id(net, q)).Down).OrderBy(_ => dice.Next()).FirstOrDefault(); if (prey == null) continue; loaded[i]--; p.Client.Shoot(At(net, p, prey, dice.Next(5) == 0)); p.Velocity = new Vector3((float)dice.NextDouble() * 4 - 2, 0, (float)dice.NextDouble() * 4 - 2);
                }
            });
            Assert.AreEqual(1, won); Assert.AreEqual(1, fresh); Assert.IsTrue(net.Peers.All(p => p.Kicked == null), "nobody honest is removed: " + string.Join("; ", net.Host.Log)); Assert.IsTrue(net.Peers.All(p => p.Client.Mine.Score == 0));
        }

        [Test] public void OnlyStaffCanBuild() { var net = Crowd(2); net.Run(.3f); int made = 0; net.Peers[1].Client.PropSpawned += (s, k) => made++; net.Peers[0].Client.SpawnProp(1, net.Peers[0].Head); net.Run(.3f); Assert.AreEqual(0, made); Assert.AreEqual(2, net.Host.Count); }

        [Test] public void LooseThingsHaveOneOwner()
        {
            var net = Crowd(3); net.Peers[0].Head = new Vector3(1, 1.2f, .6f); net.Peers[1].Head = new Vector3(1, 1.2f, 1.6f); net.Peers[2].Head = new Vector3(40, 1, 0); var seen = new Dictionary<int, PropState>(); for (int i = 0; i < 3; i++) { int k = i; net.Peers[i].Client.PropChanged += (s, own) => seen[k] = s; } net.Run(.4f);
            net.Peers[2].Client.ClaimProp(7, true); net.Run(.3f); Assert.AreEqual(PropState.Nobody, seen[2].Owner, "too far away"); net.Peers[0].Client.ClaimProp(7, true); net.Run(.3f); Assert.IsTrue(seen.Values.All(s => s.Owner == 0 && s.Held)); net.Peers[1].Client.ClaimProp(7, false); net.Run(.3f); Assert.AreEqual(0, seen[1].Owner, "already held");
            net.Peers[1].Client.MoveProp(new PropState { Id = 7, Position = Vector3.up, Rotation = Quaternion.identity }, true); net.Run(.3f); Assert.AreEqual(0, net.Host.Props[7].Owner); net.Peers[0].Client.MoveProp(new PropState { Id = 7, Held = false, Position = new Vector3(1, 1.5f, 1), Velocity = new Vector3(0, 3, 6), Rotation = Quaternion.identity }, true); net.Run(.3f); Assert.IsFalse(seen[1].Held); Assert.AreEqual(6f, seen[1].Velocity.z, .01f);
            net.Peers[1].Client.ClaimProp(7, false); net.Run(.3f); Assert.AreEqual(1, seen[0].Owner); var late = net.Join("LATE"); PropState got = default; late.Client.PropChanged += (s, own) => got = s; net.Run(.3f); Assert.AreEqual(1, got.Owner, "late joiners are told"); net.Host.Drop(net.Peers[1].Id); net.Run(.3f); Assert.AreEqual(PropState.Nobody, seen[0].Owner);
        }

        [Test] public void BadNamesAreReplacedNotRefused() { var net = new Net(); net.Join("HOST"); net.Join("X", t => t.Name = "<b>\u0001!!"); net.Run(.2f); string n = net.Peers[0].Client.Cards[1].Name; Assert.IsTrue(n.All(char.IsLetterOrDigit), n); Assert.Greater(n.Length, 0); }

        [Test] public void OldVersionsAreToldToUpdate() { var net = new Net(); net.Join("HOST"); Assert.IsNull(net.Join("OLD", t => t.Version = 1)); Assert.AreEqual("UPDATE YOUR GAME TO JOIN", net.Refusal); }
        [Test] public void DesktopStaysOutOfHeadsetRooms() { var net = new Net(new RoomRules { RoomId = "r1", AllowDesktop = false }); net.Join("HOST"); Assert.IsNull(net.Join("DESK", t => t.Desktop = true)); Assert.AreEqual("HEADSETS ONLY IN THIS ROOM", net.Refusal); }
    }
}
