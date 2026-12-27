using System;
using System.Collections.Generic;
using System.Linq;
using Larpilla.Fishing;
using Larpilla.Room;
using NUnit.Framework;
using UnityEngine;

namespace Larpilla.Tests
{
    /// <summary>Fishing with friends, over the same laggy simulated line as the other room tests.</summary>
    [Parallelizable(ParallelScope.None)]
    public sealed class LakeRoomTests
    {
        static readonly Vector3 Lake = new Vector3(-260f, 1f, 0f);
        [OneTimeSetUp] public void Borrow() => FishBook.Shipped = AnglingTests.Book(); [OneTimeTearDown] public void Return() => FishBook.Shipped = null;

        sealed class Person
        {
            public RoomTests.Net.Peer Peer; public readonly List<BiteKind> Bites = new List<BiteKind>(); public (int fish, int grams, int seed)? Hook; public readonly List<(string who, FishTag tag, ushort id)> Caught = new List<(string, FishTag, ushort)>(); public readonly Dictionary<ushort, FishTag> Fish = new Dictionary<ushort, FishTag>(); public readonly List<(string who, RodState rod)> Rods = new List<(string, RodState)>(); public int Places, Moves; public RoomClient C => Peer.Client;
            public Person(RoomTests.Net.Peer p) { Peer = p; C.Bitten += b => Bites.Add(b); C.Hooked += (f, g, s) => Hook = (f, g, s); C.Caught += (c, t, id) => Caught.Add((c.Name, t, id)); C.FishSpawned += (s, t) => Fish[s.Id] = t; C.PropRemoved += id => Fish.Remove(id); C.RodSeen += (c, r) => Rods.Add((c.Name, r)); C.Placed += (a, b) => Places++; C.Moved += _ => Moves++; }
        }
        static (RoomTests.Net net, Person[] all) AtTheLake(int n)
        {
            var world = RoomTests.Net.World(); world.maps = world.maps.Append(new WorldFacts.Map { name = "Lake", min = new Vector3(-330, -20, -60), max = new Vector3(-200, 40, 60), yaw = 0f, spawns = new[] { Lake, Lake + Vector3.right * 2f, Lake + Vector3.left * 2f, Lake + Vector3.back * 2f } }).ToArray(); var net = new RoomTests.Net(null, world); int side = 40; var all = Enumerable.Repeat((byte)Water.Deep, side * side).ToArray();
            net.Host.Waters = new WaterMap(new[] { new WaterMap.Pool { map = "Lake", level = 0f, top = 1.5f, bottom = -8f, x = -280f, z = 4f, cell = 1f, nx = side, nz = side, place = Convert.ToBase64String(all), depth = Convert.ToBase64String(all.Select(_ => (byte)80).ToArray()) } }); net.Host.Clock = () => 60f;
            var people = Enumerable.Range(0, n).Select(i => new Person(net.Join("APE" + i))).ToArray(); net.Run(0.5f); foreach (var p in people) p.C.Go(Places.Lake); net.Run(0.6f); return (net, people);
        }
        static bool Until(RoomTests.Net net, Func<bool> done, float seconds) { for (float t = 0f; t < seconds; t += 0.1f) { if (done()) return true; net.Run(0.1f); } return done(); }

        [Test] public void EverybodySeesWhereEverybodyIs()
        {
            var (net, p) = AtTheLake(3); foreach (var x in p) { Assert.AreEqual(1, x.Places); Assert.Less((x.Peer.Head - Lake).magnitude, 4f); Assert.AreEqual(3, x.C.InPlace(Places.Lake)); Assert.AreEqual(0, x.C.InPlace(Places.Home)); }
            net.Run(0.6f); p[0].C.Go(Places.Home); net.Run(0.5f); foreach (var x in p) { Assert.AreEqual(2, x.C.InPlace(Places.Lake)); Assert.AreEqual(1, x.C.InPlace(Places.Home)); } p[1].C.Go(Places.Grid); net.Run(0.5f); Assert.IsTrue(net.Host.Grid.TryGet(net.Host.Find(p[1].Peer.Id).Card.Id, out var e) && e.InGrid); Assert.AreEqual(1, p[2].C.InPlace(Places.Grid));
            net.Run(1f); p[1].C.Go(Places.Lake); net.Run(0.6f); Assert.IsFalse(net.Host.Grid.TryGet(net.Host.Find(p[1].Peer.Id).Card.Id, out e) && e.InGrid); Assert.Less((p[1].Peer.Head - Lake).magnitude, 4f, "straight from the Grid to the lake"); net.Run(1f); p[1].C.Go(Places.Plaza); net.Run(0.5f); Assert.Less((p[1].Peer.Head - Lake).magnitude, 4f, "nobody goes to a map that is not in the game"); foreach (var x in p) Assert.IsNull(x.Peer.Kicked);
            var late = net.Join("LATE"); net.Run(0.4f); Assert.AreEqual(2, late.Client.InPlace(Places.Lake), "somebody who comes later knows too");
        }

