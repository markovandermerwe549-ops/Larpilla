using System.Collections.Generic;
using System.Linq;
using Larpilla.Characters;
using Larpilla.Protocol;
using UnityEngine;

namespace Larpilla.Cosmetics
{
    /// <summary>Somebody in a shop window wearing a whole costume. The real ape and the real pieces; it breathes, and looks at whoever comes close.</summary>
    public sealed class Mannequin : MonoBehaviour
    {
        [Tooltip("The name of a costume in the catalogue, like PIRATE.")] public string costume = ""; public ApeAvatar ape; public CosmeticMount clothes; public float range = 15f;
        Renderer[] body; bool shown = true; float next, owed; Quaternion look; int pose; Vector3 floor;

        /// <summary>The best piece of a costume for every place on the body.</summary>
        public static ushort[] Outfit(string set)
        {
            var w = new Wardrobe(); var all = new Unlocks(uint.MaxValue); foreach (var g in CosmeticCatalog.All.Where(d => d.Set == set).GroupBy(d => d.Slot).OrderBy(g => g.Key)) w.Equip(g.OrderByDescending(d => d.Rarity).ThenByDescending(d => d.Price).First().Id, all); return w.Export();
        }

        void Start()
        {
            body = ape.bodies.Cast<Renderer>().Append(ape.eyes).ToArray(); int h = 0; foreach (char c in costume) h = h * 31 + c; pose = Mathf.Abs(h) % 4; ape.SetFur(new Color(0.86f, 0.79f, 0.68f)); clothes.Wear(Outfit(costume)); look = transform.rotation; floor = transform.position + Vector3.down * 0.19f; /* apes have no legs of their own: it sits */ next = Time.time + 0.6f; Stand(0.1f);
        }
        void Stand(float dt)
        {
            float t = Time.time * 0.9f + pose * 2f; Quaternion turn = transform.rotation; Vector3 At(float x, float y, float z) => floor + turn * new Vector3(x, y, z); float sway = Mathf.Sin(t) * 0.008f; Vector3 left = At(-0.34f, 0.44f + sway, 0.13f), right = At(0.34f, 0.44f + sway, 0.13f); Quaternion l = turn * Quaternion.Euler(55f, 25f, 0f), r = turn * Quaternion.Euler(55f, -25f, 0f);
            if (pose == 1) { right = At(0.40f + Mathf.Sin(t * 3.2f) * 0.05f, 0.98f, 0.16f); r = turn * Quaternion.Euler(-70f, 0f, Mathf.Sin(t * 3.2f) * 12f); } else if (pose == 2) { left = At(-0.46f, 0.66f, 0.20f); right = At(0.46f, 0.66f, 0.20f); l = turn * Quaternion.Euler(10f, -40f, 60f); r = turn * Quaternion.Euler(10f, 40f, -60f); } else if (pose == 3) { left = At(-0.26f, 0.38f, 0.02f); right = At(0.32f, 0.74f, 0.30f); r = turn * Quaternion.Euler(-10f, 0f, -80f); }
            ape.Show(new RigSnapshot { Time = Time.time, Head = At(0f, 0.80f + sway, 0.02f), HeadRotation = look, Left = left, Right = right, LeftRotation = l, RightRotation = r, Face = pose == 1 ? Expression.Happy : Expression.Neutral }, dt);
        }
        void Update()
        {
            owed += Time.deltaTime; var eye = Camera.main; if (eye == null) return; Vector3 to = eye.transform.position - floor; float d = to.magnitude;
            if (Time.time > next) { next = Time.time + 0.3f; bool want = d < (shown ? range + 1.5f : range); if (want != shown) { shown = want; foreach (var r in body) if (r != null) r.enabled = want; clothes.SetVisible(want); } }
            if (!shown || owed < (d < 5f ? 0.014f : d < 9f ? 0.04f : 0.09f)) return; Vector3 flat = to - Vector3.up * 0.8f; Quaternion goal = transform.rotation; if (d < 4.5f && Vector3.Angle(transform.forward, new Vector3(flat.x, 0f, flat.z)) < 65f) goal = Quaternion.LookRotation(flat); look = Quaternion.Slerp(look, goal, 1f - Mathf.Exp(-owed * 3f)); Stand(owed); owed = 0f;
        }
    }
}
