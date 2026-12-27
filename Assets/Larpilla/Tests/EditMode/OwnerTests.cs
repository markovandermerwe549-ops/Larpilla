using System;
using System.Linq;
using Larpilla.Moderation;
using Larpilla.Room;
using NUnit.Framework;
using UnityEngine;
using Net = Larpilla.Tests.RoomTests.Net;

namespace Larpilla.Tests
{
    /// <summary>The owner can do everything, nobody can pretend to be the owner, and what the owner decides goes with people from room to room.</summary>
    [Parallelizable(ParallelScope.Self | ParallelScope.Children)]
    public class OwnerTests
    {
        static byte[] Seed(string of) { using (var h = System.Security.Cryptography.SHA256.Create()) return h.ComputeHash(System.Text.Encoding.UTF8.GetBytes(of)); }
        static readonly byte[] Crown = Seed("the owner's secret"), CrownKey = Ed25519.PublicKey(Crown);

        /// <summary>One person's game: their key, what they have heard, and their own newest decree.</summary>
        sealed class Person
        {
            public readonly string Name; public readonly byte[] Secret, Key; public readonly DecreeBook Book = new DecreeBook(CrownKey); public byte[] Crown = Array.Empty<byte>(); public string Id => Decree.IdOf(Key);
            public Person(string name, string secret = null) { Name = name; Secret = Seed(secret ?? name); Key = Ed25519.PublicKey(Secret); }
            public Net.Peer Enter(Net net, Action<Net.Peer> edit = null, Func<string, (byte[], byte[])> lie = null)
            {
                var mine = Book.Find(Id); var p = net.Join(Name, t => { t.Key = Key; t.Decree = mine?.Raw ?? Array.Empty<byte>(); }, null, c => lie != null ? lie(c) : (Ed25519.Sign(Decree.Claim("PLAYER", c), Secret), Crown.Length > 0 ? Ed25519.Sign(Decree.Claim("OWNER", c), Crown) : Array.Empty<byte>())); if (p == null) return null;
                p.Client.Seal = m => Ed25519.Sign(m, Secret); p.Client.Decreed += raw => { Book.Offer(raw); Book.Work(9); }; p.Client.Welcomed += () => p.Client.SendDecrees(Book.ToSpread(net.Unix, 40)); edit?.Invoke(p); return p;
            }
        }
        static Net Room(Person host = null) => new Net(new RoomRules { RoomId = "r", Private = true, Code = "TEST", OwnerKey = CrownKey, Book = (host ?? new Person("nobody")).Book });
        static Person TheOwner() => new Person("POPVR123567") { Crown = Crown };
        static Decree About(Person p, Rank rank, uint at, uint until = 0, string label = "", byte r = 0, byte g = 0, byte b = 0) => new Decree { Subject = p.Id, Name = p.Name, Issued = at, BannedUntil = until, Rank = rank, Label = label, R = r, G = g, B = b }.Sign(Crown);
        static PlayerCard Seen(Net net, int by, Person who) => net.Peers[by].Client.Cards.FirstOrDefault(c => c != null && c.Key == who.Id);

        [Test] public void TheOwnerIsKnownEverywhereAndNobodyElseCanBe()
        {
            Person host = new Person("HOST"), owner = TheOwner(), liar = new Person("POPVR123567", "somebody else entirely"); var net = Room(host); host.Enter(net); owner.Enter(net); liar.Enter(net, null, c => (Ed25519.Sign(Decree.Claim("PLAYER", c), liar.Secret), Ed25519.Sign(Decree.Claim("OWNER", c), liar.Secret))); net.Run(.6f);
            var o = Seen(net, 0, owner); Assert.AreEqual(Rank.Owner, o.Rank); Assert.AreEqual("OWNER", o.Label); Assert.AreEqual("POPVR123567", o.Name); var l = Seen(net, 0, liar); Assert.IsNotNull(l, "the liar plays along, as a nobody"); Assert.AreEqual(Rank.None, l.Rank); StringAssert.DoesNotContain("POPVR", l.Name); Assert.AreEqual(PlayerRights.None, l.Rights);
        }

        [Test] public void LookalikeNamesAreTakenAway() { var f = new NameFilter(Array.Empty<byte>()); foreach (string n in new[] { "POPVR123567", "P0PVR123567", "POPVR", "POP_VR", "XPOPVR", "P0P-VR-1", "POPUR" }) { Assert.AreEqual(NameProblem.Reserved, f.Check(n, false), n); Assert.AreEqual(NameProblem.None, f.Check(n, true), n); } foreach (string n in new[] { "POPCORN", "VRPOP", "MONKEY123", "PAPA", "POPPY" }) Assert.AreEqual(NameProblem.None, f.Check(n, false), n); }

