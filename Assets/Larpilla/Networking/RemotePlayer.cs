using Larpilla.Arena;
using Larpilla.Characters;
using Larpilla.Cosmetics;
using Larpilla.Fishing;
using Larpilla.GameModes;
using Larpilla.Protocol;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Networking
{
    /// <summary>Somebody else's ape. Replays their movement a moment late and smooth, with less effort the further away they are.</summary>
    public sealed class RemotePlayer : MonoBehaviour, IGridApe
    {
        public ApeAvatar avatar; public CosmeticMount cosmetics; public NameTag nameTag; public Pistol pistol;
        public PlayerCard Card { get; private set; }
        public RigSnapshot Pose { get; private set; }
        public bool HasPose { get; private set; }
        /// <summary>Seconds since we last heard from them.</summary>
        public float Silence => motion != null ? motion.Silence : 0f;
        public ulong Id => Card != null ? Card.Id : 0ul; public ApeAvatar Avatar => avatar; public Pistol Gun => gun; public Color Fur => blocked ? Color.gray : PlayerProfile.FurFrom(Card.FurR, Card.FurG, Card.FurB);
        public bool Shootable { get; private set; }
        /// <summary>The pet they brought.</summary>
        public Pets.PetGuest Pet { get; private set; }
        RodView rod; RodState seen; float seenAt; bool rodLeft;
        Pistol gun; bool gunLeft; float hideUntil; Vector3 fellAt;
        SnapshotBuffer motion; Renderer[] skins; bool shown = true, blocked; float owed; int phase;

        public void Bind(PlayerCard card, SnapshotBuffer buffer) { motion = buffer; phase = card.Slot; skins = new Renderer[avatar.bodies.Length + 1]; avatar.bodies.CopyTo(skins, 0); skins[avatar.bodies.Length] = avatar.eyes; Dress(card); Visible(false); GridApes.All.Add(this); }
        void OnDestroy() => GridApes.All.Remove(this);
        public void Dress(PlayerCard card)
        {
            Card = card; blocked = System.Array.IndexOf(PlayerProfile.Current.blocked, card.AccountId) >= 0;
            avatar.SetFur(blocked ? new Color(0.16f, 0.16f, 0.17f) : PlayerProfile.FurFrom(card.FurR, card.FurG, card.FurB)); cosmetics.Wear(card.Outfit); cosmetics.SetPlain(blocked);
            if (Pet == null) { Pet = gameObject.AddComponent<Pets.PetGuest>(); Pet.Stroked += () => Player.Table.Client?.StrokePet(Card.Slot); } Pet.Look(blocked ? (byte)0 : card.Pet.Kind, card.Pet.Coat, card.Pet.Hat, card.Pet.Name, PlayerProfile.FurFrom(card.FurR, card.FurG, card.FurB));
            nameTag.Show(blocked ? "BLOCKED" : card.Name, Palette.Bone, blocked ? "" : card.Label, new Color32(card.TagR, card.TagG, card.TagB, 255));
        }

        void Visible(bool on) { if (shown == on) return; shown = on; foreach (var r in skins) if (r != null) r.enabled = on; cosmetics.SetVisible(on); nameTag.Visible = on; }

        void Arm(bool on, bool left)
        {
            if (on && gun == null) { gun = Instantiate(pistol, transform); gun.Hold(avatar, gunLeft = left); cosmetics.HandsBusy = true; } if (gun == null) return;
            if (on && gunLeft != left) gun.Hold(avatar, gunLeft = left); if (gun.gameObject.activeSelf != on) { gun.gameObject.SetActive(on); cosmetics.HandsBusy = on; }
        }

        static int Sane(int id, GearKind kind, int otherwise) => Gear.Find(id) is Gear g && g.Kind == kind ? id : otherwise;
        /// <summary>What they told us about their fishing rod. It stays out until they put it away or stop talking about it.</summary>
        public void ShowRod(in RodState s)
        {
            bool first = !seen.Out || rod == null; seen = s; seenAt = Time.unscaledTime; if (!s.Out) { Stow(); return; }
            if (rod == null) { rod = new GameObject("Rod") { layer = avatar.gameObject.layer }.AddComponent<RodView>(); rod.transform.SetParent(transform, false); } rod.gameObject.SetActive(shown); rod.Equip(Sane(s.Rod, GearKind.Rod, Gear.FirstRod), Sane(s.Reel, GearKind.Reel, Gear.FirstReel), Sane(s.Bobber, GearKind.Bobber, Gear.FirstBobber));
            if (first || rodLeft != s.Left) rod.Hold(avatar, rodLeft = s.Left); if (first || !rod.LineOut) rod.Float = s.LineOut ? s.Float : rod.Tip; rod.LineOut = s.LineOut; cosmetics.HandsBusy = true;
        }
        void Stow() { seen.Out = false; if (rod == null || !rod.gameObject.activeSelf) return; rod.gameObject.SetActive(false); cosmetics.HandsBusy = gun != null && gun.gameObject.activeSelf; }
        void Rod(float dt)
        {
            if (!seen.Out || rod == null) return; if (Time.unscaledTime - seenAt > 4f) { Stow(); return; } if (rod.gameObject.activeSelf != shown) rod.gameObject.SetActive(shown);
            rod.Float = (rod.Float - seen.Float).sqrMagnitude > 900f ? seen.Float : Vector3.Lerp(rod.Float, seen.Float, 1f - Mathf.Exp(-dt * 9f)); rod.Tension = Mathf.Lerp(rod.Tension, seen.Tension, 1f - Mathf.Exp(-dt * 9f)); rod.Slack = seen.Hooked ? 0f : 0.8f; if (seen.Hooked) rod.Crank += dt * 420f;
        }

        public void Tick(float now, float dt, Vector3 viewer, float personalSpace)
        {
            Rod(dt);
            if (motion == null || !motion.Sample(now, dt, out var pose)) { Visible(false); Shootable = false; if (Pet != null) Pet.Tick(avatar, false, dt); return; }
            HasPose = true; if (blocked) { pose.Voice = 0f; pose.Face = Expression.Neutral; } Pose = pose;
            // Knocked out, an ape is a cloud of stuffing until it turns up somewhere else.
            GridView.TryGet(Card.Id, out var e); if (e.InGrid && e.Down) { hideUntil = now + 0.6f; fellAt = pose.Head; } bool away = now < hideUntil && (pose.Head - fellAt).sqrMagnitude < 1f;
            float d = (pose.Head - viewer).magnitude; Visible(d > personalSpace && motion.Silence < 8f && !away); avatar.SetState(GridPresenter.StateOf(e)); Shootable = shown && e.InGrid && !e.Down; Arm(Shootable, e.LeftHanded);
            if (Pet != null) Pet.Tick(avatar, shown && !e.InGrid && !blocked, dt);
            // Full rate up close, then every second, third and sixth frame. The hands are still exact when it matters.
            int every = d < 14f ? 1 : d < 30f ? 2 : d < 60f ? 3 : 6; owed += dt; if (!shown || (Time.frameCount + phase) % every != 0) return;
            avatar.Show(pose, owed); owed = 0f;
        }
    }
}
