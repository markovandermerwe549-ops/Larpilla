using System;
using System.Collections.Generic;
using System.Text;
using Larpilla.GameModes;
using Larpilla.Moderation;

namespace Larpilla.Computer
{
    public enum TerminalPage : byte { Name, Room, Mode, Color, Voice, Graphics, Region, Player, Friends, Comfort, News, Rules, Credits, Version }

    public enum KeyCode2 : byte { Character, Delete, Enter, Up, Down, Option1, Option2, Option3 }

    public readonly struct FriendInfo
    {
        public readonly string Name; public readonly bool Online, CanJoin;
        public FriendInfo(string name, bool online, bool canJoin) { Name = name; Online = online; CanJoin = canJoin; }
    }

    /// <summary>What the terminal can see and do. The game implements it; tests implement it with a fake.</summary>
    public interface ITerminalHost
    {
        string PlayerName { get; }
        NameProblem TrySetName(string name);
        (int r, int g, int b) Fur { get; set; }

        bool InRoom { get; }
        bool RoomIsPrivate { get; }
        bool IsBusy { get; }
        bool IsRoomHost { get; }
        string RoomCode { get; }
        int PlayerCount { get; }
        int MaxPlayers { get; }
        string ConnectionStatus { get; }
        void JoinPrivate(string code);
        void JoinPublic();
        void LeaveRoom();

        GameModeId Mode { get; }
        /// <summary>False when only the room's host may change it.</summary>
        bool TrySetMode(GameModeId mode);

        IReadOnlyList<string> Regions { get; }
        int Region { get; set; }

        GameSettings Settings { get; }
        void SettingsChanged();
        float MicLevel { get; }

        string PlayerId { get; }
        string FriendCode { get; }
        IReadOnlyList<FriendInfo> Friends { get; }
        void AddFriend(string code);
        void JoinFriend(int index);

        IReadOnlyList<string> PlayerStats { get; }
        string News { get; }
        string Version { get; }
        int Ping { get; }
    }

    /// <summary>
    /// The computer's operating system. Takes key presses, gives back a character grid. It has no idea that the keys
    /// are physical or that the screen is a mesh.
    /// </summary>
    public sealed class Terminal
    {
        public const int Columns = 46, Rows = 17, MenuWidth = 11;
        static readonly TerminalPage[] Pages = (TerminalPage[])Enum.GetValues(typeof(TerminalPage));

        /// <summary>A line in one of the settings pages.</summary>
        sealed class Setting
        {
            public string Label; public Func<string> Value; public Action<int> Change; public Action<int> Digit;
        }

        readonly ITerminalHost host;
        readonly StringBuilder typed = new StringBuilder(16);
        readonly Dictionary<TerminalPage, List<Setting>> settings = new Dictionary<TerminalPage, List<Setting>>();
        readonly List<string> body = new List<string>(Rows);
        int item, channel;
        string message = "";

        public TerminalPage Page { get; private set; }
        public string Typed => typed.ToString();
        public string Message => message;
        /// <summary>Grows whenever the screen needs redrawing.</summary>
        public int Version { get; private set; }

        public Terminal(ITerminalHost host) { this.host = host; BuildSettings(); }

        public void Press(KeyCode2 key, char c = '\0')
        {
            Version++;
            if (key != KeyCode2.Character) message = "";
            switch (key)
            {
                case KeyCode2.Up: Go(-1); break;
                case KeyCode2.Down: Go(1); break;
                case KeyCode2.Delete: if (typed.Length > 0) typed.Length--; break;
                case KeyCode2.Enter: Enter(); break;
                case KeyCode2.Option1: Option(0); break;
                case KeyCode2.Option2: Option(1); break;
                case KeyCode2.Option3: Option(2); break;
                default: Type(char.ToUpperInvariant(c)); break;
            }
        }

        void Go(int by) { Page = Pages[((int)Page + by + Pages.Length) % Pages.Length]; typed.Clear(); item = 0; }

