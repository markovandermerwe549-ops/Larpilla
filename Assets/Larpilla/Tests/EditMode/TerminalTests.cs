using System;
using System.Collections.Generic;
using System.Linq;
using Larpilla.Computer;
using Larpilla.GameModes;
using Larpilla.Moderation;
using NUnit.Framework;

namespace Larpilla.Tests
{
    public class TerminalTests
    {
        sealed class Fake : ITerminalHost
        {
            public string PlayerName { get; set; } = "APE"; public NameProblem TrySetName(string n) { var p = string.IsNullOrEmpty(n) ? NameProblem.Empty : n == "BADNAME" ? NameProblem.NotAllowed : NameProblem.None; if (p == NameProblem.None) PlayerName = n; return p; }
            public (int r, int g, int b) Fur { get; set; } = (1, 6, 6); public bool InRoom { get; set; } public bool RoomIsPrivate { get; set; } public bool IsBusy { get; set; } public bool IsRoomHost { get; set; } = true; public string RoomCode { get; set; } = ""; public int PlayerCount => 3; public int MaxPlayers => 16; public string ConnectionStatus => "CONNECTED"; public string Log = "";
            public void JoinPrivate(string c) { Log += "join " + c + ";"; InRoom = RoomIsPrivate = true; RoomCode = c; } public void JoinPublic() => Log += "public;"; public void LeaveRoom() { Log += "leave;"; InRoom = false; }
            public GameModeId Mode { get; set; } public bool TrySetMode(GameModeId m) { if (!IsRoomHost) return false; Mode = m; return true; }
            public IReadOnlyList<string> Regions { get; } = new[] { "Auto", "Europe", "US East" }; public int Region { get; set; } public GameSettings Settings { get; } = new GameSettings(); public int Changes; public void SettingsChanged() => Changes++; public float MicLevel => .5f; public string PlayerId => "abc123"; public string FriendCode => "K7Q2MX"; public List<FriendInfo> F = new List<FriendInfo>(); public IReadOnlyList<FriendInfo> Friends => F; public void AddFriend(string c) => Log += "add " + c + ";"; public void JoinFriend(int i) => Log += "friend " + i + ";"; public IReadOnlyList<string> PlayerStats { get; } = new[] { "TAGS 12", "BEST LAP 41.2" }; public string News => "THE OLD TREE HAS A NEW CROWN. FIRST ONE UP KEEPS IT UNTIL SOMEONE TAKES IT."; public string Version => "0.1.0"; public int Ping => 48;
        }
        static (Terminal t, Fake f) New() { var f = new Fake(); return (new Terminal(f), f); }
        static void Type(Terminal t, string s) { foreach (char c in s) t.Press(KeyCode2.Character, c); }
        static void Open(Terminal t, TerminalPage p) { while (t.Page != p) t.Press(KeyCode2.Down); }

        [Test] public void EveryPageFitsTheScreen()
        {
            var (t, f) = New(); f.F.AddRange(Enumerable.Range(0, 9).Select(i => new FriendInfo("LONGNAME_" + i, i % 2 == 0, i % 3 == 0))); f.InRoom = true;
            foreach (TerminalPage p in Enum.GetValues(typeof(TerminalPage))) { Open(t, p); var lines = t.Render().Split('\n'); Assert.AreEqual(Terminal.Rows, lines.Length, p.ToString()); foreach (var l in lines) Assert.LessOrEqual(l.Length, Terminal.Columns, p + ": " + l); StringAssert.Contains(">" + p.ToString().ToUpperInvariant(), t.Render()); }
        }
        [Test] public void NamesAreTypedCheckedAndSet() { var (t, f) = New(); Type(t, "cooll"); t.Press(KeyCode2.Delete); Type(t, "_ape!"); Assert.AreEqual("COOL_APE", t.Typed); t.Press(KeyCode2.Enter); Assert.AreEqual("COOL_APE", f.PlayerName); Assert.AreEqual("", t.Typed); Type(t, "BADNAME"); t.Press(KeyCode2.Enter); Assert.AreEqual("COOL_APE", f.PlayerName); StringAssert.Contains("NOT ALLOWED", t.Message); Type(t, "AAAAAAAAAAAAAAAAAAAA"); Assert.LessOrEqual(t.Typed.Length, 12); }
        [Test] public void RoomsOpenJoinAndClose() { var (t, f) = New(); Open(t, TerminalPage.Room); Type(t, "ab"); t.Press(KeyCode2.Enter); Assert.AreEqual("", f.Log); Type(t, "cd1"); t.Press(KeyCode2.Enter); Assert.AreEqual("join ABCD1;", f.Log); Type(t, "ABCD1"); t.Press(KeyCode2.Enter); Assert.AreEqual("join ABCD1;", f.Log, "already there"); t.Press(KeyCode2.Option2); t.Press(KeyCode2.Option1); Assert.AreEqual("join ABCD1;leave;public;", f.Log); f.IsBusy = true; t.Press(KeyCode2.Option1); Assert.AreEqual("join ABCD1;leave;public;", f.Log, "no double joins"); }
        [Test] public void ModesFollowTheHost() { var (t, f) = New(); Open(t, TerminalPage.Mode); Type(t, "1"); Assert.AreEqual(GameModeId.Infection, f.Mode); f.IsRoomHost = false; Type(t, "9"); Assert.AreEqual(GameModeId.Infection, f.Mode); StringAssert.Contains("HOST", t.Message); }
        [Test] public void ColoursAreSetPerChannel() { var (t, f) = New(); Open(t, TerminalPage.Color); Type(t, "9"); t.Press(KeyCode2.Option3); Type(t, "0"); Assert.AreEqual((9, 6, 0), f.Fur); }
        [Test] public void EverySettingCanBeChangedAndStaysInRange()
        {
            var (t, f) = New(); foreach (var p in new[] { TerminalPage.Voice, TerminalPage.Graphics, TerminalPage.Comfort }) { Open(t, p); for (int i = 0; i < 9; i++) { t.Press(KeyCode2.Option2); string before = t.Render(); t.Press(KeyCode2.Option3); Assert.AreNotEqual(before, t.Render(), p + " line " + i); for (int k = 0; k < 14; k++) t.Press(KeyCode2.Option3); for (int k = 0; k < 30; k++) t.Press(KeyCode2.Option2); Type(t, "9"); t.Render(); t.Press(KeyCode2.Option1); } }
            var s = f.Settings; Assert.That(s.ArmScale, Is.InRange(.95f, 1.05f)); Assert.That(s.TurnDegrees, Is.InRange(15f, 90f)); Assert.That(s.personalSpace, Is.InRange(0, 10)); Assert.Greater(f.Changes, 100);
        }
        [Test] public void FriendsCanBeAddedAndJoined() { var (t, f) = New(); f.F.Add(new FriendInfo("MONARCH", true, true)); Open(t, TerminalPage.Friends); Type(t, "1"); Assert.AreEqual("friend 0;", f.Log); Type(t, "K7Q2MX"); t.Press(KeyCode2.Enter); Assert.AreEqual("friend 0;add K7Q2MX;", f.Log); }
        [Test] public void RandomKeysNeverBreakIt() { var (t, f) = New(); var r = new Random(1); for (int i = 0; i < 20000; i++) { t.Press((KeyCode2)r.Next(8), (char)r.Next(32, 127)); if (i % 7 == 0) t.Render(); } }
    }
}
