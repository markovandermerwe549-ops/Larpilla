using System;
using System.Collections.Generic;
using System.Linq;
using Larpilla.Characters;
using Larpilla.Cosmetics;
using Larpilla.GameModes;
using Larpilla.Maps;
using Larpilla.Physics;
using Larpilla.Player;
using Larpilla.Protocol;
using Larpilla.Room;
using Larpilla.UI;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Larpilla.DeveloperTools
{
    /// <summary>
    /// F1, or both sticks pressed in. Opens for staff, whose rights are signed by the backend and checked again by the
    /// host for anything that touches other players. In the editor and in development builds it also opens when alone.
    /// </summary>
    public sealed class DevPanel : MonoBehaviour
    {
        public LocalPlayer player; public Material overlay;
        static readonly string[] Tabs = { "STATS", "WORLD", "MOVE", "NET", "LOOKS", "LIGHT" };
        const float W = 0.92f, H = 0.62f;

        Transform board, page; LarpText body, title; int tab, item; bool open; float next;
        readonly List<(UiKit.Button b, Func<string> text)> live = new List<(UiKit.Button, Func<string>)>();
        readonly float[] frames = new float[256]; int frame; FrameTiming[] timing = new FrameTiming[1]; ProfilerRecorder draws, tris, memory;
        bool showSolids, showHands, freeCam, freezePulse; Vector3 fly; float fogScale = 1f; GameObject model; ApeAvatar posed; int face;

        public static bool Allowed => Services.Account.IsStaff || (!Services.Session.InRoom && (Application.isEditor || Debug.isDebugBuild));
        bool MayBend => !Services.Session.InRoom || Services.Account.IsStaff; // changing physics in a shared room is for staff

        void OnEnable() { player.DeveloperPressed += Toggle; draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"); tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"); memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory"); }
        void OnDisable() { player.DeveloperPressed -= Toggle; draws.Dispose(); tris.Dispose(); memory.Dispose(); }

        void Toggle()
        {
            if (!open && !Allowed) return;
            open = !open; if (board == null) Build(); board.gameObject.SetActive(open);
            if (open) { Transform e = player.eyes.transform; Vector3 f = e.forward; f.y = Mathf.Clamp(f.y, -0.3f, 0.3f); board.position = e.position + f.normalized * (player.IsVR ? 0.62f : 0.85f); board.rotation = Quaternion.LookRotation(e.position - board.position, Vector3.up); Page(tab); }
            if (player.Input is DesktopPlayerInput desk) { desk.CursorFree = open; Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = open; }
        }

        void Build()
        {
            board = new GameObject("Developer Panel").transform; board.SetParent(transform, false); board.gameObject.layer = gameObject.layer;
            UiKit.AddSlab(board, new Vector3(0, 0, -0.012f), new Vector3(W, H, 0.02f), Palette.Ink, 0.6f); title = LarpText.Create(board, "", new Vector3(-W * 0.47f, H * 0.455f, 0.002f), 0.026f, Palette.Hazard, Align.Left, Face.Title);
            for (int i = 0; i < Tabs.Length; i++) { int k = i; UiKit.AddButton(board, Tabs[i], new Vector3(-W * 0.5f + 0.075f, H * 0.36f - i * 0.064f, 0f), new Vector2(0.13f, 0.054f), Palette.Steel, () => Page(k), 0.018f); }
            UiKit.AddButton(board, "CLOSE", new Vector3(-W * 0.5f + 0.075f, -H * 0.43f, 0f), new Vector2(0.13f, 0.054f), Palette.Alarm, Toggle, 0.018f);
        }

        // ---- pages -------------------------------------------------------------------------------------------------

        void Page(int i)
        {
            tab = i; title.Text = "DEVELOPER / " + Tabs[i]; live.Clear(); if (page != null) Destroy(page.gameObject); page = new GameObject("Page").transform; page.SetParent(board, false); page.gameObject.layer = board.gameObject.layer; int n = 0;
            body = LarpText.Create(page, "", new Vector3(-W * 0.5f + 0.165f, H * 0.39f, 0.002f), 0.0165f, Palette.Bone, Align.Left, Face.Mono); body.centreVertically = false;
            void Add(Func<string> text, Action act, Color? c = null) { var at = new Vector3(-W * 0.5f + 0.245f + n % 4 * 0.182f, -H * 0.06f - n / 4 * 0.062f, 0f); n++; live.Add((UiKit.AddButton(page, text(), at, new Vector2(0.172f, 0.052f), c ?? Palette.Steel, () => { act(); next = 0f; }, 0.0155f), text)); }
            string On(bool b) => b ? " ON" : " OFF";
            switch (i)
            {
                case 0:
                    Add(() => "SOLIDS" + On(showSolids), () => showSolids = !showSolids); Add(() => "HANDS" + On(showHands), () => showHands = !showHands); Add(() => "FREE CAMERA" + On(freeCam), () => { freeCam = !freeCam; fly = Vector3.zero; player.Held = freeCam; }); Add(() => "RECENTER", () => player.Teleport(player.Body.HeadPosition, player.eyes.transform.eulerAngles.y)); break;
                case 1:
                    foreach (string map in MapStreamer.All) { string m = map; Add(() => m.ToUpperInvariant(), () => StartCoroutine(Go(m)), Palette.Teal); }
                    Add(() => "MODE: " + Computer.Terminal.ModeName(ModeView.Mode), () => ModeView.Choose((GameModeId)(((int)ModeView.Mode + 1) % 10)), Palette.Hazard);
                    foreach (string toy in SandboxToys.Kinds) { int k = Array.IndexOf(SandboxToys.Kinds, toy); Add(() => "+ " + SandboxToys.Kinds[k], () => SandboxToys.Ask(k, player.Body.HeadPosition + player.eyes.transform.forward * 1.2f)); }
                    Add(() => "CLEAR TOYS", SandboxToys.AskClear); break;
                case 2:
                    var t = player.settings.tuning;
                    void Dial(string name, Func<float> get, Action<float> set, float step) { Add(() => name + " -", () => { if (MayBend) set(get() - step); }); Add(() => name + " +", () => { if (MayBend) set(get() + step); }); }
                    Dial("GRAVITY", () => t.gravity, v => { t.gravity = Mathf.Clamp(v, 1f, 20f); player.Body.Tuning.gravity = t.gravity; }, 1f); Dial("LAUNCH", () => t.launchMultiplier, v => { t.launchMultiplier = Mathf.Clamp(v, 0.8f, 2f); player.Body.Tuning.launchMultiplier = t.launchMultiplier; }, 0.04f);
                    Dial("TOP SPEED", () => t.maxLaunchSpeed, v => t.maxLaunchSpeed = Mathf.Clamp(v, 3f, 16f), 0.5f); Dial("SMOOTHING", () => t.velocityWindow, v => { t.velocityWindow = Mathf.Clamp(v, 0.02f, 0.2f); player.Body.Tuning.velocityWindow = t.velocityWindow; }, 0.01f);
                    Add(() => "DEFAULTS", () => { var d = new Locomotion.LocomotionTuning(); player.settings.tuning = d; var b = player.Body.Tuning; b.gravity = d.gravity; b.launchMultiplier = d.launchMultiplier; b.velocityWindow = d.velocityWindow; Page(2); }, Palette.Alarm); break;
                case 3:
                    Add(() => "TEST ROOM", () => Services.Session.JoinPrivate("TEST" + UnityEngine.Random.Range(10, 99)), Palette.Teal); Add(() => "HOST LAN", Services.Diagnostics.HostLocal, Palette.Teal); Add(() => "JOIN THIS PC", () => Services.Diagnostics.JoinLocal("127.0.0.1"), Palette.Teal); Add(() => "LEAVE", Services.Session.Leave, Palette.Alarm); Add(() => "PULL ALL", () => Services.Diagnostics.PullEveryone(player.Body.HeadPosition + Vector3.up * 0.5f)); break;
                case 4:
                    Add(() => "< ITEM", () => Pick(-1)); Add(() => "ITEM >", () => Pick(1)); Add(() => "TRY ON", () => { if (Mount != null) Mount.TryOn(CosmeticCatalog.All[item].Id, 600f); }, Palette.Teal); Add(() => "INSPECT ITEM", () => Inspect(CosmeticMount.Load(CosmeticCatalog.All[item].Id) is CosmeticPiece p ? p.gameObject : null));
                    Add(() => "INSPECT APE", () => Inspect(player.avatar.gameObject)); Add(() => "FACE: " + (Expression)face, () => { face = (face + 1) % 5; player.Face = (Expression)face; }); Add(() => "PUT AWAY", () => Inspect(null), Palette.Alarm); break;
                case 5:
                    Add(() => "FOG -", () => Fog(fogScale * 0.7f)); Add(() => "FOG +", () => Fog(fogScale * 1.4f)); Add(() => "FOG RESET", () => Fog(1f)); Add(() => "FLICKER" + On(!freezePulse), () => { freezePulse = !freezePulse; foreach (var p in FindObjectsByType<LightPulse>(FindObjectsSortMode.None)) p.enabled = !freezePulse; });
                    Add(() => Shader.IsKeywordEnabled("LARP_LOW") ? "SHADING LOW" : "SHADING FULL", () => { bool low = !Shader.IsKeywordEnabled("LARP_LOW"); if (low) Shader.EnableKeyword("LARP_LOW"); else Shader.DisableKeyword("LARP_LOW"); }); break;
            }
            next = 0f;
        }

        void Fog(float s) { fogScale = Mathf.Clamp(s, 0.05f, 8f); if (MapAtmosphere.Current != null) MapAtmosphere.Current.fogScale = fogScale; }
        CosmeticMount Mount => player.GetComponentInChildren<CosmeticMount>();
        void Pick(int by) { item = (item + by + CosmeticCatalog.All.Length) % CosmeticCatalog.All.Length; }
        System.Collections.IEnumerator Go(string map)
        {
            MapStreamer.Instance.Request(map, true); while (!MapStreamer.Instance.IsReady(map)) yield return null; yield return null;
            var m = WorldFacts.Shipped.Find(map); if (m != null && m.spawns.Length > 0) player.Teleport(m.spawns[0] + Vector3.up * 0.3f, player.Body.Yaw.eulerAngles.y); yield return new WaitForSeconds(2f); MapStreamer.Instance.Release(map);
        }

        /// <summary>Puts a copy on a turntable beside the panel, with its numbers.</summary>
        void Inspect(GameObject what)
        {
            if (model != null) Destroy(model); posed = null; if (what == null) return;
            model = new GameObject("Inspected"); model.transform.position = board.position + board.right * -0.95f; bool wasActive = what.activeSelf;
            var copy = Instantiate(what, model.transform); copy.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); foreach (var b in copy.GetComponentsInChildren<CosmeticMount>(true)) b.isLocal = false; posed = copy.GetComponentInChildren<ApeAvatar>(); if (posed != null) posed.isLocal = false;
        }

        // ---- every frame -------------------------------------------------------------------------------------------

        void Update()
        {
            frames[frame++ % frames.Length] = Time.unscaledDeltaTime;
            if (open && !Allowed) Toggle();
            if (!open) { if (freeCam) { freeCam = false; player.Held = false; } if (showHands || showSolids) Draw(); return; }
            if (!player.IsVR) Mouse_();
            if (freeCam) Fly(); if (model != null) { model.transform.Rotate(0f, Time.deltaTime * 35f, 0f); if (posed != null) { var s = player.avatar.Pose; Vector3 at = model.transform.position - Vector3.up * 0.25f + Vector3.up * 0.9f, d = at - s.Head; s.Head = at; s.Left += d; s.Right += d; s.Velocity = Vector3.zero; posed.Show(s, Time.deltaTime); } }
            Draw(); if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.25f;
            foreach (var (b, text) in live) b.Label.Text = text(); body.Text = Read();
        }

        string Read()
        {
            var b = player.Body; int n = Mathf.Min(frame, frames.Length); var sorted = frames.Take(n).OrderByDescending(x => x).ToArray(); float avg = n > 0 ? sorted.Average() : 0f, low = n > 0 ? sorted[n / 100] : 0f; FrameTimingManager.CaptureFrameTimings(); uint got = FrameTimingManager.GetLatestTimings(1, timing); var room = Services.Session;
            string fps = $"FPS {1f / Mathf.Max(avg, 1e-4f):0}   1% LOW {1f / Mathf.Max(low, 1e-4f):0}   {(got > 0 ? $"CPU {timing[0].cpuFrameTime:0.0} GPU {timing[0].gpuFrameTime:0.0} MS" : "")}\n";
            switch (tab)
            {
                case 0: return fps + $"DRAWS {(draws.Valid ? draws.LastValue : 0)}   TRIS {(tris.Valid ? tris.LastValue / 1000 : 0)}K   MEM {(memory.Valid ? memory.LastValue >> 20 : 0)} MB\nPLAYERS {room.PlayerCount}   PING {room.Ping} MS   MAP {MapAtmosphere.CurrentMap}\nSPEED {b.Velocity.magnitude:0.00} M/S  ({b.Velocity.x:0.0} {b.Velocity.y:0.0} {b.Velocity.z:0.0})\nHEAD {b.HeadPosition.x:0.0} {b.HeadPosition.y:0.0} {b.HeadPosition.z:0.0}\nLEFT  {(b.Left.Touching ? b.Left.Surface + " " + b.Left.SlideSpeed.ToString("0.0") : "-")}\nRIGHT {(b.Right.Touching ? b.Right.Surface + " " + b.Right.SlideSpeed.ToString("0.0") : "-")}";
                case 1: return fps + "LOADED " + string.Join(" ", MapStreamer.All.Where(m => MapStreamer.Instance.IsReady(m))) + $"\nMODE {ModeView.Mode} {ModeView.Phase} {ModeView.Remaining:0}";
                case 2: var t = player.settings.tuning; return $"GRAVITY {t.gravity:0.0}   LAUNCH X{t.launchMultiplier:0.00}\nTOP SPEED {t.maxLaunchSpeed:0.0} M/S   SMOOTHING {t.velocityWindow * 1000f:0} MS\nARM SCALE {b.Tuning.armScale:0.00}   REACH {b.Tuning.maxReach:0.00} M\n" + (MayBend ? "" : "LOCKED: SOMEONE ELSE IS IN THE ROOM");
                case 3: return Services.Diagnostics.Summary + "\n" + string.Join("\n", Services.Diagnostics.HostLog.Reverse().Take(9).Reverse().Select(l => l.Length > 62 ? l.Substring(0, 62) : l));
                case 4: var c = CosmeticCatalog.All[item]; return $"ITEM {item + 1}/{CosmeticCatalog.All.Length}  {c.Name}\nID {c.Id}  {c.Key}\nSLOT {c.Slot}   UNLOCK {c.Unlock}\n" + Numbers();
                default: var a = MapAtmosphere.Current; return fps + (a != null ? $"MAP {a.mapName}\nFOG {a.fogDensity * a.fogScale:0.0000} PER METRE  (X{fogScale:0.00})\n" : "");
            }
        }

        string Numbers()
        {
            if (model == null) return ""; int v = 0, f = 0, bones = 0; var mats = new HashSet<Material>();
            foreach (var r in model.GetComponentsInChildren<Renderer>()) { Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent(out MeshFilter mf) ? mf.sharedMesh : null; if (r is SkinnedMeshRenderer k) bones = Mathf.Max(bones, k.bones.Length); if (m == null) continue; v += m.vertexCount; for (int i = 0; i < m.subMeshCount; i++) f += (int)m.GetIndexCount(i) / 3; foreach (var x in r.sharedMaterials) mats.Add(x); }
            return $"ON SHOW: {f} TRIS  {v} VERTS  {bones} BONES  {mats.Count} MATERIALS";
        }

        void Mouse_()
        {
            var m = Mouse.current; if (m == null || !m.leftButton.wasPressedThisFrame) return;
            Ray ray = player.eyes.ScreenPointToRay(m.position.ReadValue()); PressButton best = null; float far = 9f;
            foreach (var b in board.GetComponentsInChildren<PressButton>()) { Vector3 o = b.transform.InverseTransformPoint(ray.origin), d = b.transform.InverseTransformDirection(ray.direction); if (d.z >= -0.01f) continue; float t = (0.014f - o.z) / d.z; Vector3 hit = o + d * t; if (t > 0f && t < far && Mathf.Abs(hit.x) < b.size.x * 0.5f && Mathf.Abs(hit.y) < b.size.y * 0.5f) { far = t; best = b; } }
            if (best != null) { Audio.Sfx.Play2D("click", 0.6f); best.Press(); }
        }

        void Fly()
        {
            Transform e = player.eyes.transform; Vector3 d = Vector3.zero; var k = Keyboard.current;
            if (player.IsVR) d = e.forward * ((player.Frame.RightGrab ? 1f : 0f) - (player.Frame.LeftGrab ? 1f : 0f));
            else if (k != null) d = e.right * ((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0)) + e.forward * ((k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0)) + Vector3.up * ((k.spaceKey.isPressed ? 1 : 0) - (k.leftCtrlKey.isPressed ? 1 : 0));
            fly += d * (Time.unscaledDeltaTime * (k != null && k.leftShiftKey.isPressed ? 16f : 5f)); board.position += d * (Time.unscaledDeltaTime * 5f);
        }
        void LateUpdate() { if (freeCam) player.trackingSpace.position += fly; }

        // ---- overlays ----------------------------------------------------------------------------------------------

        static readonly int ColorId = Shader.PropertyToID("_Color"); MaterialPropertyBlock block; MeshCollider[] solids; float scanAt;
        void Draw()
        {
            if (overlay == null || player.Body == null) return; block ??= new MaterialPropertyBlock();
            if (showSolids)
            {
                if (Time.time > scanAt) { scanAt = Time.time + 1f; solids = FindObjectsByType<MeshCollider>(FindObjectsSortMode.None); }
                foreach (var c in solids) { if (c == null || c.sharedMesh == null || c.bounds.SqrDistance(player.eyes.transform.position) > 900f) continue; var tag = c.GetComponentInParent<SurfaceTag>(); Color col = Color.HSVToRGB((tag != null ? (int)tag.type : 0) * 0.137f % 1f, 0.8f, 1f); col.a = 0.32f; Paint(c.sharedMesh, c.transform.localToWorldMatrix, col); }
            }
            if (showHands) { Hand(player.Body.Left); Hand(player.Body.Right); Box(player.Body.TorsoPosition, 0.1f, new Color(1f, 1f, 1f, 0.3f)); Line(player.Body.TorsoPosition, player.Body.TorsoPosition + player.Body.Velocity * 0.25f, new Color(1f, 0.8f, 0.1f, 0.8f)); }
        }
        void Hand(in Locomotion.HandContact c) { Box(c.Position, 0.05f, c.Touching ? new Color(0.1f, 1f, 0.7f, 0.8f) : new Color(1f, 1f, 1f, 0.4f)); Box(c.Target, 0.03f, new Color(1f, 0.7f, 0.1f, 0.8f)); Line(c.Position, c.Target, new Color(1f, 0.7f, 0.1f, 0.6f)); if (c.Touching) Line(c.Position, c.Position + c.Normal * 0.25f, new Color(0.2f, 0.6f, 1f, 0.9f)); }
        void Box(Vector3 at, float size, Color c) => Paint(UiKit.Slab(Vector3.one * 0.1f), Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * (size * 10f)), c);
        void Line(Vector3 a, Vector3 b, Color c) { Vector3 d = b - a; if (d.sqrMagnitude > 1e-5f) Paint(UiKit.Slab(Vector3.one * 0.1f), Matrix4x4.TRS((a + b) * 0.5f, Quaternion.LookRotation(d), new Vector3(0.08f, 0.08f, d.magnitude * 10f)), c); }
        void Paint(Mesh m, Matrix4x4 at, Color c) { block.SetColor(ColorId, c); Graphics.DrawMesh(m, at, overlay, 0, null, 0, block, false, false); }
    }
}