        void Type(char c)
        {
            bool digit = c >= '0' && c <= '9', letter = c >= 'A' && c <= 'Z';
            if (!digit && !letter && c != '_' && c != '-') return;
            message = "";
            switch (Page)
            {
                case TerminalPage.Name: if (typed.Length < NameFilter.MaxLength) typed.Append(c); break;
                case TerminalPage.Room: if ((digit || letter) && typed.Length < Larpilla.RoomCode.MaxLength) typed.Append(c); break;
                case TerminalPage.Friends: if (digit && typed.Length == 0 && c > '0' && c - '1' < host.Friends.Count) { host.JoinFriend(c - '1'); message = "JOINING " + host.Friends[c - '1'].Name; } else if (typed.Length < 12) typed.Append(c); break;
                case TerminalPage.Mode: if (digit) PickMode((GameModeId)(c - '0')); break;
                case TerminalPage.Region: if (digit && c - '0' < host.Regions.Count) { host.Region = c - '0'; message = host.InRoom ? "APPLIES TO YOUR NEXT ROOM" : "REGION SET"; } break;
                case TerminalPage.Color: if (digit) SetChannel(c - '0'); break;
                default: if (digit && settings.TryGetValue(Page, out var list) && list[item].Digit != null) { list[item].Digit(c - '0'); host.SettingsChanged(); } break;
            }
        }

        void Enter()
        {
            switch (Page)
            {
                case TerminalPage.Name:
                    string name = NameFilter.Clean(typed.ToString());
                    var problem = host.TrySetName(name);
                    message = problem == NameProblem.None ? "HELLO, " + name : NameFilter.Explain(problem);
                    if (problem == NameProblem.None) typed.Clear();
                    break;
                case TerminalPage.Room:
                    string code = typed.ToString();
                    if (host.IsBusy) message = "ONE MOMENT";
                    else if (!Larpilla.RoomCode.IsValid(code)) message = $"CODES ARE {Larpilla.RoomCode.MinLength}-{Larpilla.RoomCode.MaxLength} LETTERS OR NUMBERS";
                    else if (host.InRoom && host.RoomCode == code) message = "YOU ARE ALREADY THERE";
                    else { host.JoinPrivate(code); typed.Clear(); message = "OPENING ROOM " + code; }
                    break;
                case TerminalPage.Friends:
                    if (typed.Length >= 6) { host.AddFriend(typed.ToString()); message = "REQUEST SENT"; typed.Clear(); } else message = "TYPE A FRIEND CODE FIRST";
                    break;
            }
        }

        void Option(int n)
        {
            if (Page == TerminalPage.Room)
            {
                if (host.IsBusy) { message = "ONE MOMENT"; return; }
                if (n == 0) { host.JoinPublic(); message = "LOOKING FOR APES"; }
                else if (n == 1 && host.InRoom) { host.LeaveRoom(); message = "LEFT THE ROOM"; }
                return;
            }
            if (Page == TerminalPage.Color) { channel = n; return; }
            if (!settings.TryGetValue(Page, out var list)) return;
            if (n == 0) item = (item + 1) % list.Count;
            else { list[item].Change(n == 1 ? -1 : 1); host.Settings.Clamp(); host.SettingsChanged(); }
        }

        void PickMode(GameModeId mode) => message = host.TrySetMode(mode) ? ModeName(mode) + " IT IS" : "ONLY THE HOST CAN CHANGE THIS";

        void SetChannel(int v)
        {
            var c = host.Fur;
            host.Fur = channel == 0 ? (v, c.g, c.b) : channel == 1 ? (c.r, v, c.b) : (c.r, c.g, v);
        }

