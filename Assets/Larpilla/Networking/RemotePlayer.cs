using Larpilla.Characters;
using Larpilla.Cosmetics;
using Larpilla.GameModes;
using Larpilla.Player;
using Larpilla.Protocol;
using Larpilla.Room;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Networking
{
    /// <summary>Somebody else's ape. Replays their movement a moment late and smooth, with less effort the further away they are.</summary>
    public sealed class RemotePlayer : MonoBehaviour
    {
        public ApeAvatar avatar; public CosmeticMount cosmetics; public NameTag nameTag;
        public PlayerCard Card { get; private set; }
        public RigSnapshot Pose { get; private set; }
        public bool HasPose { get; private set; }
        /// <summary>Seconds since we last heard from them.</summary>
        public float Silence => motion != null ? motion.Silence : 0f;
        SnapshotBuffer motion; Renderer[] skins; bool shown = true, blocked; float owed; int phase;

        public void Bind(PlayerCard card, SnapshotBuffer buffer) { motion = buffer; phase = card.Slot; skins = new Renderer[avatar.bodies.Length + 1]; avatar.bodies.CopyTo(skins, 0); skins[avatar.bodies.Length] = avatar.eyes; Dress(card); Visible(false); }
        public void Dress(PlayerCard card)
        {
            Card = card; blocked = System.Array.IndexOf(PlayerProfile.Current.blocked, card.AccountId) >= 0;
            avatar.SetFur(blocked ? new Color(0.16f, 0.16f, 0.17f) : PlayerProfile.FurFrom(card.FurR, card.FurG, card.FurB)); cosmetics.Wear(card.Outfit); cosmetics.SetPlain(blocked);
            nameTag.Show(blocked ? "BLOCKED" : card.Name, card.Rights != PlayerRights.None ? Palette.Hazard : Palette.Bone);
        }

        void Visible(bool on) { if (shown == on) return; shown = on; foreach (var r in skins) if (r != null) r.enabled = on; cosmetics.SetVisible(on); nameTag.Visible = on; }

        public void Tick(float now, float dt, Vector3 viewer, float personalSpace)
        {
            if (motion == null || !motion.Sample(now, dt, out var pose)) { Visible(false); return; }
            HasPose = true; if (blocked) { pose.Voice = 0f; pose.Face = Expression.Neutral; } Pose = pose;
            float d = (pose.Head - viewer).magnitude; Visible(d > personalSpace && motion.Silence < 8f); avatar.SetState(ModePresenter.StateOf(ModeView.RoleOf(Card.Id)));
            // Full rate up close, then every second, third and sixth frame. The hands are still exact when it matters.
            int every = d < 14f ? 1 : d < 30f ? 2 : d < 60f ? 3 : 6; owed += dt; if (!shown || (Time.frameCount + phase) % every != 0) return;
            avatar.Show(pose, owed); owed = 0f;
        }
    }
}
