using System.Collections.Generic;
using Larpilla.GameModes;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>Who is here, how they are doing, and what you can do about them: mute, block, report, or remove.</summary>
    public sealed class Scoreboard : MonoBehaviour
    {
        public Vector2 size = new Vector2(2f, 1.4f);
        const int Rows = 8;
        static readonly string[] Reasons = { "BULLYING", "HATE", "CHEATING", "BAD NAME", "OTHER" };

        sealed class Row { public Transform root; public LarpText name, info; public MeshRenderer swatch; public UiKit.Button mute, block, report, remove; public readonly List<UiKit.Button> reasons = new List<UiKit.Button>(); public RosterEntry who; public bool used, asking; }
        readonly Row[] rows = new Row[Rows];
        LarpText header, footer; UiKit.Button more;
        int page; float next;

        void Start()
        {
            UiKit.AddSlab(transform, new Vector3(0, 0, -0.02f), new Vector3(size.x, size.y, 0.03f), Palette.Ink, 0.5f);
            header = LarpText.Create(transform, "", new Vector3(-size.x * 0.47f, size.y * 0.44f, 0.002f), 0.055f, Palette.Bone, Align.Left, Face.Title);
            footer = LarpText.Create(transform, "", new Vector3(-size.x * 0.47f, -size.y * 0.455f, 0.002f), 0.030f, Palette.Card, Align.Left);
            more = UiKit.AddButton(transform, "MORE", new Vector3(size.x * 0.42f, size.y * 0.435f, 0f), new Vector2(0.20f, 0.075f), Palette.Steel, () => { page++; next = 0; });
            float h = size.y * 0.8f / Rows;
            for (int i = 0; i < Rows; i++)
            {
                var r = rows[i] = new Row(); r.root = new GameObject("Row " + i).transform; r.root.SetParent(transform, false); r.root.gameObject.layer = gameObject.layer; r.root.localPosition = new Vector3(0f, size.y * 0.355f - h * i, 0f);
                r.swatch = UiKit.AddSlab(r.root, new Vector3(-size.x * 0.455f, 0f, 0.002f), new Vector3(h * 0.62f, h * 0.62f, 0.012f), Palette.Teal, 0.6f);
                r.name = LarpText.Create(r.root, "", new Vector3(-size.x * 0.40f, 0f, 0.002f), h * 0.42f, Palette.Bone, Align.Left); r.info = LarpText.Create(r.root, "", new Vector3(-size.x * 0.05f, 0f, 0.002f), h * 0.30f, Palette.Card, Align.Left);
                var b = new Vector2(size.x * 0.115f, h * 0.72f); float x = size.x * 0.145f, dx = size.x * 0.123f; var row = r;
                r.mute = UiKit.AddButton(r.root, "MUTE", new Vector3(x, 0, 0), b, Palette.Steel, () => { Services.Roster.SetMuted(row.who.AccountId, !row.who.Muted); next = 0; }, h * 0.27f);
                r.block = UiKit.AddButton(r.root, "BLOCK", new Vector3(x + dx, 0, 0), b, Palette.Steel, () => { Services.Roster.SetBlocked(row.who.AccountId, !row.who.Blocked); next = 0; }, h * 0.27f);
                r.report = UiKit.AddButton(r.root, "REPORT", new Vector3(x + dx * 2, 0, 0), b, Palette.Steel, () => { row.asking = !row.asking; next = 0; }, h * 0.27f);
                r.remove = UiKit.AddButton(r.root, "KICK", new Vector3(x - dx, 0, 0), b, Palette.Alarm, () => { Services.Roster.Remove(row.who.Id); next = 0; }, h * 0.27f);
                for (int k = 0; k < Reasons.Length; k++) { int reason = k; r.reasons.Add(UiKit.AddButton(r.root, Reasons[k], new Vector3(-size.x * 0.10f + k * size.x * 0.13f, 0, 0.004f), new Vector2(size.x * 0.122f, h * 0.72f), Palette.Alarm, () => { Services.Roster.Report(row.who.AccountId, (ReportReason)reason); row.asking = false; row.report.Set("SENT", Palette.Teal); next = Time.time + 2f; }, h * 0.23f)); }
            }
            Services.Roster.Changed += Soon; Services.Session.Changed += Soon;
        }
        void OnDestroy() { Services.Roster.Changed -= Soon; Services.Session.Changed -= Soon; }
        void Soon() => next = 0f;

        void Update()
        {
            if (Time.time < next || Camera.main == null || (Camera.main.transform.position - transform.position).sqrMagnitude > 400f) return;
            next = Time.time + 0.5f; Draw();
        }

        void Draw()
        {
            var room = Services.Session; var players = Services.Roster.Players; bool alone = players.Count == 0;
            header.Text = !room.InRoom ? "NOT IN A ROOM" : room.IsPrivate ? "ROOM " + room.Code : "PUBLIC ROOM"; more.Root.SetActive(players.Count > Rows);
            footer.Text = room.InRoom ? $"{room.PlayerCount}/{room.MaxPlayers} PLAYERS   PING {room.Ping} MS   {Computer.Terminal.ModeName(ModeView.Mode)}" : "USE A COMPUTER TO PLAY WITH OTHERS";
            int pages = Mathf.Max(1, (players.Count + Rows - 1) / Rows); page %= pages; bool boss = room.IsHost || Services.Account.IsModerator || Services.Account.IsStaff;
            for (int i = 0; i < Rows; i++)
            {
                var r = rows[i]; int k = page * Rows + i; r.used = k < players.Count || (alone && i == 0); r.root.gameObject.SetActive(r.used); if (!r.used) continue;
                var p = alone ? new RosterEntry { Name = PlayerProfile.Current.name, Fur = PlayerProfile.Current.Fur, IsLocal = true, Id = ModeView.LocalId } : players[k]; if (r.who.AccountId != p.AccountId) r.asking = false; r.who = p;
                UiKit.Paint(r.swatch, p.Fur, p.Talking ? 1.4f : 0.6f); r.name.Text = p.Name; r.name.Color = p.IsStaff ? Palette.Hazard : p.IsLocal ? Palette.Teal : Palette.Bone;
                r.info.Text = RoleOf(p.Id) + (p.IsHost ? "  HOST" : ""); bool other = !p.IsLocal;
                r.mute.Root.SetActive(other && !r.asking); r.block.Root.SetActive(other && !r.asking); r.report.Root.SetActive(other); r.remove.Root.SetActive(other && boss && !r.asking); r.info.gameObject.SetActive(!r.asking);
                foreach (var b in r.reasons) b.Root.SetActive(false);
                if (!other) continue;
                r.mute.Set(p.Muted ? "UNMUTE" : "MUTE", p.Muted ? Palette.Alarm : Palette.Steel); r.block.Set(p.Blocked ? "UNBLOCK" : "BLOCK", p.Blocked ? Palette.Alarm : Palette.Steel); r.report.Set(r.asking ? "CANCEL" : "REPORT", Palette.Steel);
                if (r.asking) foreach (var b in r.reasons) b.Root.SetActive(true);
            }
        }

        static string RoleOf(ulong id)
        {
            foreach (var e in ModeView.Players) if (e.Id == id) return ModeView.Mode switch
            {
                GameModeId.Casual => "", GameModeId.Sandbox => "", GameModeId.Parkour => e.Clock > 0f ? ModePresenter.Clock(e.Clock) : "NO TIME YET",
                GameModeId.Tag => (e.Role == PlayerRole.Tagger ? "IT  " : "") + ModePresenter.Clock(e.Clock),
                _ => e.Role.ToString().ToUpperInvariant() + "  " + e.Score
            };
            return "";
        }
    }
}
