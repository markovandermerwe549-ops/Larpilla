using System;
using Larpilla.Computer;
using Larpilla.Moderation;
using NUnit.Framework;

namespace Larpilla.Tests
{
    public class TerminalTests
    {
        sealed class Fake : ITerminalHost
        {
            public string PlayerName { get; set; } = "MONKEY1"; public bool Online { get; set; } = true; public bool InRoom { get; set; } public bool RoomIsPrivate { get; set; } public bool IsBusy { get; set; } public string RoomCode { get; set; } = ""; public int PlayerCount => 3; public int MaxPlayers => 16; public string ConnectionStatus => "ONLINE"; public string Log = "";
            public NameProblem TrySetName(string n) { var p = string.IsNullOrEmpty(n) ? NameProblem.Empty : n == "BADNAME" ? NameProblem.NotAllowed : n == "POPVR" && !Owner ? NameProblem.Reserved : NameProblem.None; if (p == NameProblem.None) PlayerName = n; return p; }
            public bool Owner; public void Claim(string code, System.Action<bool> done) { Owner = code == "ABCD2345EFGH6789"; done(Owner); }
            public void JoinPrivate(string c) { Log += "join " + c + ";"; InRoom = RoomIsPrivate = true; RoomCode = c; } public void JoinPublic() { Log += "public;"; InRoom = true; RoomIsPrivate = false; RoomCode = ""; }
        }
        static (Terminal t, Fake f) New() { var f = new Fake(); return (new Terminal(f), f); }
        static void Type(Terminal t, string s) { foreach (char c in s) t.Press(TerminalKey.Character, c); }

        [Test] public void NamesAreTypedCheckedAndSet()
        {
            var (t, f) = New(); Assert.AreEqual("MONKEY1", t.NameLine); Type(t, "cooll"); t.Press(TerminalKey.Delete); Type(t, "_ape!"); Assert.AreEqual("COOL_APE", t.NameLine); t.Press(TerminalKey.Enter); Assert.AreEqual("COOL_APE", f.PlayerName); Assert.AreEqual("", t.Typed); StringAssert.Contains("COOL_APE", t.HelpLine);
            Type(t, "badname"); t.Press(TerminalKey.Enter); Assert.AreEqual("COOL_APE", f.PlayerName); Assert.AreEqual("BADNAME", t.Typed, "so it can be corrected"); Assert.AreEqual(NameFilter.Explain(NameProblem.NotAllowed), t.HelpLine);
        }
        [Test] public void TheOwnersNameNeedsTheOwnerCode()
        {
            var (t, f) = New(); Type(t, "popvr"); t.Press(TerminalKey.Enter); Assert.AreEqual(TerminalField.Owner, t.Field); StringAssert.Contains("OWNER CODE", t.HelpLine); Assert.AreEqual("MONKEY1", f.PlayerName); Type(t, "abc"); Assert.AreEqual("**C", t.NameLine, "the last letter shows, the rest is nobody's business"); t.Press(TerminalKey.Enter); StringAssert.Contains("10", t.HelpLine);
            for (int i = 0; i < 3; i++) t.Press(TerminalKey.Delete); Type(t, "WRONGWRONGWRONG1"); t.Press(TerminalKey.Enter); StringAssert.Contains("NO OWNER CODE", t.HelpLine); Assert.AreEqual("MONKEY1", f.PlayerName);
            Type(t, "SHORTCODE2"); t.Press(TerminalKey.Enter); StringAssert.Contains("NO OWNER CODE", t.HelpLine, "ten letters are enough to be asked"); Type(t, "abcd-2345-efgh-6789-xx"); Assert.AreEqual(16, t.Typed.Length); t.Press(TerminalKey.Enter); Assert.AreEqual("POPVR", f.PlayerName); StringAssert.Contains("BOSS", t.HelpLine); Assert.AreEqual(TerminalField.Name, t.Field); Assert.AreEqual("POPVR", t.NameLine);
        }
        [Test] public void AnybodyElseJustPicksAnotherName() { var (t, f) = New(); t.AskOwner("POPVR"); t.Press(TerminalKey.Name); Assert.AreEqual(TerminalField.Name, t.Field); Type(t, "KIWI"); t.Press(TerminalKey.Enter); Assert.AreEqual("KIWI", f.PlayerName); t.AskOwner("POPVR"); t.Press(TerminalKey.Code); Type(t, "ROOM7"); Assert.AreEqual("ROOM7", t.CodeLine); }
        [Test] public void NamesNeverGrowTooLong() { var (t, _) = New(); Type(t, new string('A', 40)); Assert.AreEqual(NameFilter.MaxLength, t.Typed.Length); }

