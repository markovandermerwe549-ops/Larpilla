using System;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using UnityEngine;
using UnityEngine.Networking;

namespace Larpilla.Online
{
    /// <summary>
    /// Calls the LarpillaCloud module over Cloud Code's web interface, signed in as this player. Everything a client is
    /// not trusted to decide happens at the other end: rights, bans, trophies, reports.
    /// </summary>
    public static class Cloud
    {
        public const string Module = "LarpillaCloud";
        [Serializable] sealed class Text { public string output; }
        [Serializable] sealed class Number { public long output; }
        [Serializable] sealed class Listing { public Presence[] output; }
        [Serializable] public sealed class Presence { public string code, name, room; public bool online; }

        public static bool Ready => !string.IsNullOrEmpty(Application.cloudProjectId) && AuthenticationService.Instance.IsSignedIn;
        public static async Task<string> TextAsync(string function, params (string key, object value)[] args) => JsonUtility.FromJson<Text>(await Call(function, args)).output;
        public static async Task<long> NumberAsync(string function, params (string key, object value)[] args) => JsonUtility.FromJson<Number>(await Call(function, args)).output;
        public static async Task<Presence[]> PresenceAsync(string function, params (string key, object value)[] args) => JsonUtility.FromJson<Listing>(await Call(function, args)).output ?? Array.Empty<Presence>();

        static async Task<string> Call(string function, (string key, object value)[] args)
        {
            if (!Ready) throw new InvalidOperationException("not signed in");
            var json = new StringBuilder("{\"params\":{"); for (int i = 0; i < args.Length; i++) { if (i > 0) json.Append(','); Quote(json, args[i].key); json.Append(':'); Write(json, args[i].value); } json.Append("}}");
            using var web = new UnityWebRequest($"https://cloud-code.services.api.unity.com/v1/projects/{Application.cloudProjectId}/modules/{Module}/{function}", "POST") { uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json.ToString())), downloadHandler = new DownloadHandlerBuffer(), timeout = 12 };
            web.SetRequestHeader("Content-Type", "application/json"); web.SetRequestHeader("Authorization", "Bearer " + AuthenticationService.Instance.AccessToken);
            var op = web.SendWebRequest(); while (!op.isDone) await Task.Yield();
            if (web.result != UnityWebRequest.Result.Success) throw new InvalidOperationException($"{function}: {web.responseCode} {web.error}");
            return web.downloadHandler.text;
        }

        static void Write(StringBuilder b, object v)
        {
            switch (v)
            {
                case null: b.Append("null"); break;
                case string s: Quote(b, s); break;
                case bool f: b.Append(f ? "true" : "false"); break;
                case string[] list: b.Append('['); for (int i = 0; i < list.Length; i++) { if (i > 0) b.Append(','); Quote(b, list[i]); } b.Append(']'); break;
                default: b.Append(Convert.ToString(v, CultureInfo.InvariantCulture)); break;
            }
        }
        static void Quote(StringBuilder b, string s) { b.Append('"'); foreach (char c in s) { if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c); } b.Append('"'); }
    }
}
