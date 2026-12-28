using System;
using System.Collections.Generic;
using Larpilla.Arena;
using Larpilla.Audio;
using Larpilla.Cosmetics;
using Larpilla.Fishing;
using Larpilla.GameModes;
using Larpilla.Player;
using Larpilla.Room;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>
    /// A small board that swings up from the left wrist (or in front of a desktop player). The things you need in a
    /// hurry: go home, leave, mute everyone, turn comfort settings.
    /// </summary>
    public sealed class WristMenu : MonoBehaviour
    {
        public LocalPlayer player;

        Transform board; LarpText title, info, purse; readonly List<(UiKit.Button b, Func<string> text)> live = new List<(UiKit.Button, Func<string>)>();
        bool open, opening; Vector3 ahead = Vector3.forward; float shown, next;
        public bool IsOpen => open;

        void OnEnable() { if (player != null) player.MenuPressed += Toggle; }
        void OnDisable() { if (player != null) player.MenuPressed -= Toggle; }
        public void Toggle() { if (board == null) Build(); open = !open; opening = open; Sfx.Play2D(open ? "menu_open" : "menu_close", 0.6f); }

        static GameSettings S => PlayerProfile.Current.settings;
        void Build()
        {
            board = new GameObject("Board").transform; board.SetParent(transform, false); board.gameObject.layer = gameObject.layer;
            UiKit.AddSlab(board, new Vector3(0, -0.0355f, -0.012f), new Vector3(0.34f, 0.5560f, 0.02f), Palette.Ink, 0.55f);
            title = LarpText.Create(board, "LARPILLA", new Vector3(0f, 0.214f, 0.002f), 0.030f, Palette.Teal, Align.Centre, Face.Title); LarpText.Create(board, "VERY EARLY BETA " + Application.version, new Vector3(0f, 0.190f, 0.002f), 0.0135f, Palette.Hazard); info = LarpText.Create(board, "", new Vector3(0f, 0.168f, 0.002f), 0.0155f, Palette.Bone, Align.Centre, Face.Body, 0.32f);
            purse = LarpText.Create(board, "", new Vector3(0f, 0.1475f, 0.002f), 0.0165f, Palette.Teal, Align.Centre, Face.Title); int i = 0;
            void Add(Func<string> text, Color c, Action act, bool wide = false) { var at = new Vector3(wide ? 0f : i % 2 == 0 ? -0.082f : 0.082f, 0.111f - i / 2 * 0.0505f, 0f); i += wide ? 2 : 1; live.Add((UiKit.AddButton(board, text(), at, new Vector2(wide ? 0.319f : 0.155f, 0.044f), c, () => { act(); next = 0f; }, 0.0165f), text)); }
            Add(() => Services.Session.InRoom ? "LEAVE ROOM" : Services.Session.IsBusy ? "JOINING..." : "JOIN PUBLIC", Palette.Teal, () => { if (Services.Session.InRoom) Services.Session.Leave(); else if (!Services.Session.IsBusy) Services.Session.JoinPublic(); });
            Add(() => GridView.Local.InGrid ? "LEAVE GRID" : "GO HOME", Palette.Teal, () => { Travel.To(Places.Home); Toggle(); });
            Add(() => GridPresenter.OnTheWay && GridPresenter.Loading < 1f ? $"LOADING {GridPresenter.Loading * 100f:0}%" : "GRID (BETA)", Palette.Hazard, () => { if (!GridPresenter.Wanted) GridPresenter.Travel(true); Toggle(); });
            Add(() => Travel.OnTheWay && Travel.Wanted == Places.Lake && Travel.Loading < 1f ? $"LOADING {Travel.Loading * 100f:0}%" : Angler.Allowed ? Angler.One != null && Angler.One.Out ? "PUT ROD AWAY" : "TAKE MY ROD" : "FISHING", Palette.Hazard, () => { if (!Angler.Allowed) Travel.To(Places.Lake); else if (Angler.One.Out) Angler.One.PutAway(); else Angler.One.Take(S.leftHanded); Toggle(); });
            Add(() => Travel.OnTheWay && Travel.Wanted == Places.Plaza && Travel.Loading < 1f ? $"LOADING {Travel.Loading * 100f:0}%" : "PLAZA", Palette.Hazard, () => { Travel.To(Places.Plaza); Toggle(); });
            Add(() => "CAMERA", Palette.Hazard, () => { if (Capture.CameraPad.Instance != null) Capture.CameraPad.Instance.Summon(); Toggle(); });
            Add(() => S.hearOthers ? "MUTE EVERYONE" : "HEAR EVERYONE", Palette.Steel, () => { S.hearOthers = !S.hearOthers; PlayerProfile.Touch(); });
            Add(() => Closet.HasLegs ? "LEGS ON" : "LEGS OFF", Palette.Steel, () => Closet.Toggle(CosmeticCatalog.Legs));
            Add(() => "MIC " + (S.micMode == MicMode.Off ? "OFF" : Services.Session.InRoom && Services.Voice.Status != "VOICE ON" ? "BLOCKED" : S.micMode == MicMode.Open ? "OPEN" : "HOLD A"), Palette.Steel, () => { S.micMode = (MicMode)(((int)S.micMode + 1) % 3); PlayerProfile.Touch(); });
            Add(() => "TURN " + (S.turnMode == TurnMode.Snap ? S.TurnDegrees + " SNAP" : S.turnMode == TurnMode.Smooth ? "SMOOTH" : "OFF"), Palette.Steel, () => { S.turnMode = (TurnMode)(((int)S.turnMode + 1) % 3); PlayerProfile.Touch(); });
            Add(() => S.easyFishing ? "EASY FISHING ON" : "EASY FISHING OFF", Palette.Steel, () => { S.easyFishing = !S.easyFishing; PlayerProfile.Touch(); });
            Add(() => S.leftHanded ? "LEFT-HANDED" : "RIGHT-HANDED", Palette.Steel, () => { S.leftHanded = !S.leftHanded; PlayerProfile.Touch(); });
            Add(() => "COMFORT " + S.vignette, Palette.Steel, () => { S.vignette = (S.vignette + 3) % 12 > 9 ? 0 : (S.vignette + 3) % 12; PlayerProfile.Touch(); });
            Add(() => S.personalSpace == 0 ? "SPACE OFF" : "SPACE " + S.personalSpace * 10 + " CM", Palette.Steel, () => { S.personalSpace = (S.personalSpace + 2) % 12 > 10 ? 0 : (S.personalSpace + 2) % 12; PlayerProfile.Touch(); });
            Add(() => "SOUND " + S.effectsVolume, Palette.Steel, () => { S.effectsVolume = (S.effectsVolume + 1) % 10; PlayerProfile.Touch(); }); Add(() => "MUSIC " + S.musicVolume, Palette.Steel, () => { S.musicVolume = (S.musicVolume + 1) % 10; PlayerProfile.Touch(); });
            Add(() => Savings.Career.PetOn == 0 ? "TAKE MY PET" : "PET STAYS HOME", Palette.Steel, () => { var c = Savings.Career; c.TakePet(c.PetOn == 0 ? c.LastPet : (byte)0); }); Add(() => "QUIT GAME", Palette.Alarm, Application.Quit);
            board.localScale = Vector3.zero;
        }

        void LateUpdate()
        {
            if (board == null || player.Body == null) return;
            shown = Mathf.MoveTowards(shown, open ? 1f : 0f, Time.deltaTime * 7f); board.gameObject.SetActive(shown > 0.01f); if (shown <= 0.01f) return;
            Transform eye = player.eyes.transform; Vector3 at;
            if (player.IsVR) { Vector3 hand = player.Body.Left.Position; at = hand + (eye.position - hand).normalized * 0.05f + Vector3.up * 0.20f; }
            else { if (opening || Vector3.Angle(ahead, eye.forward) > 55f) ahead = eye.forward; opening = false; at = eye.position + ahead * 0.52f - Vector3.up * 0.02f; } // stays put while the mouse looks for a button
            board.position = Vector3.Lerp(board.position, at, shown < 1f ? 1f : 1f - Mathf.Exp(-Time.deltaTime * 14f)); board.rotation = Quaternion.LookRotation(eye.position - board.position, Vector3.up); board.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, shown);
            if (Time.time < next) return;
            next = Time.time + 0.3f; foreach (var (b, text) in live) b.Label.Text = text();
            var room = Services.Session; purse.Text = "LEVEL " + Savings.Career.Level + "   " + Savings.Career.Bank.Balance.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture) + " LARPBUX"; info.Text = room.InRoom ? $"{(room.IsPrivate ? "ROOM " + room.Code : "PUBLIC")}  {room.PlayerCount}/{room.MaxPlayers}  {room.Ping} MS" : room.Status;
        }
    }
}
