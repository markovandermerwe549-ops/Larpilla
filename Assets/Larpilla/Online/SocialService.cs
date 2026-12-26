using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace Larpilla.Online
{
    /// <summary>
    /// Friends by code. Both people have to add each other before either can see anything, and all there is to see is a
    /// name and, for friends in a private room, its code.
    /// </summary>
    public sealed class SocialService : ISocialService
    {
        const int Max = 24;
        Cloud.Presence[] seen = Array.Empty<Cloud.Presence>(); float next; bool asking;
        public string FriendCode => PlayerProfile.Current.friendCode.Length > 0 ? PlayerProfile.Current.friendCode : "------";
        public IReadOnlyList<(string name, bool online, string room)> Friends => PlayerProfile.Current.friends.Select(c => { var p = Array.Find(seen, x => x.code == c); return p != null && !string.IsNullOrEmpty(p.name) ? (p.name, p.online, p.room ?? "") : (c, false, ""); }).ToList();

        public void Add(string code)
        {
            code = RoomCode.Clean(code); var p = PlayerProfile.Current; if (code.Length != 8 || code == p.friendCode || p.friends.Length >= Max || p.friends.Contains(code)) return;
            p.friends = p.friends.Append(code).ToArray(); PlayerProfile.Touch(); next = 0f;
        }
        public void Join(int index) { var list = Friends; if (index >= 0 && index < list.Count && list[index].room.Length > 0) Services.Session.JoinPrivate(list[index].room); }

        /// <summary>Tells the backend we are here and asks after our friends, once a minute.</summary>
        public async void Tick()
        {
            if (asking || Time.unscaledTime < next || !Cloud.Ready) return; asking = true; next = Time.unscaledTime + 60f; var p = PlayerProfile.Current; var s = Services.Session;
            try { if (p.friendCode.Length == 0) { p.friendCode = await Cloud.TextAsync("FriendCode") ?? ""; PlayerProfile.Touch(); } seen = await Cloud.PresenceAsync("Hello", ("name", p.name), ("room", s.InRoom && s.IsPrivate ? s.Code : ""), ("friends", p.friends)); }
            catch (Exception e) { Debug.Log("Friends are unavailable: " + e.Message); next = Time.unscaledTime + 180f; }
            asking = false;
        }
    }
}
