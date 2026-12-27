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
        UiKit.Button go, fish; LarpText status, lake; float next; public UiKit.Button FishButton => fish; public UiKit.Button GridButton => go;

        void Start()
        {
            float w = size.x, h = size.y; UiKit.AddSlab(transform, new Vector3(0, 0, -0.02f), new Vector3(w, h, 0.03f), Palette.Ink, 0.5f);
            if (leave) { LarpText.Create(transform, "THE GRID", new Vector3(-w * 0.13f, h * 0.35f, 0.002f), h * 0.13f, Palette.Bone, Align.Centre, Face.Title); Tag(new Vector3(w * 0.31f, h * 0.35f, 0f), h * 0.085f); }
            else
            {
                LarpText.Create(transform, "WHERE TO?", new Vector3(0f, h * 0.425f, 0.002f), h * 0.090f, Palette.Bone, Align.Centre, Face.Title); fish = UiKit.AddButton(transform, "FISHING", new Vector3(0f, -h * 0.215f, 0f), new Vector2(w * 0.92f, h * 0.285f), Palette.Teal, () => { Travel.To(Places.Lake); next = 0f; }, h * 0.185f); Tag(new Vector3(w * 0.345f, -h * 0.115f, 0.020f), h * 0.050f, "NEW");
                lake = LarpText.Create(transform, "", new Vector3(0f, -h * 0.420f, 0.002f), h * 0.050f, Palette.Hazard, Align.Centre, Face.Body, w * 0.94f);
            }
            go = leave ? UiKit.AddButton(transform, "GO HOME", new Vector3(0f, -h * 0.02f, 0f), new Vector2(w * 0.86f, h * 0.36f), Palette.Teal, () => GridPresenter.Travel(false), h * 0.17f) : UiKit.AddButton(transform, "GRID", new Vector3(0f, h * 0.200f, 0f), new Vector2(w * 0.92f, h * 0.285f), Palette.Teal, () => { if (!GridPresenter.OnTheWay) GridPresenter.Travel(true); next = 0f; }, h * 0.215f); if (!leave) Tag(new Vector3(w * 0.345f, h * 0.300f, 0.020f), h * 0.050f, "BETA");
            status = LarpText.Create(transform, "", new Vector3(0f, -h * (leave ? 0.36f : 0.004f), 0.002f), h * (leave ? 0.075f : 0.050f), Palette.Hazard, Align.Centre, Face.Body, w * 0.94f);
        }
        void Tag(Vector3 at, float text, string what = "BETA") { UiKit.AddSlab(transform, at, new Vector3(text * 3.7f, text * 1.75f, 0.012f), Palette.Hazard, 0.9f); LarpText.Create(transform, what, at + new Vector3(0f, 0f, 0.008f), text, Palette.Ink, Align.Centre, Face.Title); }

        static string Crowd(int n) => n == 0 ? "NOBODY IS THERE YET" : n == 1 ? "1 PLAYER IS THERE" : n + " PLAYERS ARE THERE";
        void Update()
        {
            if (Time.time < next || Camera.main == null || (Camera.main.transform.position - transform.position).sqrMagnitude > 200f) return; next = Time.time + 0.15f;
            if (leave) { status.Text = "CARDBOARD APES HIT: " + Shooter.Knocked; return; }
            bool going = GridPresenter.OnTheWay, away = Travel.OnTheWay && Travel.Wanted == Places.Lake; UiKit.Paint(go.Face, going ? Palette.Steel : Palette.Teal, 0.6f); UiKit.Paint(fish.Face, away ? Palette.Steel : Palette.Teal, 0.6f);
            status.Text = going ? (GridPresenter.Loading < 1f ? $"LOADING {GridPresenter.Loading * 100f:0}%" : "HERE WE GO") : "YOU GET A GUN.  " + Crowd(GridView.Inside); lake.Text = away ? (Travel.Loading < 1f ? $"LOADING {Travel.Loading * 100f:0}%" : "HERE WE GO") : FishBook.Shipped.Real + " KINDS OF FISH.  " + Crowd(Table.Client != null ? Table.Client.InPlace(Places.Lake) : 0);
        }
    }
}
