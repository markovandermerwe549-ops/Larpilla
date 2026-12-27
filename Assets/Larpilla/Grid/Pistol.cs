using Larpilla.Characters;
using Larpilla.GameModes;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arena
{
    /// <summary>The pistol in somebody's paw, yours or another player's. It shows what happens and decides nothing.</summary>
    [DefaultExecutionOrder(150)]
    public sealed class Pistol : MonoBehaviour
    {
        public Transform slide, trigger, magazine, muzzle, port, flash;
        const float Travel = 0.034f;
        /// <summary>From the middle of the hand to the middle of the grip, in hand space: into the palm.</summary>
        static readonly Vector3 Palm = new Vector3(0f, -0.042f, -0.003f);
        /// <summary>Down the well the magazine sits in. The grip leans, so it does too.</summary>
        static readonly Vector3 Well = new Vector3(0f, -0.95f, -0.33f);

        ApeAvatar ape; bool left, locked, built; float cycle = 1f, flashLeft, reload = 1f, reloadTime = 1f, pull; Vector3 slideRest, magRest; Quaternion triggerRest;
        LarpText count; Transform health; MeshRenderer healthFace; int shownCount = -1, shownHealth = -1;

        /// <summary>How a hand sits round the grip: fingers along the barrel, thumb on top. The hand's own turn, seen from the pistol.</summary>
        public static Quaternion HandTurn(bool left) => Quaternion.LookRotation(Vector3.forward, left ? Vector3.left : Vector3.right);
        /// <summary>Where the pistol is for a hand at this place, pointing this way.</summary>
        public static Vector3 At(Vector3 hand, Quaternion aim, bool left) => hand + aim * HandTurn(left) * Palm;

        void Awake() => Build();
        void Build() { if (built) return; built = true; slideRest = slide.localPosition; magRest = magazine.localPosition; triggerRest = trigger.localRotation; flash.gameObject.SetActive(false); }

        /// <summary>Follows one of an ape's hands from now on.</summary>
        public void Hold(ApeAvatar by, bool leftHand) { Build(); if (ape != null) ape.Posed -= Sit; ape = by; left = leftHand; if (ape != null) ape.Posed += Sit; }
        void OnDestroy() { if (ape != null) ape.Posed -= Sit; }

        void Sit(ApeAvatar a)
        {
            Quaternion hand = left ? a.Pose.LeftRotation : a.Pose.RightRotation; Vector3 wrist = a.Poser.Position[(int)(left ? ApeBone.Hand_L : ApeBone.Hand_R)];
            transform.SetPositionAndRotation(wrist - hand * a.Poser.WristOffset + hand * Palm, hand * Quaternion.Inverse(HandTurn(left)));
        }

        public void Fire(bool lastRound) { cycle = 0f; locked = lastRound; flashLeft = 0.05f; flash.localRotation = Quaternion.Euler(0f, 0f, Random.value * 360f); flash.localScale = Vector3.one * Random.Range(0.8f, 1.25f); }
        public void Reload(float seconds) { reload = 0f; reloadTime = Mathf.Max(seconds, 0.1f); }
        public void Ready() { reload = 1f; locked = false; cycle = 1f; }
        public void Pull(float amount) => pull = amount;

        /// <summary>A small light panel beside the slide that only the shooter sees: rounds left, and how much more you can take.</summary>
        public void Gauge(int rounds, int left, bool loading)
        {
            if (count == null)
            {
                var panel = new GameObject("Gauge").transform; panel.gameObject.layer = Layers.Private; panel.SetParent(transform, false); panel.localPosition = new Vector3(0f, 0.146f, 0.010f); panel.localRotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(-12f, 0f, 0f);
                count = LarpText.Create(panel, "", new Vector3(0f, 0.012f, 0f), 0.034f, Palette.Teal, Align.Centre, Face.Title); UiKit.AddSlab(panel, new Vector3(0f, -0.014f, -0.002f), new Vector3(0.064f, 0.0085f, 0.002f), Palette.Ink, 0.4f);
                healthFace = UiKit.AddSlab(panel, new Vector3(0f, -0.014f, 0.0005f), new Vector3(0.060f, 0.0055f, 0.002f), Palette.Teal, 1.2f); health = healthFace.transform;
            }
            int show = loading ? -2 : rounds; if (show != shownCount) { shownCount = show; count.Text = loading ? "..." : rounds.ToString(); count.Color = rounds <= 4 || loading ? Palette.Alarm : Palette.Teal; }
            if (left != shownHealth) { shownHealth = left; float k = Mathf.Clamp01(left / (float)GridRules.FullHealth); health.localScale = new Vector3(Mathf.Max(k, 0.001f), 1f, 1f); health.localPosition = new Vector3((1f - k) * 0.030f, -0.014f, 0.0005f); UiKit.Paint(healthFace, k > 0.6f ? Palette.Teal : k > 0.3f ? Palette.Hazard : Palette.Alarm, 1.2f); }
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime; cycle = Mathf.Min(1f, cycle + dt / 0.10f); reload = Mathf.Min(1f, reload + dt / reloadTime);
            float back = cycle < 0.3f ? cycle / 0.3f : locked ? 1f : 1f - (cycle - 0.3f) / 0.7f; if (reload > 0.82f && reload < 1f) { back = Mathf.Max(back, Mathf.Sin((reload - 0.82f) / 0.18f * Mathf.PI)); locked = false; }
            slide.localPosition = slideRest + Vector3.back * (Travel * Mathf.Clamp01(back)); trigger.localRotation = triggerRest * Quaternion.Euler(16f * pull, 0f, 0f);
            // the old magazine drops out, a fresh one is pushed in
            float gone = reload >= 0.72f ? 0f : reload < 0.28f ? reload / 0.28f * (reload / 0.28f) : reload < 0.45f ? 1f : 1f - (reload - 0.45f) / 0.27f; bool there = reload < 0.26f || reload > 0.45f;
            magazine.localPosition = magRest + Well * (gone * 0.17f); if (magazine.gameObject.activeSelf != there) magazine.gameObject.SetActive(there);
            flashLeft -= dt; bool lit = flashLeft > 0f; if (flash.gameObject.activeSelf != lit) flash.gameObject.SetActive(lit);
        }
    }
}
