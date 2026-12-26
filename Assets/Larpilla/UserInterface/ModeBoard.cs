using Larpilla.Computer;
using Larpilla.GameModes;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>Ten big buttons, one per mode. Alone or as a private host they switch at once; in public rooms they vote.</summary>
    public sealed class ModeBoard : MonoBehaviour
    {
        public Vector2 size = new Vector2(1.5f, 1.1f);
        /// <summary>Votes in a public room: mode, votes, votes needed. Set by the network.</summary>
        public static (GameModeId mode, int votes, int needed)? Ballot;

        readonly UiKit.Button[] buttons = new UiKit.Button[10];
        LarpText title, status;
        float next;

        void Start()
        {
            UiKit.AddSlab(transform, new Vector3(0, 0, -0.02f), new Vector3(size.x, size.y, 0.03f), Palette.Ink, 0.5f);
            title = LarpText.Create(transform, "WHAT ARE WE PLAYING?", new Vector3(0f, size.y * 0.42f, 0.002f), size.y * 0.058f, Palette.Bone, Align.Centre, Face.Title, size.x * 0.94f);
            status = LarpText.Create(transform, "", new Vector3(0f, -size.y * 0.435f, 0.002f), size.y * 0.036f, Palette.Hazard, Align.Centre, Face.Body, size.x * 0.94f);
            for (int i = 0; i < 10; i++)
            {
                var id = (GameModeId)i; var at = new Vector3((i % 2 == 0 ? -1f : 1f) * size.x * 0.24f, size.y * (0.27f - i / 2 * 0.145f), 0f);
                buttons[i] = UiKit.AddButton(transform, Terminal.ModeName(id), at, new Vector2(size.x * 0.45f, size.y * 0.125f), Palette.Steel, () => { ModeView.Choose(id); next = 0f; }, size.y * 0.046f);
            }
        }

        void Update()
        {
            if (Time.time < next || Camera.main == null || (Camera.main.transform.position - transform.position).sqrMagnitude > 200f) return;
            next = Time.time + 0.25f;
            for (int i = 0; i < 10; i++) UiKit.Paint(buttons[i].Face, (int)ModeView.Mode == i ? Palette.Teal : Ballot.HasValue && (int)Ballot.Value.mode == i ? Palette.Hazard : Palette.Steel);
            status.Text = Ballot.HasValue ? $"{Ballot.Value.votes} OF {Ballot.Value.needed} VOTES FOR {Terminal.ModeName(Ballot.Value.mode)}" : ModeView.Phase switch
            {
                RoundPhase.Waiting => "WAITING FOR ANOTHER PLAYER", RoundPhase.Countdown => $"STARTING IN {Mathf.CeilToInt(ModeView.Remaining)}", RoundPhase.Results => "ROUND OVER",
                RoundPhase.Playing => ModeView.Remaining >= 0f ? $"ROUND {ModeView.Round}   {ModePresenter.Clock(ModeView.Remaining)}" : "FREE PLAY", _ => ""
            };
        }
    }
}