        [Test] public void NobodyGetsInWithoutProvingTheirKey()
        {
            Person host = new Person("HOST"), a = new Person("THIEF"), b = new Person("SILENT"); var net = Room(host); host.Enter(net); net.Run(.3f); a.Enter(net, null, c => (Ed25519.Sign(Decree.Claim("PLAYER", c), b.Secret), Array.Empty<byte>())); net.Run(.5f); Assert.AreEqual("COULD NOT CHECK WHO YOU ARE", net.Refusal); b.Enter(net, null, c => (Array.Empty<byte>(), Array.Empty<byte>())); net.Run(.5f); Assert.AreEqual("COULD NOT CHECK WHO YOU ARE", net.Refusal); Assert.AreEqual(1, net.Host.Count);
        }

        [Test] public void RolesShowForEverybodyAndComeAlongToTheNextRoom()
        {
            Person host = new Person("HOST"), owner = TheOwner(), ann = new Person("ANN"), bob = new Person("BOB"); var net = Room(host); host.Enter(net); var boss = owner.Enter(net); ann.Enter(net); bob.Enter(net); net.Run(.6f);
            boss.Client.SendDecrees(new[] { About(ann, Rank.Admin, 100), About(bob, Rank.Custom, 100, 0, "BANANA KING", 250, 220, 10) }); net.Run(.5f);
            for (int v = 0; v < 4; v++) { Assert.AreEqual(Rank.Admin, Seen(net, v, ann).Rank); Assert.AreEqual("ADMIN", Seen(net, v, ann).Label); var c = Seen(net, v, bob); Assert.AreEqual("BANANA KING", c.Label); Assert.AreEqual((250, 220, 10), ((int)c.TagR, (int)c.TagG, (int)c.TagB)); Assert.AreEqual(PlayerRights.None, c.Rights, "a custom role is only for show"); }
            var other = Room(new Person("STRANGER")); new Person("STRANGER").Enter(other); ann.Enter(other); bob.Enter(other); other.Run(.6f); Assert.AreEqual(Rank.Admin, Seen(other, 0, ann).Rank, "no owner in sight, and still an admin"); Assert.AreEqual("BANANA KING", Seen(other, 0, bob).Label);
            boss.Client.SendDecrees(new[] { About(ann, Rank.None, 200) }); net.Run(.5f); Assert.AreEqual(Rank.None, Seen(net, 0, ann).Rank); Assert.AreEqual("", Seen(net, 0, ann).Label); boss.Client.SendDecrees(new[] { About(ann, Rank.CoOwner, 150) }); net.Run(.5f); Assert.AreEqual(Rank.None, Seen(net, 0, ann).Rank, "old news changes nothing");
        }

        [Test] public void ABanCatchesThemInRoomsTheOwnerNeverSees()
        {
            Person host = new Person("HOST"), owner = TheOwner(), bad = new Person("BAD"), witness = new Person("WITNESS"), far = new Person("FAR"); var net = Room(host); host.Enter(net); var boss = owner.Enter(net); var b = bad.Enter(net); witness.Enter(net); net.Run(.6f); Assert.AreEqual(4, net.Host.Count);
            boss.Client.SendDecrees(new[] { About(bad, Rank.None, 100, Decree.Forever) }); net.Run(.5f); Assert.AreEqual("BANNED FROM LARPILLA", b.Kicked); Assert.AreEqual(3, net.Host.Count); bad.Enter(net); net.Run(.5f); Assert.AreEqual("BANNED FROM LARPILLA", net.Refusal);
            var other = Room(far); far.Enter(other); other.Run(.3f); Assert.IsNull(far.Book.Find(bad.Id)); witness.Enter(other); other.Run(.8f); far.Book.Work(9); Assert.IsNotNull(far.Book.Find(bad.Id), "somebody who was there told them"); bad.Enter(other); other.Run(.5f); Assert.AreEqual("BANNED FROM LARPILLA", other.Refusal); Assert.AreEqual(2, other.Host.Count);
            boss.Client.SendDecrees(new[] { About(bad, Rank.None, 300) }); net.Run(.5f); Assert.IsNotNull(bad.Enter(net)); net.Run(.6f); Assert.AreEqual(4, net.Host.Count, "forgiven");
        }