        void BuildSettings()
        {
            GameSettings S() => host.Settings;
            Setting Level(string label, Func<int> get, Action<int> set) => new Setting { Label = label, Value = () => new string('#', get()) + new string('.', 9 - get()), Change = d => set(Math.Max(0, Math.Min(9, get() + d))), Digit = set };
            Setting Toggle(string label, Func<bool> get, Action<bool> set) => new Setting { Label = label, Value = () => get() ? "ON" : "OFF", Change = _ => set(!get()) };
            Setting Pick(string label, Func<int> get, Action<int> set, params string[] names) => new Setting { Label = label, Value = () => names[Math.Max(0, Math.Min(names.Length - 1, get()))], Change = d => set((get() + d + names.Length) % names.Length) };

            settings[TerminalPage.Voice] = new List<Setting>
            {
                Pick("MICROPHONE", () => (int)S().micMode, v => S().micMode = (MicMode)v, "OPEN", "PUSH TO TALK", "OFF"),
                Toggle("HEAR OTHERS", () => S().hearOthers, v => S().hearOthers = v),
                Level("VOICES", () => S().voiceVolume, v => S().voiceVolume = v),
                Level("EFFECTS", () => S().effectsVolume, v => S().effectsVolume = v),
                Level("MUSIC", () => S().musicVolume, v => S().musicVolume = v)
            };
            settings[TerminalPage.Graphics] = new List<Setting>
            {
                Pick("QUALITY", () => (int)S().quality, v => S().quality = (QualityLevel)v, "AUTO", "LOW", "MEDIUM", "HIGH"),
                Pick("REFRESH", () => Array.IndexOf(new[] { 0, 72, 80, 90, 120 }, S().refreshRate), v => S().refreshRate = new[] { 0, 72, 80, 90, 120 }[v], "AUTO", "72 HZ", "80 HZ", "90 HZ", "120 HZ"),
                Pick("FOVEATION", () => S().foveation, v => S().foveation = v, "OFF", "LOW", "MEDIUM", "HIGH")
            };
            settings[TerminalPage.Comfort] = new List<Setting>
            {
                Pick("TURNING", () => (int)S().turnMode, v => S().turnMode = (TurnMode)v, "SNAP", "SMOOTH", "OFF"),
                new Setting { Label = "TURN AMOUNT", Value = () => S().turnMode == TurnMode.Smooth ? (int)S().TurnSpeed + " DEG/S" : (int)S().TurnDegrees + " DEG", Change = d => S().turnAmount += d, Digit = v => S().turnAmount = v },
                Level("EDGE FADE", () => S().vignette, v => S().vignette = v),
                new Setting { Label = "ARM LENGTH", Value = () => (S().armLength >= 0 ? "+" : "") + S().armLength + "%", Change = d => S().armLength += d },
                new Setting { Label = "PERSONAL SPACE", Value = () => S().personalSpace == 0 ? "OFF" : S().personalSpace * 10 + " CM", Change = d => S().personalSpace += d, Digit = v => S().personalSpace = v },
                Level("VIBRATION", () => S().haptics, v => S().haptics = v),
                Toggle("LEFT HANDED", () => S().leftHanded, v => S().leftHanded = v),
                Toggle("FEWER FLASHES", () => S().reduceFlashes, v => S().reduceFlashes = v),
                Toggle("BOLD TEXT", () => S().highContrastText, v => S().highContrastText = v)
            };
        }

        public static string ModeName(GameModeId m) => m switch { GameModeId.HideAndSeek => "HIDE AND SEEK", GameModeId.FloorIsLava => "FLOOR IS LAVA", GameModeId.FreezeTag => "FREEZE TAG", _ => m.ToString().ToUpperInvariant() };

        // ---- drawing ------------------------------------------------------------------------------------------------

        /// <summary>The whole screen as Rows lines of at most Columns characters.</summary>
        public string Render()
        {
            body.Clear();
            Fill();
            var b = new StringBuilder((Columns + 1) * Rows);
            for (int r = 0; r < Rows; r++)
            {
                string left = r == 0 ? "LARPILLA" : r >= 2 && r - 2 < Pages.Length ? (Pages[r - 2] == Page ? ">" : " ") + Pages[r - 2].ToString().ToUpperInvariant() : "";
                string right = r < body.Count ? body[r] : r == Rows - 1 ? message : "";
                int room = Columns - MenuWidth - 1;
                if (right.Length > room) right = right.Substring(0, room);
                b.Append(left.PadRight(MenuWidth)).Append(r == 1 ? '-' : '|').Append(right);
                if (r < Rows - 1) b.Append('\n');
            }
            return b.ToString();
        }

        void Line(string s = "") => body.Add(s);
        void Wrap(string text)
        {
            int width = Columns - MenuWidth - 2;
            foreach (string para in (text ?? "").Split('\n'))
            {
                string line = "";
                foreach (string word in para.Split(' ')) { if (line.Length + word.Length + 1 > width && line.Length > 0) { Line(line); line = ""; } line += (line.Length > 0 ? " " : "") + word; }
                Line(line);
            }
        }