        [Test] public void AWholeCatchFromCastToBox()
        {
            var (net, p) = AtTheLake(3); var a = p[0]; a.C.Cast(Lake + new Vector3(0f, -1f, 10f), Gear.FirstRod, Bait.Worm); Assert.IsTrue(Until(net, () => a.Bites.Contains(BiteKind.Bite), Angling.SlowestBite)); Assert.AreEqual(0, p[1].Bites.Count); a.C.Strike(); Assert.IsTrue(Until(net, () => a.Hook != null, 1f)); Assert.IsNull(p[1].Hook);
            a.C.Land(a.Peer.Head + Vector3.up); net.Run(0.3f); Assert.AreEqual(0, a.Caught.Count, "far too quick"); Assert.IsTrue(Until(net, () => { a.C.Land(a.Peer.Head + Vector3.up); return a.Caught.Count > 0; }, 14f));
            foreach (var x in p) { net.Run(0.2f); Assert.AreEqual(1, x.Caught.Count); Assert.AreEqual("APE0", x.Caught[0].who); Assert.AreEqual(a.Hook.Value.fish, x.Caught[0].tag.Species); Assert.AreEqual(a.Hook.Value.grams, x.Caught[0].tag.Grams); Assert.IsTrue(x.Fish.ContainsKey(x.Caught[0].id)); }
            ushort id = a.Caught[0].id; p[2].C.FishGone(id); net.Run(0.4f); Assert.IsTrue(a.Fish.ContainsKey(id), "somebody else cannot make your fish disappear"); var late = new Person(net.Join("LATE")); net.Run(0.4f); a.C.FishGone(id); net.Run(0.4f); foreach (var x in p) Assert.IsFalse(x.Fish.ContainsKey(id));
            for (int i = 0; i < 40; i++) a.C.Land(a.Peer.Head); net.Run(0.5f); Assert.AreEqual(1, a.Caught.Count, "one fight, one fish");
        }

        [Test] public void CheatsGetNothing()
        {
            var (net, p) = AtTheLake(2); var a = p[0]; a.C.Land(a.Peer.Head); a.C.Strike(); net.Run(0.4f); Assert.AreEqual(0, a.Caught.Count); a.C.Cast(Lake + new Vector3(0f, -1f, -10f), 1, Bait.Worm); net.Run(24f); Assert.AreEqual(0, a.Bites.Count, "a cast onto dry land"); a.C.Cast(new Vector3(500f, 0f, 500f), 1, Bait.Worm); net.Run(1f); Assert.AreEqual(0, a.Bites.Count);
            var s = FishBook.Shipped.All[0]; a.C.FishOut(new FishTag { Species = 9999, Grams = 5, Key = "x" }, a.Peer.Head); a.C.FishOut(new FishTag { Species = (ushort)s.id, Grams = s.MostGrams * 50, Key = "y" }, a.Peer.Head); net.Run(0.4f); Assert.AreEqual(0, p[1].Fish.Count); Assert.IsNull(p[1].Peer.Kicked);
        }

        [Test] public void FishFromTheBoxAreSeenByAllAndNeverPileUp()
        {
            var (net, p) = AtTheLake(2); var s = FishBook.Shipped.All[0]; for (int i = 0; i < 14; i++) { p[0].C.FishOut(new FishTag { Species = (ushort)s.id, Grams = s.LeastGrams, Key = "k" + i }, p[0].Peer.Head); net.Run(0.2f); } Assert.LessOrEqual(p[1].Fish.Count, 6); Assert.Greater(p[1].Fish.Count, 2); Assert.IsTrue(p[1].Fish.Values.Any(f => f.Key == "k13"), "the newest one is always there"); p[0].C.FishOut(new FishTag { Species = (ushort)s.id, Grams = s.LeastGrams, Key = "k13" }, p[0].Peer.Head); net.Run(0.3f); Assert.AreEqual(1, p[1].Fish.Values.Count(f => f.Key == "k13"), "the same fish is never there twice");
            var late = new Person(net.Join("LATE")); net.Run(0.5f); Assert.AreEqual(p[1].Fish.Count, late.Fish.Count); net.Host.Drop(p[0].Peer.Id); net.Run(0.4f); Assert.AreEqual(0, p[1].Fish.Count, "they leave with their angler");
        }

        [Test] public void RodsAreShownToThoseWhoAreNear()
        {
            var (net, p) = AtTheLake(3); net.Run(0.6f); p[2].C.Go(Places.Home); net.Run(1.2f); for (int i = 0; i < 10; i++) { p[0].C.ShowRod(new RodState { Out = true, LineOut = true, Rod = 3, Reel = 31, Bobber = 52, Float = Lake + new Vector3(0, -1, 12), Tension = 0.5f, Hooked = true, Fish = 4, Grams = 1234 }); net.Run(0.12f); }
            Assert.Greater(p[1].Rods.Count, 6); Assert.AreEqual(0, p[2].Rods.Count); var r = p[1].Rods.Last().rod; Assert.IsTrue(r.Out && r.LineOut && r.Hooked && !r.Left); Assert.AreEqual((3, 31, 52, 4, 1234), ((int)r.Rod, (int)r.Reel, (int)r.Bobber, (int)r.Fish, r.Grams)); Assert.AreEqual(0.5f, r.Tension, 0.01f); p[0].C.ShowRod(default); net.Run(0.3f); Assert.IsFalse(p[1].Rods.Last().rod.Out);
        }
    }
}
