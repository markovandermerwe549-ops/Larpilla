using System;
using Larpilla.Audio;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>
    /// The terms, in words anyone can read. They come up the very first time the game runs and again after every update,
    /// and nobody moves or meets anyone until they have been agreed to.
    /// </summary>
    public sealed class TermsPanel : MonoBehaviour
    {
        public LocalPlayer player;
        static readonly (string title, string text)[] Pages =
        {
            ("WHAT IS NEW", News),
            ("VERY EARLY BETA", "LARPILLA is not finished. Things will break, look odd, change or disappear, and progress may be lost.\n\nYou play it as it is, without any promise that it works."),
            ("BE KIND", "No bullying, hate, threats or slurs. No sexual content. No cheating or modded clients. LarpBux are play money: they cannot be bought, sold or exchanged.\n\nWhoever breaks this can be banned from every room by the owner. You can mute and block anyone at the board in the home room."),
            ("PLAY SAFELY", "You must be 13 or older to play LARPILLA.\n\nThe Grid is a cartoon shooting game: monkeys burst into stuffing and come right back.\n\nClear the space around you and keep the boundary on. Take breaks. Stop if you feel sick."),
            ("YOUR INFORMATION", "The game keeps your name, color, settings, fish and LarpBux on this device, and makes it a random player number, so that a role or a ban counts in every room.\n\nOnline play uses Unity's services. Others see your name and hear your microphone. Never share your real name, school or address."),
            ("ONE LAST THING", "Photos and videos you take are saved on your headset. Ask before you film friends.\n\nPress I AGREE to accept these terms and play. If you do not agree, press QUIT.")
        };

        /// <summary>What an update brought, in a few lines. Shown first, once for every version, and on the news board.</summary>
        public const string News = "THE LARPCADE! On the plaza, left of the gate. Hoops, crabs, bricks, an eel, drums, a test for your arms and a claw that does not cheat. No coins needed.\n\nA BAND ON THE ROOF! Drums, a xylophone, a piano and a gong. Everybody hears you play.\n\nThe plaza and the lake are much lighter for your headset. Everybody needs this version to meet.";
        public static string Stamp => Application.version;
        public static bool Accepted => PlayerProfile.Current.agreed == Stamp;
        /// <summary>Raised once, when the player agrees.</summary>
        public static event Action Agreed;

        Transform board; LarpText heading, body, count; UiKit.Button back, next; int page; float shown, openAt; bool leaving;
        public static int Count => Pages.Length;
        public int Page => page; public bool Open => board != null && !leaving;

        void Start() { if (Accepted) enabled = false; }

        void Build()
        {
            board = new GameObject("Terms").transform; board.SetParent(transform, false); board.gameObject.layer = gameObject.layer; const float W = 0.72f, H = 0.56f;
            UiKit.AddSlab(board, new Vector3(0f, 0f, -0.020f), new Vector3(W + 0.03f, H + 0.03f, 0.018f), Palette.Teal, 0.6f); UiKit.AddSlab(board, new Vector3(0f, 0f, -0.012f), new Vector3(W, H, 0.022f), Palette.Ink, 0.8f);
            LarpText.Create(board, "TERMS AND CONDITIONS", new Vector3(0f, 0.238f, 0.002f), 0.030f, Palette.Teal, Align.Centre, Face.Title); heading = LarpText.Create(board, "", new Vector3(0f, 0.178f, 0.002f), 0.042f, Palette.Hazard, Align.Centre, Face.Title);
            body = LarpText.Create(board, "", new Vector3(-0.320f, 0.138f, 0.002f), 0.0265f, Palette.Bone, Align.Left, Face.Body, 0.64f); body.centreVertically = false; count = LarpText.Create(board, "", new Vector3(0f, -0.150f, 0.002f), 0.020f, Palette.Card);
            back = UiKit.AddButton(board, "BACK", new Vector3(-0.235f, -0.212f, 0f), new Vector2(0.190f, 0.088f), Palette.Steel, () => { if (page == 0 || page == Pages.Length - 1) Application.Quit(); else Turn(-1); }, 0.030f); next = UiKit.AddButton(board, "NEXT", new Vector3(0.120f, -0.212f, 0f), new Vector2(0.420f, 0.088f), Palette.Teal, () => { if (page < Pages.Length - 1) Turn(1); else Agree(); }, 0.034f);
            Turn(0); board.localScale = Vector3.zero; openAt = Time.time; Sfx.Play2D("menu_open", 0.6f);
        }

        void Turn(int by)
        {
            page = Mathf.Clamp(page + by, 0, Pages.Length - 1); heading.Text = Pages[page].title; body.Text = Pages[page].text; count.Text = $"{page + 1} OF {Pages.Length}   VERSION {Stamp}"; bool last = page == Pages.Length - 1;
            bool leave = page == 0 || last; back.Set(leave ? "QUIT" : "BACK", leave ? Palette.Alarm : Palette.Steel); next.Set(last ? "I AGREE" : "NEXT", last ? Palette.Hazard : Palette.Teal); next.Label.Color = last ? Color.black : Palette.Bone;
        }

        public void Agree() { if (leaving) return; leaving = true; PlayerProfile.Current.agreed = Stamp; PlayerProfile.Touch(); PlayerProfile.SaveIfNeeded(); player.Held = false; Sfx.Play2D("win", 0.6f); Agreed?.Invoke(); }

        void LateUpdate()
        {
            if (player == null || player.Body == null || BootScreen.Showing) return; if (board == null) Build();
            if (!leaving) player.Held = true; // nothing to run into while reading
            shown = Mathf.MoveTowards(shown, leaving ? 0f : 1f, Time.deltaTime * 4f); board.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, shown); if (leaving && shown <= 0f) { Destroy(board.gameObject); enabled = false; return; }
            Transform eye = player.eyes.transform; Vector3 f = eye.forward; f.y = 0f; f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward; Vector3 want = eye.position + f * 0.56f + Vector3.down * 0.07f, to = board.position - eye.position; to.y = 0f;
            bool first = Time.time - openAt < 0.1f, lost = Vector3.Angle(to, f) > 48f || Mathf.Abs(to.magnitude - 0.56f) > 0.24f || Mathf.Abs(board.position.y - want.y) > 0.25f; if (first) board.position = want; else if (lost) chase = true; if (chase) { board.position = Vector3.Lerp(board.position, want, 1f - Mathf.Exp(-Time.deltaTime * 6f)); if ((board.position - want).magnitude < 0.03f) chase = false; }
            Vector3 look = eye.position + Vector3.down * 0.02f - board.position; board.rotation = Quaternion.LookRotation(look, Vector3.up);
        }
        bool chase;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => Agreed = null;
    }
}
