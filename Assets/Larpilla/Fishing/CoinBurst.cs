using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Physics;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>Real coins that fly from where they were earned to your pocket.</summary>
    public sealed class CoinBurst : MonoBehaviour
    {
        static CoinBurst one; struct Coin { public Transform t; public Vector3 from, up, spin; public float at, last; } readonly System.Collections.Generic.List<Coin> flying = new System.Collections.Generic.List<Coin>(); readonly System.Collections.Generic.Stack<Transform> spare = new System.Collections.Generic.Stack<Transform>(); GameObject prefab;
        public static void Play(Vector3 from, int amount)
        {
            if (one == null) { var g = new GameObject("Coins"); DontDestroyOnLoad(g); one = g.AddComponent<CoinBurst>(); one.prefab = Resources.Load<GameObject>("Gear/coin"); } if (one.prefab == null) return; int n = Mathf.Clamp(2 + Mathf.RoundToInt(Mathf.Log(amount + 1f, 1.7f)), 3, 18);
            for (int i = 0; i < n; i++) { var t = one.spare.Count > 0 ? one.spare.Pop() : Instantiate(one.prefab, one.transform).transform; t.gameObject.SetActive(true); t.position = from; one.flying.Add(new Coin { t = t, from = from + Random.insideUnitSphere * 0.10f, up = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.35f, 0.9f), Random.Range(-0.5f, 0.5f)), spin = Random.onUnitSphere * Random.Range(400f, 900f), at = Time.time + i * 0.045f, last = 0.62f + Random.value * 0.25f }); }
        }
        void Update()
        {
            var p = LocalPlayer.Instance; Vector3 to = p != null && p.Body != null ? p.Body.TorsoPosition : Vector3.zero;
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var c = flying[i]; float t = (Time.time - c.at) / c.last; if (t < 0f) { c.t.localScale = Vector3.zero; continue; } if (t >= 1f) { Sfx.Play("coin", to, 0.45f, 0.95f + 0.1f * (i % 4), 6f); p?.Input?.Rumble(i % 2 == 0, 0.12f, 0.02f); c.t.gameObject.SetActive(false); spare.Push(c.t); flying.RemoveAt(i); continue; }
                Vector3 mid = c.from + c.up; c.t.position = Vector3.Lerp(Vector3.Lerp(c.from, mid, t), Vector3.Lerp(mid, to, t * t), t); c.t.rotation = Quaternion.Euler(c.spin * t); c.t.localScale = Vector3.one * Mathf.Min(1f, t * 8f) * Mathf.Lerp(1f, 0.6f, t);
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => one = null;
    }
}
