using System.Collections.Generic;
using System.Linq;
using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>Reels, bobbers, boxes and bait: one turntable, a few pages.</summary>
    public sealed class TackleCounter : MonoBehaviour
    {
        static readonly (GearKind kind, string name)[] Pages = { (GearKind.Bait, "BAIT"), (GearKind.Reel, "REELS"), (GearKind.Bobber, "BOBBERS"), (GearKind.Box, "BOXES") }; public Vector2 size = new Vector2(1.8f, 0.6f);
        int page, at; float next; Transform table; GearModel shown; Gear g; LarpText name_, words, facts, purse; UiKit.Button buy, hook; readonly List<UiKit.Button> tabs = new List<UiKit.Button>(); public UiKit.Button BuyButton => buy; public UiKit.Button Next { get; private set; } public IReadOnlyList<UiKit.Button> Tabs => tabs; public Gear Shown => g;
        void Start()
        {
            float w = size.x; var b = new GameObject("Board").transform; b.SetParent(transform, false); b.localPosition = new Vector3(0f, 0.36f, -0.10f); b.localRotation = Quaternion.Euler(-10f, 0f, 0f); UiKit.AddSlab(b, new Vector3(0f, 0f, -0.018f), new Vector3(w, 0.70f, 0.028f), Palette.Ink, 0.45f);
            for (int i = 0; i < Pages.Length; i++) { int n = i; tabs.Add(UiKit.AddButton(b, Pages[i].name, new Vector3(-w * 0.375f + i * w * 0.25f, 0.285f, 0f), new Vector2(w * 0.232f, 0.080f), Palette.Steel, () => Turn(n, 0), 0.030f)); }
            table = new GameObject("Turntable").transform; table.SetParent(b, false); table.localPosition = UiKit.At(new Vector3(-w * 0.32f, -0.10f, 0.10f)); UiKit.AddSlab(b, new Vector3(-w * 0.32f, -0.045f, -0.004f), new Vector3(0.46f, 0.50f, 0.010f), Palette.Steel, 0.3f);
            name_ = LarpText.Create(b, "", new Vector3(w * 0.13f, 0.195f, 0.002f), 0.046f, Palette.Bone, Align.Centre, Face.Title, w * 0.60f); facts = LarpText.Create(b, "", new Vector3(w * 0.13f, 0.140f, 0.002f), 0.026f, Palette.Teal, Align.Centre, Face.Body, w * 0.60f); words = LarpText.Create(b, "", new Vector3(w * 0.13f, 0.098f, 0.002f), 0.021f, Palette.Bone, Align.Centre, Face.Body, w * 0.60f);
            UiKit.AddButton(b, "<", new Vector3(-w * 0.115f, -0.04f, 0f), new Vector2(0.11f, 0.13f), Palette.Steel, () => Turn(page, at - 1), 0.06f); Next = UiKit.AddButton(b, ">", new Vector3(w * 0.405f, -0.04f, 0f), new Vector2(0.11f, 0.13f), Palette.Steel, () => Turn(page, at + 1), 0.06f); buy = UiKit.AddButton(b, "", new Vector3(w * 0.145f, -0.04f, 0f), new Vector2(w * 0.40f, 0.13f), Palette.Teal, () => { Till.Press(g, transform.position, g.Kind == GearKind.Bait && g.Price > 0 ? 10 : 1); next = 0f; }, 0.046f);
            hook = UiKit.AddButton(b, "PUT IT ON THE HOOK", new Vector3(-w * 0.32f, -0.315f, 0f), new Vector2(0.44f, 0.060f), Palette.Teal, () => { if (Savings.Use(g)) Sfx.Play("equip", transform.position, 0.7f); next = 0f; }, 0.026f);
            purse = LarpText.Create(b, "", new Vector3(w * 0.13f, -0.185f, 0.002f), 0.032f, Palette.Hazard, Align.Centre, Face.Title, w * 0.60f); LarpText.Create(b, "PRESS TWICE TO BUY", new Vector3(w * 0.13f, -0.245f, 0.002f), 0.019f, Palette.Bone); Turn(0, 0);
        }
        public void Turn(int p, int i)
        {
            var list = Gear.All.Where(x => x.Kind == Pages[p].kind).ToArray(); page = p; at = (i % list.Length + list.Length) % list.Length; g = list[at]; if (shown != null) Destroy(shown.gameObject); shown = GearModel.Make(g, table); next = 0f; if (shown == null) return;
            var r = shown.GetComponentsInChildren<Renderer>(); var box = r[0].bounds; foreach (var x in r) box.Encapsulate(x.bounds); float k = 0.30f / Mathf.Max(0.05f, Mathf.Max(box.size.x, Mathf.Max(box.size.y, box.size.z))); shown.transform.localScale = Vector3.one * k; shown.transform.localPosition = -table.InverseTransformPoint(box.center) * k + Vector3.up * 0.06f;
        }
        void Update()
        {
            if (Camera.main == null || (Camera.main.transform.position - transform.position).sqrMagnitude > 100f) return; table.localRotation = Quaternion.Euler(0f, Time.time * 40f, 0f); if (Time.time < next) return; next = Time.time + 0.3f; bool bait = g.Kind == GearKind.Bait;
            for (int i = 0; i < tabs.Count; i++) UiKit.Paint(tabs[i].Face, i == page ? Palette.Teal : Palette.Steel); name_.Text = g.Name; words.Text = g.Text; facts.Text = bait ? g.Power == 0f ? "NEVER RUNS OUT" : "YOU HAVE " + Savings.Career.Save.bait[(int)g.Power] : g.Kind == GearKind.Reel ? "WINDS " + g.Power.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " M A TURN" : ""; bool using_ = bait && Savings.Career.Save.baitOn == (int)g.Power;
            buy.Set(bait && g.Price == 0 ? "FREE" : Till.Say(g, bait ? 10 : 1), bait && g.Price == 0 ? Palette.Steel : Till.Colour(g)); bool may = bait && Till.Mine(g); if (hook.Root.activeSelf != may) hook.Root.SetActive(may); if (may) hook.Set(using_ ? "IT IS ON THE HOOK" : "PUT IT ON THE HOOK", using_ ? Palette.Steel : Palette.Teal); purse.Text = "YOU HAVE " + Savings.Career.Bank.Balance.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture) + " LARPBUX";
        }
    }
}