        [Test] public void ACodeOpensOrJoinsThatRoom()
        {
            var (t, f) = New(); t.Press(TerminalKey.Code); Type(t, "ab"); t.Press(TerminalKey.Enter); Assert.AreEqual("", f.Log, "too short"); Type(t, "c-d_1 "); Assert.AreEqual("ABCD1", t.CodeLine); t.Press(TerminalKey.Enter); Assert.AreEqual("join ABCD1;", f.Log); Assert.AreEqual("ABCD1", t.CodeLine, "the room you are in"); StringAssert.Contains("3 OF 16", t.StatusLine);
            Type(t, "ABCD1"); t.Press(TerminalKey.Enter); Assert.AreEqual("join ABCD1;", f.Log, "already there");
        }
        [Test] public void NoCodeMeansAPublicRoom() { var (t, f) = New(); t.Press(TerminalKey.Code); t.Press(TerminalKey.Enter); Assert.AreEqual("public;", f.Log); Assert.AreEqual("PUBLIC", t.CodeLine); t.Press(TerminalKey.Enter); Assert.AreEqual("public;", f.Log, "it does not leave the room it is in"); }
        [Test] public void NothingHappensOfflineAndACodeNeverWaits() { var (t, f) = New(); t.Press(TerminalKey.Code); Type(t, "HELLO"); f.Online = false; t.Press(TerminalKey.Enter); Assert.AreEqual("", f.Log); Assert.AreEqual("HELLO", t.Typed, "nothing is lost"); f.Online = true; f.IsBusy = true; t.Press(TerminalKey.Enter); Assert.AreEqual("join HELLO;", f.Log, "a friend's code beats whatever the game is busy with"); }
        [Test] public void AskingForAPublicRoomTwiceDoesNotStartOver() { var (t, f) = New(); f.IsBusy = true; t.Press(TerminalKey.Code); t.Press(TerminalKey.Enter); Assert.AreEqual("", f.Log); }
        [Test] public void SwitchingFieldsStartsClean() { var (t, _) = New(); Type(t, "HALF"); t.Press(TerminalKey.Code); Assert.AreEqual("", t.Typed); Assert.AreEqual("MONKEY1", t.NameLine); }
        [Test] public void RandomKeysNeverBreakIt() { var (t, _) = New(); var r = new Random(1); for (int i = 0; i < 20000; i++) { t.Press((TerminalKey)r.Next(5), (char)r.Next(32, 127)); Assert.LessOrEqual(t.NameLine.Length, NameFilter.MaxLength); Assert.LessOrEqual(t.CodeLine.Length, RoomCode.MaxLength); Assert.IsNotEmpty(t.HelpLine); Assert.LessOrEqual(t.HelpLine.Length, 48); } }

        [Test] public void OldProfilesKeepTheirColour() { var p = UnityEngine.JsonUtility.FromJson<PlayerProfile>("{\"version\":1,\"furR\":9,\"furG\":0,\"furB\":3}"); PlayerProfile.Upgrade(p); Assert.AreEqual((255, 0, 85), (p.furR, p.furG, p.furB)); PlayerProfile.Upgrade(p); Assert.AreEqual(255, p.furR, "only once"); }
    }
}
