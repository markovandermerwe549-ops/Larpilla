using Larpilla.Audio;
using Larpilla.Maps;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Cosmetics
{
    /// <summary>A plinth in the Prop Dept: the real item turning slowly, its name, and buttons to try it and wear it.</summary>
    public sealed class ShopStand : MonoBehaviour
    {
        [Tooltip("First item shown. Stands step through the whole catalogue from there.")] public int index;
        [Tooltip("Centre of the display, above the plinth.")] public Transform pivot;
        const float ItemSize = 0.46f;

        LarpText title, note;
        UiKit.Button wear;
        CosmeticPiece piece;
        int at;

        CosmeticDef Item => CosmeticCatalog.All[at];

        void Start()
        {
            at = index % CosmeticCatalog.All.Length;
            var card = new GameObject("Card").transform; card.SetParent(transform, false); card.localPosition = new Vector3(0f, -0.02f, 0.40f); card.localRotation = Quaternion.Euler(-32f, 0f, 0f);
            UiKit.AddSlab(card, new Vector3(0f, 0f, -0.012f), new Vector3(0.56f, 0.24f, 0.02f), Palette.Ink, 0.5f);
            title = LarpText.Create(card, "", new Vector3(0f, 0.080f, 0.002f), 0.036f, Palette.Bone, Align.Centre, Face.Title, 0.52f);
            note = LarpText.Create(card, "", new Vector3(0f, 0.034f, 0.002f), 0.020f, Palette.Hazard, Align.Centre, Face.Body, 0.52f);
            UiKit.AddButton(card, "<", new Vector3(-0.23f, -0.055f, 0f), new Vector2(0.07f, 0.075f), Palette.Steel, () => Step(-1), 0.036f);
            UiKit.AddButton(card, ">", new Vector3(0.23f, -0.055f, 0f), new Vector2(0.07f, 0.075f), Palette.Steel, () => Step(1), 0.036f);
            UiKit.AddButton(card, "TRY", new Vector3(-0.10f, -0.055f, 0f), new Vector2(0.15f, 0.075f), Palette.Steel, Try);
            wear = UiKit.AddButton(card, "WEAR", new Vector3(0.09f, -0.055f, 0f), new Vector2(0.18f, 0.075f), Palette.Teal, Wear);
            Closet.Changed += Label; Services.Account.Changed += Label; Show();
        }
        void OnDestroy() { Closet.Changed -= Label; Services.Account.Changed -= Label; }

        void Step(int by) { at = (at + by + CosmeticCatalog.All.Length) % CosmeticCatalog.All.Length; Show(); }
        static CosmeticMount Mount => LocalPlayer.Instance != null ? LocalPlayer.Instance.GetComponentInChildren<CosmeticMount>() : null;
        void Try() { if (Mount != null) { Mount.TryOn(Item.Id); Sfx.Play("cloth", transform.position, 0.8f, 1f, 6f); } }
        void Wear()
        {
            if (Closet.Toggle(Item.Id)) Sfx.Play("cloth", transform.position, 0.9f, 1f, 6f);
            else Sfx.Play("denied", transform.position, 0.7f, 1f, 6f);
            Label();
        }

        void Label()
        {
            bool open = Closet.Unlocks.Has(Item.Unlock), on = Closet.Mine.IsWearing(Item.Id);
            title.Text = Item.Name; note.Text = open ? Item.Slot.ToString().ToUpperInvariant() : Hint(Item.Unlock); note.Color = open ? Palette.Phosphor : Palette.Hazard;
            wear.Set(!open ? "LOCKED" : on ? "TAKE OFF" : "WEAR", !open ? Palette.Steel : on ? Palette.Alarm : Palette.Teal);
        }

        public static string Hint(UnlockRule rule) => rule switch
        {
            UnlockRule.CrowsNest => "CLIMB TO THE TOP OF THE WALL",
            UnlockRule.GoldenBanana => "IT SITS UNDER THE BIG PIPE",
            UnlockRule.InfectionSurvivor => "WIN A ROUND OF INFECTION",
            UnlockRule.Staff => "MADE FOR THE PEOPLE WHO MAKE THIS",
            _ => ""
        };

        void Show()
        {
            Label();
            if (piece != null) Destroy(piece.gameObject);
            var prefab = CosmeticMount.Load(Item.Id); if (prefab == null) return;
            pivot.localRotation = Quaternion.identity; piece = Instantiate(prefab, pivot); piece.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); piece.transform.localScale = Vector3.one;
            var b = new Bounds(); bool any = false; foreach (var r in piece.renderers) { if (r == null) continue; if (any) b.Encapsulate(Size(r)); else { b = Size(r); any = true; } }
            if (!any) return;
            float k = Mathf.Min(1.4f, ItemSize / Mathf.Max(0.05f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z))));
            piece.transform.localScale = Vector3.one * k; piece.transform.localPosition = -pivot.InverseTransformPoint(b.center) * k;
            var lit = piece.gameObject.AddComponent<ProbeLit>(); lit.renderers = piece.renderers; lit.still = true; if (piece.Legs != null) lit.Block.SetColor("_FurColor", PlayerProfile.Current.Fur);
        }

        /// <summary>Anything that bends carries an oversized box, so it is never culled by mistake. On a stand its real size counts.</summary>
        static Bounds Size(Renderer r)
        {
            if (!(r is SkinnedMeshRenderer s) || s.sharedMesh == null) return r.bounds;
            Bounds m = s.sharedMesh.bounds, b = new Bounds(s.transform.TransformPoint(m.center), Vector3.zero);
            for (int i = 0; i < 8; i++) b.Encapsulate(s.transform.TransformPoint(m.center + Vector3.Scale(m.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
            return b;
        }

        void Update() { if (pivot != null) pivot.localRotation = Quaternion.Euler(0f, Time.time * 28f, 0f); }
    }
}
