using Larpilla.GameModes;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>Big buttons, one per mode this map can hold. Alone or as a private host they switch at once; in public rooms they vote.</summary>
    public sealed class ModeBoard : MonoBehaviour
    {
        public Vector2 size = new Vector2(1.5f, 1.1f);
        /// <summary>Votes in a public room: mode, votes, votes needed. Set by the network.</summary>
        public static (GameModeId mode, int votes, int needed)? Ballot;

        static readonly GameModeId[] Offered = { GameModeId.Casual, GameModeId.Infection, GameModeId.Tag, GameModeId.FreezeTag, GameModeId.Hunt, GameModeId.HideAndSeek, GameModeId.FloorIsLava, GameModeId.Sandbox };
        readonly UiKit.Button[] buttons = new UiKit.Button[Offered.Length];
        LarpText title, status;
        float next;

        void Start()
        {
            UiKit.AddSlab(transform, new Vector3(0, 0, -0.02f), new Vector3(size.x, size.y, 0.03f), Palette.Ink, 0.5f);
            title = LarpText.Create(transform, "WHAT ARE WE PLAYING?", new Vector3(0f, size.y * 0.42f, 0.002f), size.y * 0.058f, Palette.Bone, Align.Centre, Face.Title, size.x * 0.94f);
            status = LarpText.Create(transform, "", new Vector3(0f, -size.y * 0.435f, 0.002f), size.y * 0.036f, Palette.Hazard, Align.Centre, Face.Body, size.x * 0.94f);
            for (int i = 0; i < Offered.Length; i++)
            {
                var id = Offered[i]; var at = new Vector3((i % 2 == 0 ? -1f : 1f) * size.x * 0.24f, size.y * (0.245f - i / 2 * 0.180f), 0f);
                buttons[i] = UiKit.AddButton(transform, ModeView.Title(id), at, new Vector2(size.x * 0.45f, size.y * 0.155f), Palette.Steel, () => { ModeView.Choose(id); next = 0f; }, size.y * 0.054f);
            }
        }

        void Update()
        {
            if (Time.time < next || Camera.main == null || (Camera.main.transform.position - transform.position).sqrMagnitude > 200f) return;
            next = Time.time + 0.25f;
            for (int i = 0; i < Offered.Length; i++) UiKit.Paint(buttons[i].Face, ModeView.Mode == Offered[i] ? Palette.Teal : Ballot.HasValue && Ballot.Value.mode == Offered[i] ? Palette.Hazard : Palette.Steel);
            status.Text = Ballot.HasValue ? $"{Ballot.Value.votes} OF {Ballot.Value.needed} VOTES FOR {ModeView.Title(Ballot.Value.mode)}" : ModeView.Phase switch
            {
                RoundPhase.Waiting => "WAITING FOR ANOTHER PLAYER", RoundPhase.Countdown => $"STARTING IN {Mathf.CeilToInt(ModeView.Remaining)}", RoundPhase.Results => "ROUND OVER",
                RoundPhase.Playing => ModeView.Remaining >= 0f ? $"ROUND {ModeView.Round}   {ModePresenter.Clock(ModeView.Remaining)}" : "FREE PLAY", _ => ""
            };
        }
    }
}
