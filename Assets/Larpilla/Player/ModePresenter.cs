using Larpilla.Audio;
using Larpilla.Computer;
using Larpilla.GameModes;
using Larpilla.Protocol;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Player
{
    /// <summary>
    /// Makes the rules felt: sounds, a tick in the hand, one line of text, the right face on your ape. When nobody else
    /// is around it also runs the rules itself, so parkour, lava, horror and sandbox all work alone and offline.
    /// </summary>
    public sealed class ModePresenter : MonoBehaviour
    {
        public LocalPlayer player;
        public Toast toast;
        /// <summary>Set by the network while a room is open. The local runner then stands aside.</summary>
        public static bool NetworkInCharge;

        GameMode solo;
        int seen = -1;
        float faceUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { NetworkInCharge = false; ModeView.Reset(); }

        void OnEnable() { ModeView.Raised += OnEvent; ModeView.Changed += OnChanged; StartSolo(GameModeId.Casual); }
        void OnDisable() { ModeView.Raised -= OnEvent; ModeView.Changed -= OnChanged; }

        /// <summary>The solo rules, for things like sandbox limits and the horror exit. Null while in a room.</summary>
        public GameMode Solo => NetworkInCharge ? null : solo;

        public void StartSolo(GameModeId mode)
        {
            solo = GameMode.Create(mode, System.Environment.TickCount);
            solo.Join(1); seen = -1;
            ModeView.LocalId = 1;
            ModeView.TouchedPlayer = _ => { };
            ModeView.TouchedLava = () => solo.TouchedLava(1);
            ModeView.Caught = () => solo.CaughtByCreature(1);
            ModeView.ReachedCheckpoint = i => solo.ReachedCheckpoint(1, i);
            ModeView.CompletedObjective = i => solo.CompletedObjective(1, i);
            ModeView.Choose = m => { StartSolo(m); return true; };
            ModeView.NameOf = _ => PlayerProfile.Current.name;
        }

        bool wasNetworked;
        void Update()
        {
            if (NetworkInCharge) { wasNetworked = true; }
            else
            {
                if (wasNetworked) { wasNetworked = false; StartSolo(GameModeId.Casual); }
                solo.Tick(Time.deltaTime);
                if (solo.State.Version != seen)
                {
                    seen = solo.State.Version;
                    PlayerRole r = solo.State.RoleOf(1);
                    ModeView.Apply(solo.Id, solo.State.Phase, solo.State.Remaining, solo.State.Round, solo.State.Progress, solo.State.Goal, solo.State.Flags, solo.State.Players, solo.IsHeld(r), solo.SpeedFactor(r));
                }
                ModeView.Remaining = solo.State.Remaining;
                while (solo.State.Events.Count > 0) ModeView.Raise(solo.State.Events.Dequeue());
            }
            if (faceUntil > 0f && Time.time > faceUntil) { faceUntil = 0f; player.Face = Expression.Neutral; }
        }

        void OnChanged()
        {
            player.Held = ModeView.LocalHeld;
            player.SpeedFactor = ModeView.LocalSpeed;
            player.avatar.SetState(StateOf(ModeView.Local.Role));
        }

        /// <summary>Which overlay an ape wears for its role.</summary>
        public static int StateOf(PlayerRole role) => role switch { PlayerRole.Tagger => 1, PlayerRole.Seeker => 1, PlayerRole.Frozen => 2, PlayerRole.Downed => 3, _ => 0 };

        void Say(string text, Color color, string sound = null, float volume = 0.8f) { if (toast != null) toast.Show(text, color); if (sound != null) Sfx.Play2D(sound, volume); }
        void Feel(Expression face, float seconds) { player.Face = face; faceUntil = Time.time + seconds; }
        void Buzz(float strength, float seconds) { player.Input?.Rumble(true, strength, seconds); player.Input?.Rumble(false, strength, seconds); }

        void OnEvent(ModeEvent e)
        {
            ulong me = ModeView.LocalId; bool mine = e.Actor == me, onMe = e.Subject == me; string who = ModeView.NameOf(e.Actor), whom = ModeView.NameOf(e.Subject);
            var profile = PlayerProfile.Current;
            switch (e.Kind)
            {
                case ModeEventKind.RoundStarted: Say(Intro(), Palette.Hazard, "round_start"); Buzz(0.5f, 0.15f); break;
                case ModeEventKind.RoundEnded:
                    Say(e.Actor == 0 ? "ROUND OVER" : mine ? "YOU WIN!" : who + " WINS", mine ? Palette.Teal : Palette.Bone, mine ? "win" : "round_end");
                    Feel(mine ? Expression.Happy : Expression.Neutral, 6f);
                    if (mine && ModeView.Mode == GameModeId.Infection) { profile.survived++; PlayerProfile.Touch(); Services.Account.Earn(4); }
                    if (mine && ModeView.Mode == GameModeId.Horror) Services.Account.Earn(5);
                    break;
                case ModeEventKind.Tagged:
                    if (ModeView.Mode == GameModeId.FloorIsLava) { if (onMe) { Say(e.Value > 1f ? (int)e.Value + " LIVES LEFT" : "LAST LIFE", Palette.Alarm, "lava_hit"); Buzz(1f, 0.25f); Feel(Expression.Surprised, 1.5f); } break; }
                    if (mine) { profile.tags++; PlayerProfile.Touch(); Say("YOU GOT " + whom, Palette.Teal, "tag"); Buzz(0.8f, 0.08f); Feel(Expression.Happy, 2f); }
                    else if (onMe) { Say(who + " GOT YOU", Palette.Alarm, "tagged"); Buzz(1f, 0.3f); Feel(Expression.Angry, 2.5f); }
                    else Sfx.Play2D("tag", 0.25f); break;
                case ModeEventKind.Freed: if (onMe) { Say(who + " FREED YOU", Palette.Teal, "freed"); Feel(Expression.Happy, 2f); } else if (mine) Say("YOU FREED " + whom, Palette.Teal, "freed"); break;
                case ModeEventKind.Found: if (onMe) { Say(who + " FOUND YOU", Palette.Alarm, "tagged"); Feel(Expression.Surprised, 2f); } else if (mine) Say("FOUND " + whom, Palette.Teal, "tag"); break;
                case ModeEventKind.Eliminated: if (onMe) { Say("YOU ARE OUT", Palette.Alarm, "tagged"); Buzz(1f, 0.3f); Feel(Expression.Sad, 3f); } else if (mine) Say(whom + " IS OUT", Palette.Teal, "tag"); break;
                case ModeEventKind.NewTarget: if (mine) Say("YOUR TARGET: " + whom, Palette.Hazard, "notify"); break;
                case ModeEventKind.Objective: Say($"FUSE {(int)e.Value} OF {ModeView.Goal}", Palette.Hazard, "fuse"); break;
                case ModeEventKind.Caught: if (onMe) { Say("STAY DOWN. A FRIEND CAN HELP YOU UP", Palette.Alarm, "caught"); Buzz(1f, 0.6f); } else Say(whom + " IS DOWN!", Palette.Alarm, "notify"); break;
                case ModeEventKind.Checkpoint: if (mine) { Sfx.Play2D("checkpoint", 0.8f, 1f + Mathf.Min(e.Value, 60f) * 0.004f); Buzz(0.4f, 0.05f); if (e.Value <= 0f) Say("GO!", Palette.Teal); else toast?.Show(Clock(e.Value), Palette.Bone, 1.2f); } break;
                case ModeEventKind.Finished:
                    if (!mine) break;
                    profile.laps++; if (profile.bestLap <= 0f || e.Value < profile.bestLap) profile.bestLap = e.Value; PlayerProfile.Touch();
                    Say((e.Subject == me ? "NEW BEST  " : "FINISHED  ") + Clock(e.Value), Palette.Teal, "win"); Feel(Expression.Happy, 4f);
                    if (e.Value < 60f) Services.Account.Earn(3); break;
                case ModeEventKind.LavaWarning: Say("GET OFF THE FLOOR!", Palette.Alarm, "lava_warning"); break;
                case ModeEventKind.LavaOn: Say("THE FLOOR IS LAVA", Palette.Alarm, "lava_on"); break;
                case ModeEventKind.LavaOff: Say("SAFE. FOR NOW", Palette.Bone, "notify"); break;
                case ModeEventKind.SeekersReleased: Say(ModeView.Local.Role == PlayerRole.Seeker ? "GO FIND THEM" : "SEEKERS ARE LOOSE", Palette.Hazard, "round_start"); break;
            }
        }

        string Intro()
        {
            PlayerRole r = ModeView.Local.Role;
            switch (ModeView.Mode)
            {
                case GameModeId.Infection: return r == PlayerRole.Tagger ? "YOU ARE INFECTED. GET THEM ALL" : "RUN!";
                case GameModeId.Tag: return r == PlayerRole.Tagger ? "YOU ARE IT" : "DON'T GET TAGGED";
                case GameModeId.FreezeTag: return r == PlayerRole.Tagger ? "FREEZE EVERYONE" : "THAW YOUR FRIENDS";
                case GameModeId.Hunt: return "YOUR TARGET: " + ModeView.NameOf(ModeView.Local.Target);
                case GameModeId.HideAndSeek: return r == PlayerRole.Seeker ? "NO PEEKING..." : "HIDE!";
                case GameModeId.FloorIsLava: return "FIND HIGH GROUND";
                case GameModeId.Horror: return $"FIND {ModeView.Goal} FUSES. DON'T GET CAUGHT";
                default: return Terminal.ModeName(ModeView.Mode);
            }
        }

        public static string Clock(float s) => $"{(int)(s / 60f)}:{s % 60f:00.00}";
    }
}
