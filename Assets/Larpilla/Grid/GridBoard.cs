using Larpilla.Fishing;
using Larpilla.GameModes;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arena
{
    /// <summary>Where to? At home it has one button for every place there really is; in the arena, one that takes you back.</summary>
    public sealed class GridBoard : MonoBehaviour
    {
        public Vector2 size = new Vector2(1.7f, 1.24f);
        [Tooltip("The one that hangs in the arena.")] public bool leave;
        UiKit.Button go, fish, town; LarpText status, lake, plaza; float next; public UiKit.Button FishButton => fish; public UiKit.Button GridButton => go; public UiKit.Button PlazaButton => town;

        void Start()
        {
            float w = size.x, h = size.y; UiKit.AddSlab(transform, new Vector3(0, 0, -0.02f), new Vector3(w, h, 0.03f), Palette.Ink, 0.5f);
            if (leave) { LarpText.Create(transform, "THE GRID", new Vector3(-w * 0.13f, h * 0.35f, 0.002f), h * 0.13f, Palette.Bone, Align.Centre, Face.Title); Tag(new Vector3(w * 0.31f, h * 0.35f, 0f), h * 0.085f); }
            else
            {
                LarpText.Create(transform, "WHERE TO?", new Vector3(0f, h * 0.440f, 0.002f), h * 0.075f, Palette.Bone, Align.Centre, Face.Title); var wide = new Vector2(w * 0.92f, h * 0.200f);
                town = UiKit.AddButton(transform, "PLAZA", new Vector3(0f, Row(0), 0f), wide, Palette.Teal, () => { Travel.To(Places.Plaza); next = 0f; }, h * 0.140f); fish = UiKit.AddButton(transform, "FISHING", new Vector3(0f, Row(1), 0f), wide, Palette.Teal, () => { Travel.To(Places.Lake); next = 0f; }, h * 0.140f); Tag(new Vector3(w * 0.365f, Row(0) + h * 0.066f, 0.020f), h * 0.040f, "NEW");
                plaza = LarpText.Create(transform, "", new Vector3(0f, Row(0) - h * 0.128f, 0.002f), h * 0.044f, Palette.Hazard, Align.Centre, Face.Body, w * 0.94f); lake = LarpText.Create(transform, "", new Vector3(0f, Row(1) - h * 0.128f, 0.002f), h * 0.044f, Palette.Hazard, Align.Centre, Face.Body, w * 0.94f);
            }
            go = leave ? UiKit.AddButton(transform, "GO HOME", new Vector3(0f, -h * 0.02f, 0f), new Vector2(w * 0.86f, h * 0.36f), Palette.Teal, () => GridPresenter.Travel(false), h * 0.17f) : UiKit.AddButton(transform, "GRID", new Vector3(0f, Row(2), 0f), new Vector2(w * 0.92f, h * 0.200f), Palette.Teal, () => { if (!GridPresenter.OnTheWay) GridPresenter.Travel(true); next = 0f; }, h * 0.140f); if (!leave) Tag(new Vector3(w * 0.365f, Row(2) + h * 0.066f, 0.020f), h * 0.040f, "BETA");
            status = LarpText.Create(transform, "", new Vector3(0f, leave ? -h * 0.36f : Row(2) - h * 0.128f, 0.002f), h * (leave ? 0.075f : 0.044f), Palette.Hazard, Align.Centre, Face.Body, w * 0.94f);
        }
        void Tag(Vector3 at, float text, string what = "BETA") { UiKit.AddSlab(transform, at, new Vector3(text * 3.7f, text * 1.75f, 0.012f), Palette.Hazard, 0.9f); LarpText.Create(transform, what, at + new Vector3(0f, 0f, 0.008f), text, Palette.Ink, Align.Centre, Face.Title); }

        float Row(int i) => size.y * (0.275f - i * 0.292f);
        static string Crowd(int n) => n == 0 ? "NOBODY IS THERE YET" : n == 1 ? "1 PLAYER IS THERE" : n + " PLAYERS ARE THERE";
        void Way(UiKit.Button b, LarpText line, byte place, string text) { bool away = Travel.OnTheWay && Travel.Wanted == place; UiKit.Paint(b.Face, away ? Palette.Steel : Palette.Teal, 0.6f); line.Text = away ? (Travel.Loading < 1f ? $"LOADING {Travel.Loading * 100f:0}%" : "HERE WE GO") : text + "  " + Crowd(Table.Client != null ? Table.Client.InPlace(place) : 0); }
        void Update()
        {
            if (Time.time < next || Camera.main == null || (Camera.main.transform.position - transform.position).sqrMagnitude > 200f) return; next = Time.time + 0.15f;
            if (leave) { status.Text = "CARDBOARD APES HIT: " + Shooter.Knocked; return; }
            bool going = GridPresenter.OnTheWay; UiKit.Paint(go.Face, going ? Palette.Steel : Palette.Teal, 0.6f); Way(town, plaza, Places.Plaza, "SHOPS AND THE GAME MODE HALL."); Way(fish, lake, Places.Lake, FishBook.Shipped.Real + " KINDS OF FISH.");
            status.Text = going ? (GridPresenter.Loading < 1f ? $"LOADING {GridPresenter.Loading * 100f:0}%" : "HERE WE GO") : "YOU GET A GUN.  " + Crowd(GridView.Inside);
        }
    }
}