        void Fill()
        {
            Line(" " + host.ConnectionStatus);
            Line();
            switch (Page)
            {
                case TerminalPage.Name: Line(" YOU ARE  " + host.PlayerName); Line(); Line(" NEW NAME " + typed + "_"); Line(); Line(" TYPE IT, THEN PRESS ENTER"); break;
                case TerminalPage.Room:
                    if (host.InRoom) { Line(host.RoomIsPrivate ? " PRIVATE ROOM " + host.RoomCode : " PUBLIC ROOM"); Line($" {host.PlayerCount} OF {host.MaxPlayers} APES   {host.Ping} MS"); } else { Line(" NOT IN A ROOM"); Line(); }
                    Line(); Line(" CODE " + typed + "_"); Line(); Line(" ENTER     OPEN OR JOIN CODE"); Line(" OPTION 1  FIND A PUBLIC ROOM"); if (host.InRoom) Line(" OPTION 2  LEAVE"); break;
                case TerminalPage.Mode:
                    for (int i = 0; i < 10; i++) Line((host.Mode == (GameModeId)i ? ">" : " ") + i + "  " + ModeName((GameModeId)i));
                    Line(); Line(host.InRoom && !host.IsRoomHost ? " THE HOST PICKS THE MODE" : " PRESS A NUMBER"); break;
                case TerminalPage.Color:
                    var c = host.Fur; string Bar(int n, string l, int v) => (channel == n ? ">" : " ") + l + "  " + new string('#', v) + new string('.', 9 - v) + " " + v;
                    Line(Bar(0, "RED  ", c.r)); Line(Bar(1, "GREEN", c.g)); Line(Bar(2, "BLUE ", c.b)); Line(); Line(" OPTION 1-3  PICK A COLOUR"); Line(" 0-9         HOW MUCH OF IT"); break;
                case TerminalPage.Region: for (int i = 0; i < host.Regions.Count && i < 10; i++) Line((host.Region == i ? ">" : " ") + i + "  " + host.Regions[i].ToUpperInvariant()); Line(); Line(" PRESS A NUMBER"); break;
                case TerminalPage.Player: Line(" " + host.PlayerName); Line(" ID " + host.PlayerId); Line(); foreach (string s in host.PlayerStats) Line(" " + s); break;
                case TerminalPage.Friends:
                    Line(" YOUR CODE " + host.FriendCode); Line();
                    if (host.Friends.Count == 0) Line(" NO FRIENDS YET. SAY HELLO TO SOMEONE!");
                    for (int i = 0; i < host.Friends.Count && i < 7; i++) { var f = host.Friends[i]; Line($" {(f.CanJoin ? (i + 1).ToString() : " ")}  {f.Name.PadRight(13)}{(f.CanJoin ? "JOIN" : f.Online ? "ONLINE" : "AWAY")}"); }
                    Line(); Line(" ADD " + typed + "_"); break;
                case TerminalPage.News: Wrap(string.IsNullOrEmpty(host.News) ? "NO NEWS TODAY. GO CLIMB SOMETHING." : host.News); break;
                case TerminalPage.Rules: Wrap("BE KIND. EVERYONE IS NEW ONCE.\nNO SLURS, NO HARASSMENT.\nGIVE PEOPLE SPACE.\nNEVER SHARE PERSONAL INFORMATION.\nTAG WITH AN OPEN HAND.\nSOMEONE BOTHERING YOU? USE THE BOARD NEXT TO THIS COMPUTER TO MUTE, BLOCK OR REPORT THEM."); break;
                case TerminalPage.Credits: Wrap("LARPILLA\nMADE BY APES, FOR APES.\n\nFONTS: BUNGEE, RUBIK, SHARE TECH MONO, PERMANENT MARKER.\nWORD LIST: LDNOOBW, CC BY 4.0.\nTHANK YOU FOR PLAYING."); break;
                case TerminalPage.Version: Line(" LARPILLA " + host.Version); Line(" PING " + (host.InRoom ? host.Ping + " MS" : "-")); break;
                default:
                    var list = settings[Page];
                    for (int i = 0; i < list.Count; i++) Line((i == item ? ">" : " ") + list[i].Label.PadRight(16) + list[i].Value());
                    Line(); Line(" OPTION 1  NEXT LINE"); Line(" OPTION 2 AND 3  CHANGE");
                    if (Page == TerminalPage.Voice) { int m = Math.Max(0, Math.Min(12, (int)(host.MicLevel * 12f + 0.5f))); Line(" MIC " + new string('=', m)); }
                    break;
            }
        }
    }
}
