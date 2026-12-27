using System;
using System.Text;
using Larpilla.Moderation;

namespace Larpilla.Computer
{
    /// <summary>The two things you can type, and the owner's secret for whoever wants the owner's name. Colours have sliders of their own.</summary>
    public enum TerminalField : byte { Name, Code, Owner }

    public enum TerminalKey : byte { Character, Delete, Enter, Name, Code }

    /// <summary>What the terminal can see and do. The game implements it; tests implement it with a fake.</summary>
    public interface ITerminalHost
    {
        string PlayerName { get; }
        NameProblem TrySetName(string name);
        /// <summary>Checks an owner code, and calls back when it knows.</summary>
        void Claim(string code, Action<bool> done);

        bool Online { get; }
        bool InRoom { get; }
        bool RoomIsPrivate { get; }
        bool IsBusy { get; }
        string RoomCode { get; }
        int PlayerCount { get; }
        int MaxPlayers { get; }
        string ConnectionStatus { get; }
        void JoinPrivate(string code);
        void JoinPublic();
    }

    /// <summary>
    /// The computer: your name, and the code of the room you want to be in. It takes key presses and gives back lines of
    /// text. It has no idea that the keys are physical or that the screen is a mesh.
    /// </summary>
    public sealed class Terminal
    {
        readonly ITerminalHost host;
        readonly StringBuilder typed = new StringBuilder(20); const int OwnerCode = 10, MasterCode = 16; string wanted = ""; bool checking;

        public TerminalField Field { get; private set; }
        public string Typed => typed.ToString();
        /// <summary>What just happened, in a few words. Empty when there is nothing to say.</summary>
        public string Message { get; private set; } = "";
        /// <summary>Grows whenever the screen needs redrawing.</summary>
        public int Version { get; private set; }

        public Terminal(ITerminalHost host) { this.host = host; }

        public void Press(TerminalKey key, char c = '\0')
        {
            Version++; Message = "";
            switch (key)
            {
                case TerminalKey.Name: Select(TerminalField.Name); break;
                case TerminalKey.Code: Select(TerminalField.Code); break;
                case TerminalKey.Delete: if (typed.Length > 0) typed.Length--; break;
                case TerminalKey.Enter: Enter(); break;
                default: Type(char.ToUpperInvariant(c)); break;
            }
        }

        /// <summary>Somebody wants the owner's name. Fine, if they are.</summary>
        public void AskOwner(string name) { Select(TerminalField.Owner); wanted = name; Message = "IS IT YOU? TYPE THE OWNER CODE"; Version++; }

        void Select(TerminalField f) { if (Field != f) typed.Clear(); Field = f; }

        void Type(char c)
        {
            bool plain = c >= '0' && c <= '9' || c >= 'A' && c <= 'Z';
            if (Field == TerminalField.Name) { if ((plain || c == '_' || c == '-') && typed.Length < NameFilter.MaxLength) typed.Append(c); }
            else if (plain && typed.Length < (Field == TerminalField.Owner ? MasterCode : Larpilla.RoomCode.MaxLength)) typed.Append(c);
        }

        void Enter()
        {
            string text = typed.ToString();
            if (Field == TerminalField.Owner)
            {
                if (checking) return; if (text.Length < OwnerCode) { Message = $"AN OWNER CODE HAS {OwnerCode} LETTERS AND NUMBERS"; return; } checking = true; typed.Clear(); Message = "CHECKING...";
                host.Claim(text, ok => { checking = false; Version++; if (!ok) { Message = "THAT IS NO OWNER CODE. TRY AGAIN"; return; } Field = TerminalField.Name; Message = host.TrySetName(wanted) == NameProblem.None ? "WELCOME BACK, BOSS!" : "YOU ARE THE OWNER. NOW TYPE YOUR NAME"; }); return;
            }
            if (Field == TerminalField.Name)
            {
                if (text.Length == 0) { Message = "TYPE YOUR NAME FIRST"; return; }
                string name = NameFilter.Clean(text); var problem = host.TrySetName(name);
                if (problem == NameProblem.None) { Message = "HELLO, " + name + "!"; typed.Clear(); } else if (problem == NameProblem.Reserved) AskOwner(name); else Message = NameFilter.Explain(problem);
                return;
            }
            if (!host.Online) { Message = "NO CONNECTION RIGHT NOW"; return; }
            if (text.Length == 0)
            {
                if (host.IsBusy) Message = "ONE MOMENT..."; else if (host.InRoom && !host.RoomIsPrivate) Message = "YOU ARE IN A PUBLIC ROOM"; else { host.JoinPublic(); Message = "FINDING A PUBLIC ROOM"; }
                return;
            }
            if (!Larpilla.RoomCode.IsValid(text)) Message = $"CODES HAVE {Larpilla.RoomCode.MinLength} TO {Larpilla.RoomCode.MaxLength} LETTERS OR NUMBERS";
            else if (host.InRoom && host.RoomCode == text) { Message = "YOU ARE ALREADY THERE"; typed.Clear(); }
            else { host.JoinPrivate(text); typed.Clear(); Message = "GOING TO " + text; }
        }

        // ---- what the screen says ----------------------------------------------------------------------------------

        /// <summary>The name. While a secret is being typed only its last letter shows: enough to see that the right key was hit.</summary>
        public string NameLine => Field == TerminalField.Owner ? typed.Length == 0 ? "" : new string('*', typed.Length - 1) + typed[typed.Length - 1] : Field == TerminalField.Name && typed.Length > 0 ? Typed : host.PlayerName;
        /// <summary>The code being typed, or the room you are in.</summary>
        public string CodeLine => Field == TerminalField.Code && typed.Length > 0 ? Typed : !host.InRoom ? "" : host.RoomIsPrivate ? host.RoomCode : "PUBLIC";
        public string StatusLine => host.InRoom ? $"{host.PlayerCount} OF {host.MaxPlayers} MONKEYS HERE" : host.ConnectionStatus;
        public string HelpLine => Message.Length > 0 ? Message : Field == TerminalField.Owner ? "TYPE THE OWNER CODE, OR PRESS NAME" : Field == TerminalField.Name ? "TYPE A NAME, THEN PRESS ENTER" : "FRIENDS TYPE THE SAME CODE. NO CODE = PUBLIC";
    }
}
