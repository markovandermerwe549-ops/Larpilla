using Larpilla.Audio;
using System.Linq;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Cosmetics
{
    /// <summary>A plinth: the real item turning slowly, its name and price, and buttons to try it, buy it and wear it.</summary>
    public sealed class ShopStand : MonoBehaviour
    {
        [Tooltip("Which item of its shelf it starts with. Without a shelf it shows today's offers.")] public int index;
        [Tooltip("Slot names, like HEAD EARS. Empty: today's offers first, then everything.")] public string shelf = "";
        [Tooltip("Centre of the display, above the plinth.")] public Transform pivot;
        const float ItemSize = 0.46f;

        LarpText title, note; UiKit.Button wear, tryOn; CosmeticPiece piece; CosmeticDef[] items; int at; float next; long day;
        public CosmeticDef Item => items[at]; public UiKit.Button WearButton => wear; public UiKit.Button TryButton => tryOn;

        void Start()
        {
            var card = new GameObject("Card").transform; card.SetParent(transform, false); card.localPosition = new Vector3(0f, -0.02f, 0.40f); card.localRotation = Quaternion.Euler(-32f, 0f, 0f);
            UiKit.AddSlab(card, new Vector3(0f, 0f, -0.012f), new Vector3(0.56f, 0.24f, 0.02f), Palette.Ink, 0.5f);
            title = LarpText.Create(card, "", new Vector3(0f, 0.080f, 0.002f), 0.034f, Palette.Bone, Align.Centre, Face.Title, 0.52f);
            note = LarpText.Create(card, "", new Vector3(0f, 0.036f, 0.002f), 0.020f, Palette.Hazard, Align.Centre, Face.Body, 0.52f);
            UiKit.AddButton(card, "<", new Vector3(-0.23f, -0.055f, 0f), new Vector2(0.07f, 0.075f), Palette.Steel, () => Step(-1), 0.036f);
            UiKit.AddButton(card, ">", new Vector3(0.23f, -0.055f, 0f), new Vector2(0.07f, 0.075f), Palette.Steel, () => Step(1), 0.036f);
            tryOn = UiKit.AddButton(card, "TRY", new Vector3(-0.115f, -0.055f, 0f), new Vector2(0.13f, 0.075f), Palette.Steel, Try);
            wear = UiKit.AddButton(card, "WEAR", new Vector3(0.070f, -0.055f, 0f), new Vector2(0.21f, 0.075f), Palette.Teal, () => { CostumeTill.Press(Item, transform.position); Label(); });
            Stock(); Closet.Changed += Label; Services.Account.Changed += Label; Show();
        }
        void OnDestroy() { Closet.Changed -= Label; Services.Account.Changed -= Label; }

        void Stock() { var today = CostumeTill.Today; var slots = shelf.Split(' '); items = shelf.Length == 0 ? today.Concat(CosmeticCatalog.All.Where(d => !today.Contains(d))).ToArray() : CosmeticCatalog.All.Where(d => slots.Contains(d.Slot.ToString().ToUpperInvariant())).ToArray(); at = index % items.Length; }
        void Step(int by) { at = (at + by + items.Length) % items.Length; Show(); }
        internal static CosmeticMount Mount => LocalPlayer.Instance != null ? LocalPlayer.Instance.GetComponentInChildren<CosmeticMount>() : null;
        void Try() { if (Mount != null) { Mount.TryOn(Item.Id); Sfx.Play("cloth", transform.position, 0.8f, 1f, 6f); } }

        void Label() { title.Text = Item.Name; note.Text = CostumeTill.Kind(Item) + "   " + CostumeTill.Note(Item); note.Color = CostumeTill.KindColour(Item); wear.Set(CostumeTill.Say(Item), CostumeTill.Colour(Item)); }

        public static string Hint(UnlockRule rule) => rule switch
        {
            UnlockRule.CrowsNest => "CLIMB TO THE TOP OF THE WALL",
            UnlockRule.GoldenBanana => "IT SITS UNDER THE BIG PIPE",
            UnlockRule.GridWinner => "WIN A GAME IN THE GRID",
            UnlockRule.Staff => "MADE FOR THE PEOPLE WHO MAKE THIS",
            _ => ""
        };

        void Show() { Label(); if (piece != null) Destroy(piece.gameObject); piece = Showcase.Show(Item, pivot, ItemSize); }

        void Update()
        {
            if (pivot != null) pivot.localRotation = Quaternion.Euler(0f, Time.time * 28f, 0f); if (Time.time < next) return; next = Time.time + 0.4f; if (Camera.main == null || (Camera.main.transform.position - transform.position).sqrMagnitude > 36f) return; Label();
        }
    }
}
