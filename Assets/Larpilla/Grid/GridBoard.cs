using Larpilla.GameModes;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arena
{
    /// <summary>One big button. At home it says GRID and takes you there; in the arena it takes you back.</summary>
    public sealed class GridBoard : MonoBehaviour
    {
        public Vector2 size = new Vector2(1.7f, 1.24f);
        [Tooltip("The one that hangs in the arena.")] public bool leave;
        UiKit.Button go; LarpText status; float next;

        void Start()
        {
            float w = size.x, h = size.y; UiKit.AddSlab(transform, new Vector3(0, 0, -0.02f), new Vector3(w, h, 0.03f), Palette.Ink, 0.5f);
            if (leave) { LarpText.Create(transform, "THE GRID", new Vector3(-w * 0.13f, h * 0.35f, 0.002f), h * 0.13f, Palette.Bone, Align.Centre, Face.Title); Tag(new Vector3(w * 0.31f, h * 0.35f, 0f), h * 0.085f); }
            else { LarpText.Create(transform, "WANT TO PLAY?", new Vector3(-w * 0.13f, h * 0.40f, 0.002f), h * 0.075f, Palette.Bone, Align.Centre, Face.Title); Tag(new Vector3(w * 0.32f, h * 0.40f, 0f), h * 0.070f); LarpText.Create(transform, "YOU GET A GUN. FIRST TO " + GridRules.PointsToWin + " POINTS WINS", new Vector3(0f, -h * 0.315f, 0.002f), h * 0.046f, Palette.Bone, Align.Centre, Face.Body, w * 0.94f); }
            go = leave ? UiKit.AddButton(transform, "GO HOME", new Vector3(0f, -h * 0.02f, 0f), new Vector2(w * 0.86f, h * 0.36f), Palette.Teal, () => GridPresenter.Travel(false), h * 0.17f) : UiKit.AddButton(transform, "GRID", new Vector3(0f, h * 0.045f, 0f), new Vector2(w * 0.88f, h * 0.52f), Palette.Teal, () => { if (!GridPresenter.OnTheWay) GridPresenter.Travel(true); next = 0f; }, h * 0.34f);
            status = LarpText.Create(transform, "", new Vector3(0f, -h * (leave ? 0.36f : 0.415f), 0.002f), h * (leave ? 0.075f : 0.050f), Palette.Hazard, Align.Centre, Face.Body, w * 0.94f);
        }
        void Tag(Vector3 at, float text) { UiKit.AddSlab(transform, at, new Vector3(text * 3.7f, text * 1.75f, 0.012f), Palette.Hazard, 0.9f); LarpText.Create(transform, "BETA", at + new Vector3(0f, 0f, 0.008f), text, Palette.Ink, Align.Centre, Face.Title); }

        void Update()
        {
            if (Time.time < next || Camera.main == null || (Camera.main.transform.position - transform.position).sqrMagnitude > 200f) return; next = Time.time + 0.15f; int n = GridView.Inside;
            if (leave) { status.Text = "CARDBOARD APES HIT: " + Shooter.Knocked; return; }
            bool going = GridPresenter.OnTheWay; UiKit.Paint(go.Face, going ? Palette.Steel : Palette.Teal, 0.6f);
            status.Text = going ? (GridPresenter.Loading < 1f ? $"LOADING {GridPresenter.Loading * 100f:0}%" : "HERE WE GO") : n == 0 ? "NOBODY IS IN THERE YET" : n + (n == 1 ? " PLAYER" : " PLAYERS") + " IN THE GRID RIGHT NOW";
        }
    }
}
