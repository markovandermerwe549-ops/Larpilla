using System.Collections;
using Larpilla.Audio;
using Larpilla.Maps;
using Larpilla.Player;
using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>
    /// First thing you see: the mark assembles itself under a night sky while the Den loads for real. The bar is the
    /// loader's own number, nothing invented, so it can pause when the disk does.
    /// </summary>
    public sealed class BootScreen : MonoBehaviour
    {
        public LocalPlayer player;
        [Tooltip("Pieces of the mark, in the order they land.")] public Transform[] pieces;
        public Transform stage;
        public Vector3 spawn = new Vector3(0f, 1f, 0f);
        public float spawnYaw;
        [Tooltip("A dark sphere around the eyes, for fading in and out.")] public Renderer shell;
        static readonly int AmountId = Shader.PropertyToID("_Amount");

        LarpText status, version; MeshRenderer fill; Transform bar;
        /// <summary>What the online side is doing, for the status line. Null when it has nothing to say.</summary>
        public static string Online;
        /// <summary>True until the titles have faded.</summary>
        public static bool Showing { get; private set; }
        void Awake() => Showing = true;
        void OnDestroy() => Showing = false;

        IEnumerator Start()
        {
            block = new MaterialPropertyBlock(); player.Held = true; int everything = player.eyes.cullingMask; player.eyes.cullingMask = 1 << Layers.Stage; Dark(1f);
            bar = new GameObject("Bar").transform; bar.gameObject.layer = Layers.Stage; bar.SetParent(stage, false); bar.localPosition = new Vector3(0f, -0.62f, 0f);
            UiKit.AddSlab(bar, Vector3.zero, new Vector3(1.24f, 0.045f, 0.012f), Palette.Steel, 0.5f); fill = UiKit.AddSlab(bar, new Vector3(0f, 0f, 0.008f), new Vector3(1.2f, 0.028f, 0.012f), Palette.Teal, 1.2f);
            status = LarpText.Create(stage, "", new Vector3(0f, -0.70f, 0f), 0.038f, Palette.Bone, Align.Centre); version = LarpText.Create(stage, "VERSION " + Application.version, new Vector3(0f, -0.80f, 0f), 0.026f, Palette.Card, Align.Centre);
            LarpText.Create(stage, "VERY EARLY BETA", new Vector3(0f, -0.47f, 0f), 0.105f, Palette.Hazard, Align.Centre, Face.Title);
            var home = new Vector3[pieces.Length]; for (int i = 0; i < pieces.Length; i++) { home[i] = pieces[i].localPosition; pieces[i].localScale = Vector3.zero; }
            yield return null; Place();

            MapStreamer.Instance.Request(MapStreamer.Hub, true); Application.backgroundLoadingPriority = ThreadPriority.High;
            float t = 0f; int landed = 0; bool ready = false;
            while (!ready || t < 0.5f + pieces.Length * 0.16f + 0.9f)
            {
                t += Mathf.Min(Time.unscaledDeltaTime, 0.05f); Place(); Dark(1f - Mathf.SmoothStep(0f, 1f, t / 0.9f));
                for (int i = 0; i < pieces.Length; i++)
                {
                    float k = Mathf.Clamp01((t - 0.35f - i * 0.16f) / 0.42f), back = 1f + 2.2f * Mathf.Pow(k - 1f, 3f) + 1.2f * Mathf.Pow(k - 1f, 2f); // overshoot and settle
                    pieces[i].localScale = Vector3.one * (k <= 0f ? 0f : back); pieces[i].localPosition = home[i] + Vector3.forward * (1f - k) * 0.5f;
                    if (k > 0.55f && landed <= i) { landed = i + 1; Sfx.Play2D(i == pieces.Length - 1 ? "logo_final" : "logo_tap", 0.8f, 1f + i * 0.05f); }
                }
                float den = MapStreamer.Instance.Progress(MapStreamer.Hub); ready = MapStreamer.Instance.IsReady(MapStreamer.Hub) && player.Body != null;
                fill.transform.localScale = new Vector3(Mathf.Max(0.001f, den), 1f, 1f); fill.transform.localPosition = UiKit.At(new Vector3(-0.6f * (1f - den), 0f, 0.008f));
                status.Text = (ready ? "READY" : $"OPENING THE DEN  {Mathf.FloorToInt(den * 100f)}%") + "\n" + (Online ?? "CONNECTING"); yield return null;
            }
            Application.backgroundLoadingPriority = ThreadPriority.Low;
            for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / 0.45f) { Place(); Dark(k); yield return null; }
            Dark(1f); stage.gameObject.SetActive(false); player.eyes.cullingMask = everything; player.Teleport(spawn, spawnYaw); yield return null; yield return null;
            for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / 1.2f) { Dark(Mathf.SmoothStep(1f, 0f, k)); yield return null; }
            player.Held = false; Destroy(gameObject);
        }

        MaterialPropertyBlock block;
        void Dark(float amount) { shell.GetPropertyBlock(block); block.SetFloat(AmountId, amount); shell.SetPropertyBlock(block); shell.transform.position = player.eyes.transform.position; }

        /// <summary>Stays in front of the player without being glued to their face.</summary>
        void Place()
        {
            Transform eye = player.eyes.transform; Vector3 f = eye.forward; f.y = 0f; if (f.sqrMagnitude < 0.01f) f = Vector3.forward; f.Normalize();
            Vector3 at = eye.position + f * 2.3f; stage.position = stage.position == Vector3.zero ? at : Vector3.Lerp(stage.position, at, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 2.5f)); stage.rotation = Quaternion.LookRotation(eye.position - stage.position, Vector3.up);
        }
    }
}