        [Test] public void ATimeOutEndsByItself() { Person host = new Person("HOST"), bad = new Person("BAD"); var net = Room(host); host.Enter(net); host.Book.Take(About(bad, Rank.None, 5, (uint)net.Unix + 3 * 86400).Raw, out _); bad.Enter(net); net.Run(.5f); Assert.AreEqual("BANNED FOR 3 DAYS", net.Refusal); host.Book.Take(About(bad, Rank.None, 6, (uint)net.Unix - 5).Raw, out _); bad.Enter(net); net.Run(.6f); Assert.AreEqual(2, net.Host.Count); }

        [Test] public void DecreesCannotBeForgedBorrowedOrChanged()
        {
            Person host = new Person("HOST"), a = new Person("CHEAT"), b = new Person("MOD"); var net = Room(host); host.Enter(net); var real = About(b, Rank.Moderator, 50); var fake = new Decree { Subject = a.Id, Name = "CHEAT", Issued = 60, Rank = Rank.Admin }.Sign(a.Secret); var bent = real.Raw.ToArray(); bent[bent.Length - 70] ^= 1;
            foreach (var raw in new[] { real.Raw, fake.Raw, bent }) { var p = net.Join("CHEAT", t => { t.Key = a.Key; t.Decree = raw; }, null, c => (Ed25519.Sign(Decree.Claim("PLAYER", c), a.Secret), Array.Empty<byte>())); net.Run(.6f); Assert.AreEqual(Rank.None, Seen(net, 0, a).Rank); net.Host.Drop(p.Id); net.Run(.2f); }
            Assert.IsFalse(Decree.TryRead(new Decree { Subject = a.Id, Issued = 1, Rank = Rank.Owner }.Sign(Crown).Raw, out _), "not even the owner can make another owner");
        }

        [Test] public void HigherRanksActOnLowerOnesOnly()
        {
            Person host = new Person("HOST"), owner = TheOwner(), co = new Person("CO"), mod = new Person("MOD"), plain = new Person("PLAIN"), tester = new Person("TEST"); co.Book.Take(About(co, Rank.CoOwner, 9).Raw, out _); mod.Book.Take(About(mod, Rank.Moderator, 9).Raw, out _); tester.Book.Take(About(tester, Rank.Tester, 9).Raw, out _);
            var net = Room(host); var h = host.Enter(net); owner.Enter(net); var c = co.Enter(net); var m = mod.Enter(net); var p = plain.Enter(net); var t = tester.Enter(net); net.Run(.8f); int Slot(Person x) => Seen(net, 0, x).Slot; Assert.AreEqual(6, net.Host.Count);
            h.Client.Remove(Slot(owner)); h.Client.Remove(Slot(mod)); m.Client.Remove(Slot(co)); m.Client.Remove(Slot(owner)); c.Client.Remove(Slot(owner)); net.Run(.5f); Assert.AreEqual(6, net.Host.Count, "nobody touches the ones above them, not even the host");
            m.Client.Silence(Slot(plain)); net.Run(.4f); Assert.IsTrue(Seen(net, 0, plain).Silenced); m.Client.Silence(Slot(plain)); net.Run(.4f); Assert.IsFalse(Seen(net, 0, plain).Silenced);
            m.Client.Remove(Slot(tester)); net.Run(.4f); Assert.AreEqual("REMOVED BY THE MOD", t.Kicked); c.Client.Remove(Slot(mod)); net.Run(.4f); Assert.AreEqual("REMOVED BY THE CO-OWNER", m.Kicked); tester.Enter(net); net.Run(.5f); Assert.AreEqual("YOU WERE REMOVED FROM THIS ROOM", net.Refusal);
            p.Client.Remove(Slot(co)); net.Run(.4f); Assert.AreEqual(4, net.Host.Count); StringAssert.Contains("moderator powers", string.Join("\n", net.Host.Log));
        }

        [Test] public void AnOrderSomebodyElseSignedIsRefused()
        {
            Person host = new Person("HOST"), mod = new Person("MOD"), plain = new Person("PLAIN"); mod.Book.Take(About(mod, Rank.Moderator, 9).Raw, out _); var net = Room(host); host.Enter(net); var m = mod.Enter(net); plain.Enter(net); net.Run(.6f); m.Client.Seal = x => Ed25519.Sign(x, plain.Secret); m.Client.Remove(Seen(net, 0, plain).Slot); net.Run(.4f); Assert.AreEqual(3, net.Host.Count); StringAssert.Contains("not theirs", string.Join("\n", net.Host.Log));
        }

