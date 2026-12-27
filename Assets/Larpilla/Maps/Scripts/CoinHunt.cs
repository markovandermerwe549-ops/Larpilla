using System;
using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Fishing;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>
    /// Coins that lie about a map. Every day thirty of the many places have one, the same thirty for everybody, and each
    /// player can pick each of them up once.
    /// </summary>
    public sealed class CoinHunt : MonoBehaviour
    {
        [Serializable] struct Spot { public Vector3 at; public int worth; } [Serializable] sealed class File { public string map; public Spot[] spots = Array.Empty<Spot>(); }
        public const int PerDay = 30; public TextAsset places; public string map; Spot[] spots; int[] today; Transform[] coins; long day = -1; float next;
        /// <summary>How many of today's coins this player has.</summary>
        public static int Found { get; private set; }

        /// <summary>Which places have a coin on a day. The same on every machine.</summary>
        public static int[] Pick(int count, long day, int many)
        {
            var order = new int[count]; for (int i = 0; i < count; i++) order[i] = i; uint s = (uint)(day * 2654435761L) | 1u; for (int i = count - 1; i > 0; i--) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; int j = (int)(s % (uint)(i + 1)); (order[i], order[j]) = (order[j], order[i]); } Array.Resize(ref order, Mathf.Min(many, count)); return order;
        }
        string Key(int i) => "coin:" + map + ":" + day + ":" + today[i];

        void Start() { spots = JsonUtility.FromJson<File>(places.text).spots; NewDay(); }
        void NewDay()
        {
            day = Quests.DayOf(DateTimeOffset.UtcNow.ToUnixTimeSeconds()); today = Pick(spots.Length, day, PerDay); coins ??= new Transform[today.Length]; var model = Resources.Load<GameObject>("Gear/coin"); Found = 0;
            for (int i = 0; i < today.Length; i++) { if (coins[i] == null) { coins[i] = Instantiate(model, transform).transform; coins[i].GetComponent<ProbeLit>().still = true; } bool got = Savings.Career.Bank.WasPaid(Key(i)); if (got) Found++; coins[i].position = spots[today[i]].at; coins[i].localScale = Vector3.one * (spots[today[i]].worth > 15 ? 4.6f : 3.4f); coins[i].gameObject.SetActive(!got); }
        }

        void Update()
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null || MapAtmosphere.CurrentMap != map) return; Quaternion turn = Quaternion.Euler(0f, Time.time * 110f, 0f); Vector3 head = p.Body.HeadPosition, l = p.Body.Left.Position, r = p.Body.Right.Position; bool look = Time.time > next; if (look) { next = Time.time + 0.5f; if (Quests.DayOf(DateTimeOffset.UtcNow.ToUnixTimeSeconds()) != day) { NewDay(); return; } }
            for (int i = 0; i < coins.Length; i++)
            {
                var c = coins[i]; Vector3 at = spots[today[i]].at; float d = (at - head).sqrMagnitude; if (look) { bool on = d < 55f * 55f && !Savings.Career.Bank.WasPaid(Key(i)); if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on); } if (!c.gameObject.activeSelf || d > 900f) continue;
                c.SetPositionAndRotation(at + Vector3.up * (0.05f * Mathf.Sin(Time.time * 2f + i)), turn); if (d < 0.36f || (at - l).sqrMagnitude < 0.10f || (at - r).sqrMagnitude < 0.10f) Take(i, p);
            }
        }
        void Take(int i, LocalPlayer p)
        {
            var s = spots[today[i]]; int got = Savings.Career.Bank.Pay(s.worth, Why.Coin, "A COIN YOU FOUND", Key(i)); coins[i].gameObject.SetActive(false); if (got <= 0) return; Found++; Savings.Career.Count(Stat.Coins); Savings.Career.Learn(6); CoinBurst.Play(s.at, 2); Sfx.Play("coin", s.at, 0.9f, 1f + 0.02f * Found, 12f); p.Input.Rumble(true, 0.4f, 0.04f); p.Input.Rumble(false, 0.4f, 0.04f);
            if (Found == PerDay && Savings.Career.Bank.Pay(150, Why.Coin, "ALL COINS OF THE DAY", "coins:" + map + ":" + day) > 0) { Savings.Career.Learn(200); Savings.Career.Cheers.Enqueue(new Cheer { Kind = CheerKind.Money, Text = "ALL " + PerDay + " COINS!", Note = "THERE WILL BE NEW ONES TOMORROW", Bux = 150, Xp = 200 }); }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => Found = 0;
    }
}
