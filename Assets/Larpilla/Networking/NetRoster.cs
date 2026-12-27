using System;
using System.Collections.Generic;
using System.Linq;
using Larpilla.Room;
using UnityEngine;

namespace Larpilla.Networking
{
    /// <summary>The player list for menus. Mutes and blocks belong to you and follow you from room to room.</summary>
    public sealed class NetRoster : IRosterService
    {
        readonly NetRoom room; readonly List<RosterEntry> list = new List<RosterEntry>(); float builtAt = -1f;
        public event Action Changed;
        public NetRoster(NetRoom room) { this.room = room; room.PeopleChanged += () => { builtAt = -1f; Changed?.Invoke(); }; }

        public IReadOnlyList<RosterEntry> Players
        {
            get
            {
                if (Time.unscaledTime - builtAt < 0.2f) return list;
                builtAt = Time.unscaledTime; list.Clear(); if (!room.IsOpen) return list; var p = PlayerProfile.Current;
                foreach (var c in room.Client.Cards)
                {
                    if (c == null) continue; bool me = c.Slot == room.Client.Slot, blocked = Array.IndexOf(p.blocked, c.AccountId) >= 0;
                    list.Add(new RosterEntry { Id = c.Id, AccountId = c.AccountId, Name = blocked ? "BLOCKED" : c.Name, Fur = PlayerProfile.FurFrom(c.FurR, c.FurG, c.FurB), IsLocal = me, IsHost = c.Host, IsStaff = c.Rights != PlayerRights.None, Key = c.Key, Label = blocked ? "" : c.Label, Tag = new Color32(c.TagR, c.TagG, c.TagB, 255), MayRemove = RoomHost.May(room.Client.Me, ModerateAction.Remove, c), MaySilence = RoomHost.May(room.Client.Me, ModerateAction.Silence, c), Silenced = c.Silenced, Muted = Array.IndexOf(p.muted, c.AccountId) >= 0, Blocked = blocked, Talking = !blocked && (me ? Services.Voice.LocalLevel : Services.Voice.LevelOf(c.AccountId)) > 0.08f });
                }
                return list;
            }
        }

        static string[] With(string[] set, string id, bool on) => on ? set.Contains(id) ? set : set.Append(id).ToArray() : set.Where(x => x != id).ToArray();
        public void SetMuted(string id, bool on) { if (string.IsNullOrEmpty(id)) return; var p = PlayerProfile.Current; p.muted = With(p.muted, id, on); Done(); }
        public void SetBlocked(string id, bool on) { if (string.IsNullOrEmpty(id)) return; var p = PlayerProfile.Current; p.blocked = With(p.blocked, id, on); room.Redress(); Done(); }
        void Done() { PlayerProfile.Touch(); builtAt = -1f; Changed?.Invoke(); }
        public void Report(string id, ReportReason reason) { SetMuted(id, true); Services.Account.Report(id, reason); }
        public void Remove(ulong id) { if (room.IsOpen && id >= 1 && id <= RoomHost.Seats) room.Client.Remove((int)id - 1); }
        public void Silence(ulong id) { if (room.IsOpen && id >= 1 && id <= RoomHost.Seats) room.Client.Silence((int)id - 1); }
    }
}