        [Test] public void OnlyTheOwnersOwnDecreesCountAtOnceAndFakesAreCaught() { Person host = new Person("HOST"), a = new Person("CHEAT"), b = new Person("VICTIM"); var net = Room(host); host.Enter(net); var p = a.Enter(net); b.Enter(net); net.Run(.6f); p.Client.SendDecrees(new[] { new Decree { Subject = b.Id, Issued = 99, BannedUntil = Decree.Forever }.Sign(a.Secret) }); net.Run(.4f); Assert.AreEqual(1, host.Book.Work(5), "one fake"); net.Run(.3f); Assert.AreEqual(3, net.Host.Count); }

        [Test] public void AStolenAccountNameDoesNotThrowItsOwnerOut() { Person host = new Person("HOST"), a = new Person("ANN"), b = new Person("BOB"); var net = Room(host); host.Enter(net); var p = a.Enter(net); net.Run(.4f); net.Join("BOB", t => { t.Key = b.Key; t.AccountId = "acc-ANN"; }, null, c => (Ed25519.Sign(Decree.Claim("PLAYER", c), b.Secret), Array.Empty<byte>())); net.Run(.6f); Assert.IsNull(p.Kicked); Assert.AreEqual(3, net.Host.Count); }

        [Test] public void TheOwnerCodeOpensTheLockAndNothingElseDoes()
        {
            // made with Tools/make_owner_code.py's own steps: PBKDF2-HMAC-SHA256, 1000 rounds, salt "larpilla"
            var code = new System.Security.Cryptography.Rfc2898DeriveBytes("ABCDEFGH23456789", System.Text.Encoding.ASCII.GetBytes("larpilla"), 1000, System.Security.Cryptography.HashAlgorithmName.SHA256).GetBytes(32); string text = Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes("larpilla")) + "\n1000\n" + Convert.ToBase64String(Ed25519.PublicKey(code)) + "\n";
            Assert.IsTrue(Passport.Lock.TryRead(text, out var l)); CollectionAssert.AreEqual(code, l.Open("abcd-efgh-2345-6789")); Assert.IsNull(l.Open("ABCDEFGH23456788")); Assert.IsNull(l.Open("")); Assert.IsNull(l.Open(null)); Assert.IsFalse(Passport.Lock.TryRead("", out _)); Assert.IsFalse(Passport.Lock.TryRead("a\nb\nc", out _));
        }

        [Test] public void AnOwnerWhoTypesTheCodeLaterIsRecognisedOnTheSpot()
        {
            Person host = new Person("HOST"), late = new Person("POPVR123567"); var net = Room(host); host.Enter(net); var p = late.Enter(net); net.Run(.5f); Assert.AreEqual(Rank.None, Seen(net, 0, late).Rank); StringAssert.DoesNotContain("POPVR", Seen(net, 0, late).Name);
            p.Client.Answer(Array.Empty<byte>(), Array.Empty<byte>(), Ed25519.Sign(Decree.Claim("OWNER", p.Client.Challenge), late.Secret)); net.Run(.3f); Assert.AreEqual(Rank.None, Seen(net, 0, late).Rank); p.Client.Answer(Array.Empty<byte>(), Array.Empty<byte>(), Ed25519.Sign(Decree.Claim("OWNER", p.Client.Challenge), Crown)); net.Run(.3f); Assert.AreEqual(Rank.Owner, Seen(net, 0, late).Rank); Assert.AreEqual("POPVR123567", Seen(net, 0, late).Name);
        }

        [Test] public void TheBookSurvivesSavingAndDropsNonsense() { var book = new DecreeBook(CrownKey); var people = Enumerable.Range(0, 5).Select(i => new Person("P" + i)).ToArray(); foreach (var p in people) book.Take(About(p, Rank.Tester, 10).Raw, out _); var again = new DecreeBook(CrownKey); again.Load(book.Save()); Assert.AreEqual(0, again.Work(99)); Assert.AreEqual(5, again.Everything.Length); var junk = book.Save(); junk[junk.Length - 3] ^= 8; var third = new DecreeBook(CrownKey); third.Load(junk); Assert.AreEqual(1, third.Work(99)); Assert.AreEqual(4, third.Everything.Length); third.Load(new byte[] { 200, 1, 3 }); third.Load(null); }

        [Test] public void AHostWhoIsBannedHearsIt() { Person host = new Person("HOST"), owner = TheOwner(); var net = Room(host); host.Enter(net); var boss = owner.Enter(net); Decree heard = null; net.Host.HostBanned += d => heard = d; net.Run(.5f); boss.Client.SendDecrees(new[] { About(host, Rank.None, 40, Decree.Forever) }); net.Run(.4f); Assert.IsNotNull(heard); Assert.AreEqual("BANNED FROM LARPILLA", RoomHost.Banned(heard, net.Unix)); }
    }
}
