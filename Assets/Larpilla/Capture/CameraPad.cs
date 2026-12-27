using System;
using System.IO;
using Larpilla.Audio;
using Larpilla.Physics;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Larpilla.Capture
{
    public enum CameraView : byte { Selfie, Ahead, FollowMe, MyEyes }

    /// <summary>
    /// The camera. Close a hand on it and point it, let go and it hangs in the air. It films what its lens sees, trails
    /// behind you or looks through your eyes, and puts photos and videos where the headset keeps its own.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class CameraPad : MonoBehaviour
    {
        [Tooltip("Where the picture, the buttons and the two lenses are. All face out of the pad.")] public Transform screen, controls, back, front;
        public Renderer[] lamps;
        public static CameraPad Instance { get; private set; }

        const float PictureWide = 0.300f, PictureHigh = 0.16875f, Countdown = 3f; static readonly float[] Zooms = { 95f, 78f, 62f, 48f, 34f }; static readonly float[] Steadiness = { 60f, 12f, 4.5f };
        static readonly string[] SteadyNames = { "OFF", "SOFT", "FILM" }, ViewNames = { "SELFIE", "AHEAD", "FOLLOW", "MY EYES" }; static readonly int ImageId = Shader.PropertyToID("_MainTex"), TilingId = Shader.PropertyToID("_MainTex_ST");
        Vector3 homeAt; Quaternion homeTurn; bool home = true; int hand = -1; readonly bool[] was = new bool[2]; Vector3 holdAt; Quaternion holdTurn;
        CameraView view = CameraView.Selfie; int zoom = 1, steady = 1; float due, snapAt = -1f, flash; int counted; bool summoned; Vector3 comeTo; Quaternion comeTurn;
        Camera lens; RenderTexture picture; MeshRenderer glass; MaterialPropertyBlock block; LarpText clock, big; UiKit.Button record, photo, viewKey, zoomKey, steadyKey; Recorder film;

        public CameraView View { get => view; set { view = value; LocalPlayer.ThroughMyEyes = view == CameraView.MyEyes ? lens : null; Settle(true); Label(); } }
        public bool Recording => film != null; public Camera Lens => lens; public RenderTexture Picture => picture;
        /// <summary>Where the last photo or video went, in words a player understands.</summary>
        public string Saved { get; private set; } = "";

        void Awake() { Instance = this; }
        void Start()
        {
            homeAt = transform.position; homeTurn = transform.rotation; block = new MaterialPropertyBlock();
            var g = new GameObject("Lens") { hideFlags = HideFlags.DontSave }; g.transform.SetParent(transform.parent, false); lens = g.AddComponent<Camera>(); lens.enabled = false; lens.stereoTargetEye = StereoTargetEyeMask.None; lens.cullingMask = ~Layers.Unseen; lens.clearFlags = CameraClearFlags.Skybox; lens.nearClipPlane = 0.03f; lens.farClipPlane = 160f; lens.allowHDR = false; lens.allowMSAA = true; lens.useOcclusionCulling = false;
            var data = lens.GetUniversalAdditionalCameraData(); data.renderShadows = false; data.renderPostProcessing = false; data.requiresColorOption = data.requiresDepthOption = CameraOverrideOption.Off; data.allowXRRendering = false;
            glass = new GameObject("Picture", typeof(MeshFilter), typeof(MeshRenderer)).GetComponent<MeshRenderer>(); glass.transform.SetParent(screen, false); glass.transform.localPosition = new Vector3(0f, 0f, 0.001f); glass.gameObject.layer = gameObject.layer; glass.GetComponent<MeshFilter>().sharedMesh = Pane(); glass.sharedMaterial = Resources.Load<Material>("M_CameraPicture"); glass.shadowCastingMode = ShadowCastingMode.Off;
            clock = LarpText.Create(screen, "", new Vector3(-PictureWide * 0.47f, PictureHigh * 0.40f, 0.003f), 0.017f, Palette.Bone, Align.Left, Face.Mono); big = LarpText.Create(screen, "", new Vector3(0f, 0f, 0.003f), 0.085f, Color.white, Align.Centre, Face.Title);
            record = UiKit.AddButton(controls, "REC", new Vector3(0.166f, 0.082f, 0f), new Vector2(0.094f, 0.074f), Palette.Alarm, ToggleFilm, 0.026f); photo = UiKit.AddButton(controls, "PHOTO", new Vector3(0.166f, 0.002f, 0f), new Vector2(0.094f, 0.064f), Palette.Teal, () => { if (snapAt < 0f) { snapAt = Time.time + Countdown; counted = 9; } }, 0.0205f);
            viewKey = UiKit.AddButton(controls, "", new Vector3(-0.153f, -0.1005f, 0f), new Vector2(0.128f, 0.050f), Palette.Steel, () => View = (CameraView)(((int)view + 1) % 4), 0.0165f); zoomKey = UiKit.AddButton(controls, "", new Vector3(-0.033f, -0.1005f, 0f), new Vector2(0.100f, 0.050f), Palette.Steel, () => { zoom = (zoom + 1) % Zooms.Length; Label(); }, 0.0165f);
            steadyKey = UiKit.AddButton(controls, "", new Vector3(0.075f, -0.1005f, 0f), new Vector2(0.104f, 0.050f), Palette.Steel, () => { steady = (steady + 1) % Steadiness.Length; Label(); }, 0.0150f); UiKit.AddButton(controls, "PUT AWAY", new Vector3(0.177f, -0.0865f, 0f), new Vector2(0.090f, 0.078f), Palette.Steel, PutAway, 0.0150f);
            Label(); Lamp(false);
        }
        void OnDestroy() { film?.Dispose(); film = null; if (LocalPlayer.ThroughMyEyes == lens) LocalPlayer.ThroughMyEyes = null; if (picture != null) picture.Release(); if (Instance == this) Instance = null; }
        void OnApplicationPause(bool away) { if (away && film != null) ToggleFilm(); } // taking the headset off must not lose the film

        static Mesh Pane() { float w = PictureWide * 0.5f, h = PictureHigh * 0.5f; var m = new Mesh { name = "Picture", hideFlags = HideFlags.DontSave, vertices = new[] { new Vector3(w, -h), new Vector3(w, h), new Vector3(-w, h), new Vector3(-w, -h) }, uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; m.RecalculateBounds(); return m; }
        void Label() { if (viewKey == null) return; viewKey.Label.Text = ViewNames[(int)view]; zoomKey.Label.Text = "ZOOM " + (zoom + 1); steadyKey.Label.Text = "STEADY\n" + SteadyNames[steady]; }
        void Lamp(bool on) { foreach (var l in lamps) if (l != null) UiKit.Paint(l, on ? new Color(1f, 0.08f, 0.05f) : new Color(0.10f, 0.02f, 0.02f), on ? 3f : 0.05f); }

        // ---- holding it --------------------------------------------------------------------------------------------

        /// <summary>From the wrist menu: comes to you, or goes back to its shelf.</summary>
        public void Summon()
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null) return; Transform e = p.eyes.transform; if (!home && (transform.position - e.position).magnitude < 1.1f) { PutAway(); return; }
            Vector3 f = e.forward; f.y = 0f; f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward; comeTo = e.position + f * 0.50f + Vector3.down * 0.06f; comeTurn = Quaternion.LookRotation(e.position + Vector3.up * 0.05f - comeTo, Vector3.up); transform.SetPositionAndRotation(comeTo, comeTurn); hand = -1; home = false; Settle(true); Sfx.Play("pop", comeTo, 0.7f);
        }
        public void PutAway() { hand = -1; home = true; if (film != null) ToggleFilm(); Sfx.Play("pop", transform.position, 0.5f, 0.8f); }

        void Hold(LocalPlayer p)
        {
            for (int h = 0; h < 2; h++)
            {
                bool left = h == 0, grab = left ? p.Frame.LeftGrab : p.Frame.RightGrab; Vector3 at = left ? p.Body.Left.Position : p.Body.Right.Position; Quaternion turn = left ? p.LeftHandRotation : p.RightHandRotation;
                if (hand == h && !grab) { hand = -1; Sfx.Play("click", transform.position, 0.3f, 0.8f, 5f); if ((transform.position - homeAt).magnitude < 0.45f) home = true; }
                else if (hand != h && grab && !was[h] && !Grabber.Holding(h)) { Vector3 q = transform.InverseTransformPoint(at + turn * new Vector3(0f, -0.02f, 0.05f)); if (Mathf.Abs(q.x) < 0.36f && Mathf.Abs(q.y) < 0.24f && Mathf.Abs(q.z) < 0.16f) { hand = h; home = false; holdTurn = Quaternion.Inverse(turn) * transform.rotation; holdAt = Quaternion.Inverse(turn) * (transform.position - at); p.Input.Rumble(left, 0.4f, 0.04f); Sfx.Play("grab", at, 0.5f); } }
                if (hand == h) transform.SetPositionAndRotation(at + turn * holdAt, turn * holdTurn); was[h] = grab; Grabber.Taken[h] = hand == h;
            }
            if (home) { float k = 1f - Mathf.Exp(-Time.deltaTime * 9f); transform.SetPositionAndRotation(Vector3.Lerp(transform.position, homeAt, k), Quaternion.Slerp(transform.rotation, homeTurn, k)); }
        }

        // ---- looking -----------------------------------------------------------------------------------------------

        void Aim(LocalPlayer p, out Vector3 at, out Quaternion turn)
        {
            Transform e = p.eyes.transform;
            switch (view)
            {
                case CameraView.Selfie: at = front.position; turn = Quaternion.LookRotation(front.forward, transform.up); return;
                case CameraView.Ahead: at = back.position; turn = Quaternion.LookRotation(back.forward, transform.up); return;
                case CameraView.MyEyes: at = e.position; turn = e.rotation; return;
                default:
                    Vector3 head = p.Body.HeadPosition, f = p.Body.Yaw * Quaternion.Euler(0f, p.Frame.HeadRotation.eulerAngles.y, 0f) * Vector3.forward, want = head - f * 1.9f + Vector3.up * 0.62f, way = want - head; if (UnityEngine.Physics.SphereCast(head, 0.10f, way.normalized, out RaycastHit hit, way.magnitude, Layers.Solid, QueryTriggerInteraction.Ignore)) want = head + way.normalized * Mathf.Max(0.35f, hit.distance - 0.05f);
                    at = want; turn = Quaternion.LookRotation(head + f * 0.6f + Vector3.up * 0.05f - want, Vector3.up); return;
            }
        }
        void Settle(bool now)
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null || lens == null) return; Aim(p, out Vector3 at, out Quaternion turn); float rate = view == CameraView.FollowMe ? Mathf.Min(Steadiness[steady], 9f) : Steadiness[steady], k = now ? 1f : 1f - Mathf.Exp(-Time.deltaTime * rate), quick = view == CameraView.FollowMe ? k : 1f - (1f - k) * 0.5f;
            lens.transform.SetPositionAndRotation(Vector3.Lerp(lens.transform.position, at, now ? 1f : quick), Quaternion.Slerp(lens.transform.rotation, turn, k)); lens.fieldOfView = Mathf.Lerp(lens.fieldOfView, Zooms[zoom] * (view == CameraView.Selfie ? 0.78f : 1f), now ? 1f : 1f - Mathf.Exp(-Time.deltaTime * 8f));
        }

        void LateUpdate()
        {
            var p = LocalPlayer.Instance; if (p == null || p.Body == null) return; Hold(p); Settle(false);
            float away = (p.eyes.transform.position - transform.position).magnitude; bool seen = away < 4f && UiKit.InView(p.eyes, glass.bounds), busy = film != null || snapAt >= 0f; Count();
            if ((seen || busy) && Time.unscaledTime >= due) { due = Mathf.Max(due + 1f / (film != null ? Recorder.Rate : 24f), Time.unscaledTime - 0.05f); Ensure(film != null || PlayerProfile.Current.settings.quality == QualityLevel.High ? Recorder.Wide : 640); Shoot(picture); film?.Frame(picture); }
            film?.Pump(); clock.Text = film != null ? $"REC {(int)film.Seconds / 60:00}:{(int)film.Seconds % 60:00}" : ""; clock.Color = Palette.Alarm; record.Label.Text = film != null ? "STOP" : "REC";
            if (film != null) Lamp(Mathf.Repeat(Time.time, 1f) < 0.6f); flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 3f); glass.GetPropertyBlock(block); if (picture != null) block.SetTexture(ImageId, picture); block.SetColor("_Color", Color.white * (1f + flash * 6f)); block.SetVector(TilingId, view == CameraView.Selfie ? new Vector4(-1f, 1f, 1f, 0f) : new Vector4(1f, 1f, 0f, 0f)); glass.SetPropertyBlock(block); // you expect a selfie screen to behave like a mirror; what it saves is the right way round
        }

        void Ensure(int wide) { int high = wide * 9 / 16; if (picture != null && picture.width == wide) return; if (picture != null) { picture.Release(); Destroy(picture); } picture = Paper(wide, high); }
        static RenderTexture Paper(int w, int h) => UiKit.Canvas("Camera Picture", w, h);
        void Shoot(RenderTexture to) { var request = new UniversalRenderPipeline.SingleCameraRequest { destination = to }; lens.aspect = to.width / (float)to.height; if (RenderPipeline.SupportsRenderRequest(lens, request)) RenderPipeline.SubmitRenderRequest(lens, request); }

        // ---- keeping it --------------------------------------------------------------------------------------------

        void Count()
        {
            if (snapAt < 0f) { if (big.Text.Length > 0 && flash <= 0f) big.Text = ""; return; }
            int left = Mathf.CeilToInt(snapAt - Time.time); if (left != counted && left > 0) { counted = left; big.Text = left.ToString(); Sfx.Play("beep", transform.position, 0.5f, 1f + (3 - left) * 0.12f, 6f); }
            if (left <= 0) { snapAt = -1f; big.Text = ""; Snap(); }
        }

        /// <summary>One photo, now.</summary>
        public void Snap()
        {
            var paper = Paper(1920, 1080); Shoot(paper); var was_ = RenderTexture.active; RenderTexture.active = paper; var t = new Texture2D(1920, 1080, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); RenderTexture.active = was_; byte[] jpg = t.EncodeToJPG(92); Destroy(t); paper.Release(); Destroy(paper);
            flash = 1f; Sfx.Play("notify", transform.position, 0.5f, 1.5f, 8f); try { Saved = Gallery.SavePhoto(jpg, Gallery.Name("photo")); Tell("PHOTO SAVED"); Player.Savings.Career.Count(Economy.Stat.Photos); } catch (Exception e) { Debug.LogWarning("The photo could not be saved: " + e.Message); Tell("COULD NOT SAVE THE PHOTO"); }
        }

        public void ToggleFilm()
        {
            if (film != null) { var done = film; film = null; Lamp(false); Sfx.Play("notify", transform.position, 0.6f, 0.8f, 8f); try { Saved = done.Finish(); Tell("VIDEO SAVED"); } catch (Exception e) { Debug.LogWarning("The video could not be saved: " + e.Message); Tell("COULD NOT SAVE THE VIDEO"); } return; }
            try { film = new Recorder(Gallery.Name("video")); due = 0f; Sfx.Play("notify", transform.position, 0.6f, 1.2f, 8f); } catch (Exception e) { film = null; Debug.LogWarning("Recording could not start: " + e.Message); Tell("RECORDING IS NOT AVAILABLE HERE"); }
        }
        static void Tell(string text) { var t = FindAnyObjectByType<Toast>(); if (t != null) t.Show(text, Palette.Teal, 2.2f); }
    }
}
