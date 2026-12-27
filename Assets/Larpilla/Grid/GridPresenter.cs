using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.GameModes;
using Larpilla.Maps;
using Larpilla.Player;
using Larpilla.Protocol;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arena
{
    /// <summary>
    /// Takes you to the Grid and back, and makes it felt: sounds, a tick in the hand, one line of text, the right face on
    /// your ape. When nobody else is around it also runs the rules, so you can shoot at cardboard alone and offline.
    /// </summary>
    public sealed class GridPresenter : MonoBehaviour
    {
        public const string Map = RoomHost.Arena;
        public LocalPlayer player; public Toast toast; public Vignette ring;
        /// <summary>Set by the network while a room is open. The rules here then stand aside.</summary>
        public static bool NetworkInCharge;
        /// <summary>You asked to be in the arena. Survives a lost connection, so you end up where you were.</summary>
        public static bool Wanted { get; private set; }
        /// <summary>0..1 while the arena loads, straight from the loader.</summary>
        public static float Loading => MapStreamer.Instance != null ? MapStreamer.Instance.Progress(Map) : 0f;
        public static bool OnTheWay => Wanted && !GridView.Local.InGrid;

        GridRules solo; int seen = -1; float faceUntil; static float askAt; bool wasNetworked, wasDown; readonly System.Random dice = new System.Random();
        /// <summary>The rules this machine runs while you are alone. Null while in a room.</summary>
        public GridRules Solo => NetworkInCharge ? null : solo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { NetworkInCharge = false; Wanted = false; askAt = 0f; GridView.Reset(); }

        void OnEnable() { Wanted = false; GridView.Raised += OnEvent; GridView.Changed += OnChanged; GridView.Fired += OnFired; if (!NetworkInCharge) StartSolo(); }
        void OnDisable() { GridView.Raised -= OnEvent; GridView.Changed -= OnChanged; GridView.Fired -= OnFired; }

        /// <summary>Into the arena as soon as it has loaded, or back to the room at once.</summary>
        public static void Travel(bool grid)
        {
            var streamer = MapStreamer.Instance; if (streamer == null) return; Wanted = grid; askAt = 0f; Player.Travel.Follow(grid);
            if (grid) { streamer.Request(Map, true); return; }
            streamer.Release(Map); GridView.Go(false); askAt = Time.unscaledTime + 1.5f;
        }

        void StartSolo()
        {
            solo = new GridRules(); solo.Join(1); seen = -1; GridView.LocalId = 1; GridView.NameOf = _ => PlayerProfile.Current.name;
            GridView.Go = grid => solo.Go(1, grid); GridView.UseHand = left => solo.UseHand(1, left); GridView.Shoot = _ => solo.Shoot(1); GridView.Reload = () => solo.Reload(1);
        }

        void Update()
        {
            if (NetworkInCharge) wasNetworked = true;
            else
            {
                if (wasNetworked) { wasNetworked = false; StartSolo(); }
                solo.Tick(Time.deltaTime); GridView.NextGame = solo.NextGame;
                if (solo.Version != seen) { seen = solo.Version; GridView.Apply(new[] { solo[0] }, solo.Winner, solo.NextGame); }
                while (solo.Events.Count > 0) GridView.Raise(solo.Events.Dequeue());
                while (solo.Moves.Count > 0) { solo.Moves.Dequeue(); Place(solo[0].InGrid); }
            }
            // Ask until it is so: the arena may still be loading, and a room may have just opened or closed.
            if (Wanted != GridView.Local.InGrid && Time.unscaledTime > askAt && (!Wanted || MapStreamer.Instance.IsReady(Map))) { askAt = Time.unscaledTime + 1.5f; GridView.Go(Wanted); }
            if (faceUntil > 0f && Time.time > faceUntil) { faceUntil = 0f; player.Face = Expression.Neutral; }
        }

        void Place(bool grid)
        {
            var map = WorldFacts.Shipped.Find(grid ? Map : RoomHost.Home); if (map == null || map.spawns.Length == 0) return;
            Vector3 at = map.spawns[dice.Next(map.spawns.Length)]; player.Teleport(at, grid ? RoomHost.Facing(at, map.Centre) : 180f); Player.Travel.Stand(grid ? Places.Grid : Places.Home);
        }

        void OnChanged()
        {
            var me = GridView.Local; if (me.Down != wasDown) { wasDown = me.Down; player.Held = me.Down; ring.Out = me.Down; }
            player.avatar.SetState(StateOf(me));
        }
        /// <summary>What an ape looks like: 1 glows with embers, 2 is still behind ice and cannot be hurt.</summary>
        public static int StateOf(in GridEntry e) => !e.InGrid ? 0 : e.OnFire ? 1 : e.Safe ? 2 : 0;

        void Say(string text, Color color, string sound = null, float volume = 0.8f) { if (toast != null) toast.Show(text, color); if (sound != null) Sfx.Play2D(sound, volume); }
        bool played; static void Earn(int bux, int xp, string what) { if (Savings.Career.Bank.Pay(bux, Why.Game, what) > 0) Savings.Career.Learn(xp); }
        void Feel(Expression face, float seconds) { player.Face = face; faceUntil = Time.time + seconds; }
        void Buzz(float strength, float seconds) { player.Input?.Rumble(true, strength, seconds); player.Input?.Rumble(false, strength, seconds); }

        void OnEvent(GridEvent e)
        {
            ulong me = GridView.LocalId; bool mine = e.Actor == me, onMe = e.Subject == me, here = Wanted; string who = GridView.NameOf(e.Actor), whom = GridView.NameOf(e.Subject);
            if (!here && e.Kind != GridEventKind.Arrived && !mine) return; // back home, the fight next door is none of our business
            switch (e.Kind)
            {
                case GridEventKind.Arrived: if (mine) { Say("WELCOME TO THE GRID", Palette.Teal, "grid_in"); Buzz(0.4f, 0.12f); Shooter.Knocked = 0; } else Say(who + " IS IN THE GRID", Palette.Bone, "notify", 0.5f); break;
                case GridEventKind.WentHome: if (mine) Sfx.Play2D("grid_out", 0.7f); break;
                case GridEventKind.Hurt:
                    if (onMe) { ring.Hurt(e.Value / 60f); Sfx.Play2D("hurt", 0.8f); Buzz(0.8f, 0.10f); Feel(Expression.Surprised, 0.7f); }
                    else if (mine) { bool head = e.Value >= GridRules.HeadDamage; Sfx.Play2D(head ? "hit_head" : "hit_mark", 0.7f); var a = GridApes.Find(e.Subject); if (a != null) ShotFx.One.Number(a.Avatar.Pose.Head, e.Value, head); }
                    break;
                case GridEventKind.Down:
                    var gone = GridApes.Find(e.Subject); if (gone != null) ShotFx.One.Burst(gone.Avatar.Pose.Head, gone.Fur); else if (onMe) ShotFx.One.Burst(player.Body.HeadPosition + player.eyes.transform.forward * 0.5f, PlayerProfile.Current.Fur);
                    if (mine) { PlayerProfile.Current.tags++; PlayerProfile.Touch(); played = true; Earn(6, 15, "KNOCKED OUT " + whom); Savings.Career.Count(Stat.GridDowns); Say("YOU GOT " + whom, Palette.Teal, "tag"); Buzz(0.6f, 0.08f); Feel(Expression.Happy, 2f); }
                    else if (onMe) { played = true; Say(who + " GOT YOU", Palette.Alarm, "tagged"); Buzz(1f, 0.35f); Feel(Expression.Sad, GridRules.DownSeconds); }
                    break;
                case GridEventKind.OnFire: Say(mine ? "THREE IN A ROW. YOU ARE ON FIRE!" : who + " IS ON FIRE", Palette.Hazard, "on_fire"); break;
                case GridEventKind.Won:
                    Say(mine ? "YOU WIN!" : who + " WINS", mine ? Palette.Teal : Palette.Bone, mine ? "win" : "round_end"); Feel(mine ? Expression.Happy : Expression.Neutral, 6f);
                    if (mine) { PlayerProfile.Current.wins++; PlayerProfile.Touch(); Services.Account.Earn((int)Cosmetics.UnlockRule.GridWinner); Savings.Career.Count(Stat.GridWins); }
                    if (played) { played = false; Savings.Career.Count(Stat.GridGames); Earn(mine ? 60 : 20, mine ? 80 : 30, mine ? "WON A GAME IN THE GRID" : "PLAYED IN THE GRID"); } break; // taking part counts, winning counts more
                case GridEventKind.NewGame: Say("NEW GAME. GO!", Palette.Hazard, "round_start"); break;
            }
        }

        /// <summary>Somebody else's bullet, drawn from the pistol we see in their hand.</summary>
        void OnFired(ulong by, Shot s)
        {
            if (!Wanted || ShotFx.One == null) return; var ape = GridApes.Find(by); Vector3 from = s.From; if (ape?.Gun != null && ape.Gun.isActiveAndEnabled) { ape.Gun.Fire(false); from = ape.Gun.muzzle.position; }
            Sfx.Play("gun_shot", from, 0.8f, 1f, 45f); var f = Shooter.Trace(s.From, s.Direction, GridRules.Range, by);
            if (s.Victim == GridView.LocalId) { f.Point = s.From + s.Direction * Mathf.Max(0f, (player.Body.HeadPosition - s.From).magnitude - 0.25f); f.Solid = false; }
            ShotFx.One.Show(from, f.Point, f.Normal, f.Solid); if (s.Victim != 0 && GridApes.Find(s.Victim) is IGridApe hit) ShotFx.One.Fluff(f.Ape == hit ? f.Point : hit.Avatar.Pose.Head + Vector3.down * 0.2f, hit.Fur, 4); if (f.Target != null) f.Target.Knock(s.Direction);
        }
    }
}
