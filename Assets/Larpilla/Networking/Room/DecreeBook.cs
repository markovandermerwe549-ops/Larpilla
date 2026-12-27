using System;
using System.Collections.Generic;
using System.Linq;

namespace Larpilla.Room
{
    /// <summary>
    /// Every decree this device has heard of, the newest about each player. Players hand them on to each other, so a ban
    /// reaches rooms its owner never sees. Signatures take a moment to check, so <see cref="Work"/> may run on another thread.
    /// </summary>
    public sealed class DecreeBook
    {
        const int Most = 400, MostWaiting = 200;
        readonly object gate = new object(); readonly byte[] key; readonly Dictionary<string, Decree> known = new Dictionary<string, Decree>(); readonly Queue<Decree> waiting = new Queue<Decree>(); readonly List<Decree> news = new List<Decree>();
        public DecreeBook(byte[] ownerKey) { key = ownerKey; }

        /// <summary>Grows with every decree learned.</summary>
        public int Version { get; private set; }
        public bool Busy { get { lock (gate) return waiting.Count > 0; } }
        public Decree Find(string id) { lock (gate) return id != null && known.TryGetValue(id, out var d) ? d : null; }
        public Decree[] Everything { get { lock (gate) return known.Values.OrderByDescending(d => d.Issued).ToArray(); } }
        /// <summary>What others should hear: bans that still run and roles that were taken away, newest first.</summary>
        public Decree[] ToSpread(long now, int most) { lock (gate) return known.Values.Where(d => d.Restricts(now)).OrderByDescending(d => d.Issued).Take(most).ToArray(); }

        /// <summary>Takes a decree from anywhere. False if it is unreadable, or no news.</summary>
        public bool Offer(ReadOnlySpan<byte> raw)
        {
            if (!Decree.TryRead(raw, out var d)) return false;
            lock (gate) { if (!Newer(d) || waiting.Count >= MostWaiting) return false; waiting.Enqueue(d); return true; }
        }
        bool Newer(Decree d) => !known.TryGetValue(d.Subject, out var old) || d.Issued > old.Issued;

        /// <summary>Checks some of what is waiting. Returns how many turned out to be fakes.</summary>
        public int Work(int most = 1)
        {
            int fakes = 0;
            for (int i = 0; i < most; i++)
            {
                Decree d; lock (gate) { if (waiting.Count == 0) return fakes; d = waiting.Dequeue(); if (!Newer(d)) continue; }
                if (d.Genuine(key)) Learn(d); else fakes++;
            }
            return fakes;
        }
        /// <summary>Checks one right now. True if it is real, whether or not it is news.</summary>
        public bool Take(ReadOnlySpan<byte> raw, out Decree d) { if (!Decree.TryRead(raw, out d) || !d.Genuine(key)) return false; Learn(d); return true; }

        void Learn(Decree d)
        {
            lock (gate)
            {
                if (!Newer(d)) return; known[d.Subject] = d; if (news.Count < Most) news.Add(d); Version++;
                if (known.Count > Most) known.Remove(known.Values.OrderBy(x => x.BannedUntil).ThenBy(x => x.Issued).First().Subject); // bans are the last to be forgotten
            }
        }
        /// <summary>What was learned since the last time somebody asked.</summary>
        public Decree[] TakeNews() { lock (gate) { if (news.Count == 0) return Array.Empty<Decree>(); var n = news.ToArray(); news.Clear(); return n; } }

        public byte[] Save() { var w = new NetWriter(4096).Begin(); var all = Everything; w.UShort(all.Length); foreach (var d in all) w.Blob(d.Raw); return w.Copy(); }
        /// <summary>A file on a player's own device proves nothing, so everything in it is checked again.</summary>
        public void Load(byte[] bytes) { if (bytes == null) return; var r = new NetReader(bytes); int n = r.UShort(); for (int i = 0; i < n && !r.Failed; i++) { var b = r.Blob(Decree.MaxBytes); if (!r.Failed) Offer(b); } }
    }
}
