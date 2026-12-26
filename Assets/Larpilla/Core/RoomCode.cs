using System;
using System.Text;

namespace Larpilla
{
    /// <summary>Private room codes: short, typeable on a physical keyboard and free of look-alike characters when generated.</summary>
    public static class RoomCode
    {
        public const int MinLength = 4, MaxLength = 10;
        const string Clear = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        public static string Generate(Random rng, int length = 5)
        {
            var b = new StringBuilder(length);
            for (int i = 0; i < length; i++) b.Append(Clear[rng.Next(Clear.Length)]);
            return b.ToString();
        }

        public static string Clean(string raw)
        {
            var b = new StringBuilder(MaxLength);
            foreach (char c in (raw ?? "").ToUpperInvariant()) if (b.Length < MaxLength && ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))) b.Append(c);
            return b.ToString();
        }

        public static bool IsValid(string code) => code != null && code.Length >= MinLength && code.Length <= MaxLength && Clean(code) == code;

        /// <summary>Session ids share one namespace per project, so private rooms carry a prefix the matchmaker never uses.</summary>
        public static string ToSessionId(string code) => "larp-room-" + code.ToLowerInvariant();
    }
}
