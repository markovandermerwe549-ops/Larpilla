using System.Globalization;
using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Fishing;
using Larpilla.GameModes;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Maps
{
    /// <summary>
    /// The way into a game, in the Hall. Walk in and you are on your way. The board beside it says who is in there right
    /// now, what it pays, and how you have done so far. There is one for every game that exists, and none for any other.
    /// </summary>
    public sealed class ModeGate : MonoBehaviour
    {
        public byte place; public Vector2 size = new Vector2(3.3f, 2.7f); public string title = ""; [Tooltip("The board hangs on the reader's left instead of the right.")] public bool left; public Renderer pane;
        LarpText line, name_, who, about, mine; bool inside, armed; float next; static string N(long v) => v.ToString("#,0", CultureInfo.InvariantCulture);

        void Start()
        {
            name_ = LarpText.Create(transform, title, new Vector3(0f, size.y - 0.34f, 0.10f), 0.42f, Palette.Bone, Align.Centre, Face.Title, size.x * 0.94f); line = LarpText.Create(transform, "", new Vector3(0f, size.y * 0.52f, 0.12f), 0.20f, Palette.Hazard, Align.Centre, Face.Title, size.x * 0.9f);
            var board = new GameObject("Board").transform; board.SetParent(transform, false); board.gameObject.layer = gameObject.layer; board.localPosition = UiKit.At(new Vector3((left ? -1f : 1f) * (size.x * 0.5f + 1.95f), 2.36f, -0.30f)); const float w = 1.62f, h = 1.56f;
            UiKit.AddSlab(board, new Vector3(0f, 0f, -0.02f), new Vector3(w, h, 0.04f), Palette.Ink, 0.5f); LarpText.Create(board, title, new Vector3(0f, h * 0.5f - 0.15f, 0.002f), 0.150f, Palette.Bone, Align.Centre, Face.Title, w * 0.9f); who = LarpText.Create(board, "", new Vector3(0f, h * 0.5f - 0.33f, 0.002f), 0.085f, Palette.Hazard, Align.Centre, Face.Title, w * 0.92f);
            about = LarpText.Create(board, "", new Vector3(0f, h * 0.5f - 0.62f, 0.002f), 0.066f, Palette.Bone, Align.Centre, Face.Body, w * 0.92f); UiKit.AddSlab(board, new Vector3(0f, -h * 0.095f, 0f), new Vector3(w * 0.88f, 0.012f, 0.004f), Palette.Teal, 1f); LarpText.Create(board, "YOU SO FAR", new Vector3(0f, -h * 0.095f - 0.09f, 0.002f), 0.070f, Palette.Teal, Align.Centre, Face.Title); mine = LarpText.Create(board, "", new Vector3(0f, -h * 0.095f - 0.34f, 0.002f), 0.066f, Palette.Bone, Align.Centre, Face.Body, w * 0.92f);
        }
        void Update()
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null) return; Vector3 q = transform.InverseTransformPoint(p.Body.HeadPosition); bool now = Mathf.Abs(q.x) < size.x * 0.5f && q.y > -0.2f && q.y < size.y && q.z < 0.30f && q.z > -0.9f; if (!now && q.sqrMagnitude > 4f) armed = true;
            if (now && !inside && armed) { armed = false; Sfx.Play2D("grid_out", 0.6f); Travel.To(place); } inside = now; if (Time.time < next || q.sqrMagnitude > 900f) return; next = Time.time + 0.3f; var c = Savings.Career;
            bool grid = place == Places.Grid, going = grid ? Arena.GridPresenter.OnTheWay : Travel.OnTheWay && Travel.Wanted == place; float part = grid ? Arena.GridPresenter.Loading : Travel.Loading; line.Text = !going ? "" : part < 1f ? $"LOADING {part * 100f:0}%" : "HERE WE GO"; int n = grid ? GridView.Inside : Table.Client != null ? Table.Client.InPlace(place) : 0;
            who.Text = n == 0 ? "NOBODY IN THERE YET" : n == 1 ? "1 PLAYER IN THERE NOW" : n + " PLAYERS IN THERE NOW";
            about.Text = grid ? "BETA. EVERYBODY GETS A PISTOL.\nFIRST TO 15 POINTS WINS.\nPAYS 6 BUX FOR A HIT, 60 FOR A WIN\nAND 20 FOR PLAYING" : FishBook.Shipped.Real + " KINDS OF FISH, DAY AND NIGHT.\nCAST, WAIT, PULL, WIND.\nPAYS WHAT THE FISH WEIGHS,\nAND 30 COINS ARE HIDDEN A DAY";
            mine.Text = grid ? $"{N(c[Stat.GridWins])} WINS IN {N(c[Stat.GridGames])} GAMES\n{N(c[Stat.GridDowns])} KNOCKED OUT\n{N(c[Stat.CardboardHit])} CARDBOARD APES" : $"{N(c[Stat.FishCaught])} FISH, {N(c[Stat.SpeciesFound])} OF {FishBook.Shipped.Real} KINDS\nBIGGEST: {FishBook.Weight((int)c[Stat.HeaviestGrams])}\n{N(c[Stat.Legendary])} LEGENDARY";
        }
    }
}
