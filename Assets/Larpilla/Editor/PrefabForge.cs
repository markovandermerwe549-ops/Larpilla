using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Larpilla.Arena;
using Larpilla.Audio;
using Larpilla.Characters;
using Larpilla.Computer;
using Larpilla.Cosmetics;
using Larpilla.DeveloperTools;
using Larpilla.Fishing;
using Larpilla.Locomotion;
using Larpilla.Maps;
using Larpilla.Networking;
using Larpilla.Physics;
using Larpilla.Pets;
using Larpilla.Player;
using Larpilla.Training;
using Larpilla.UI;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Larpilla.EditorTools
{
    /// <summary>Assembles every prefab from the meshes, sounds and scripts in the project. Run it again after changing any of them.</summary>
    public static class PrefabForge
    {
        public static void All()
        {
            Shared(); Tackle(); Settings(); Grid(); Remote(); Player(); foreach (var c in CosmeticCatalog.All) if (c.Slot == CosmeticSlot.Legs) Legs(c.Key); else Cosmetic(c.Key); Toys(); Things(); AssetDatabase.SaveAssets();
        }

        // ---- materials found by name while the game runs -----------------------------------------------------------

        static void Shared()
        {
            Forge.Mat("M_Text", "Larpilla/Text", m => m.SetTexture("_MainTex", Forge.Tex("T_LarpFont")), Forge.Resources);
            Forge.Mat("M_Panel", "Larpilla/Prop", m => { m.SetTexture("_MainTex", Texture2D.whiteTexture); m.SetFloat("_Gloss", 0.25f); }, Forge.Resources);
            Forge.Mat("M_CameraPicture", "Larpilla/Screen", null, Forge.Resources);
            Forge.Mat("M_Fish", "Larpilla/Fish", m => { m.SetTexture("_MainTex", Forge.Load<Texture2D>(Forge.Root + "Textures/T_Fish.jpg")); m.SetTexture("_GlowTex", Forge.Tex("T_FishGlow")); }, Forge.Resources);
            Forge.Mat("M_Line", "Larpilla/Fade", m => m.SetColor("_Color", new Color(0.93f, 0.96f, 1f)), Forge.Resources);
        }

        // ---- fishing -----------------------------------------------------------------------------------------------

        /// <summary>Every piece of tackle by its key, and what flies when something falls into the water.</summary>
        static void Tackle()
        {
            foreach (string key in new[] { "hoop", "hoop_ball", "crab", "crab_gold", "crab_helmet", "chick", "arcade_stick", "arcade_slider", "arms_pad", "arms_puck", "claw", "skins", "mallet", "mallet_big" }.Concat(Enumerable.Range(0, Larpilla.Arcade.ClawRules.Kinds).Select(i => "toy" + i))) Forge.Save(Forge.Prop(key, null, key), Forge.Resources + "Arcade/" + key + ".prefab"); Forge.Save(Forge.Prop("training_bell", null, "arms_bell"), Forge.Resources + "Arcade/arms_bell.prefab");
            Pets();
            string to = Forge.Resources + "Gear/"; foreach (var g in Gear.All) { var o = Forge.Prop(g.Key, null, g.Key); var m = o.AddComponent<GearModel>(); m.lit = o.GetComponent<ProbeLit>(); if (g.Kind == GearKind.Rod) { m.length = Forge.Anchor(g.Key, "tip").position.z; m.seat = Forge.Anchor(g.Key, "seat").position; } if (g.Kind == GearKind.Reel) { m.crank = o.transform.Find("crank"); m.spool = o.transform.Find("spool"); m.knob = Forge.Anchor(g.Key, "knob").position - m.crank.localPosition; } Forge.Save(o, to + g.Key + ".prefab"); }
            foreach (string coin in new[] { "larpbuck", "coin" }) Forge.Save(Forge.Prop(coin, null, coin), to + coin + ".prefab"); string feel = Forge.Resources + "PM_Fish.physicMaterial"; if (Forge.TryLoad<PhysicsMaterial>(feel) == null) AssetDatabase.CreateAsset(new PhysicsMaterial("PM_Fish") { bounciness = 0.12f, dynamicFriction = 0.35f, staticFriction = 0.40f }, feel);

            var s = new GameObject("Splash"); var drops = Forge.Particles(Forge.Child(s.transform, "Drops"), Forge.Sprite("M_Drops", new Color(0.80f, 0.92f, 0.98f, 0.75f)), 0, 0f, 0.7f, 0.03f, 0f, 260, Color.white); var a = drops.main; a.playOnAwake = false; a.gravityModifier = 1f; var e = drops.emission; e.enabled = false; var shape = drops.shape; shape.enabled = false;
            var rings = Forge.Particles(Forge.Child(s.transform, "Rings"), Forge.Glow("M_WaterRing", "T_Ring", new Color(0.55f, 0.72f, 0.78f), 0.15f, 60f), 0, 0f, 1.5f, 0.6f, 0f, 120, Color.white); var b = rings.main; b.playOnAwake = false; b.startRotation3D = true; e = rings.emission; e.enabled = false; shape = rings.shape; shape.enabled = false; var grow = rings.sizeOverLifetime; grow.enabled = true; grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.15f, 0f, 2.2f), new Keyframe(1f, 1f))); rings.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.World; Forge.Save(s, Forge.Resources + "Splash.prefab");
        }
        static LocomotionSettings Settings()
        {
            string path = Forge.Root + "Settings/Locomotion.asset"; var s = Forge.TryLoad<LocomotionSettings>(path); if (s != null) return s; // your tuning is kept
            s = ScriptableObject.CreateInstance<LocomotionSettings>(); AssetDatabase.CreateAsset(s, path); return s;
        }

        // ---- apes --------------------------------------------------------------------------------------------------

        static ApeAvatar Ape(Transform parent, bool local)
        {
            var root = Forge.Child(parent, "Ape"); var model = (GameObject)PrefabUtility.InstantiatePrefab(Forge.Load<GameObject>(Forge.Root + "CharacterModels/Larpilla_Ape.fbx"), root.transform); model.name = "Model"; if (model.TryGetComponent(out Animator idle)) UnityEngine.Object.DestroyImmediate(idle);
            // Unity adds one of these by itself to anything named _LOD0, _LOD1... It measures from the model, which stays behind while the bones move, and hides the whole ape. ApeAvatar picks the detail level.
            foreach (var g in model.GetComponentsInChildren<LODGroup>(true)) UnityEngine.Object.DestroyImmediate(g);
            var bones = model.GetComponentsInChildren<Transform>(true); Transform Bone(string n) => bones.First(b => b.name == n); var skins = model.GetComponentsInChildren<SkinnedMeshRenderer>(true); SkinnedMeshRenderer Skin(string n) => skins.First(s => s.name == n);
            var fur = Forge.Mat("M_Ape", "Larpilla/Ape", m => { m.SetTexture("_MainTex", Forge.Tex("T_Ape_Albedo")); m.SetTexture("_Surface", Forge.Tex("T_Ape_Normal")); var c = JsonUtility.FromJson<Forge.FurPatch>(System.IO.File.ReadAllText(Forge.Root + "CharacterModels/Larpilla_Ape.json")); m.SetVector("_Collar", new Vector4(c.u, c.v, c.half)); m.SetFloat("_FurGain", 2.6f); }); var eye = Forge.Mat("M_ApeEye", "Larpilla/Eye", m => m.SetTexture("_MainTex", Forge.Tex("T_Ape_Eye")));
            var ape = root.AddComponent<ApeAvatar>(); ape.model = model.transform; ape.isLocal = local; ape.eyes = Skin("Ape_Eyes"); ape.bodies = new[] { Skin("Ape_LOD0"), Skin("Ape_LOD1"), Skin("Ape_LOD2") };
            foreach (var s in skins) { s.sharedMaterial = s == ape.eyes ? eye : fur; s.rootBone = Bone("Hips"); s.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.4f); s.shadowCastingMode = ShadowCastingMode.On; s.receiveShadows = false; s.lightProbeUsage = LightProbeUsage.Off; s.skinnedMotionVectors = false; }
            ape.probes = root.AddComponent<ProbeLit>(); ape.probes.renderers = skins.Cast<Renderer>().ToArray(); ape.probes.point = Bone("Chest");
            var mount = root.AddComponent<CosmeticMount>(); mount.avatar = ape; mount.isLocal = local; return ape;
        }

        static void Remote()
        {
            var g = new GameObject("Remote Player"); var r = g.AddComponent<RemotePlayer>(); r.avatar = Ape(g.transform, false); r.cosmetics = r.avatar.GetComponent<CosmeticMount>(); r.avatar.gameObject.AddComponent<SurfaceAudio>().avatar = r.avatar;
            r.nameTag = Forge.Child(g.transform, "Name").AddComponent<NameTag>(); r.nameTag.avatar = r.avatar; r.pistol = Forge.Load<GameObject>(Forge.Prefabs + "Pistol.prefab").GetComponent<Pistol>(); Forge.Save(g, Forge.Prefabs + "RemotePlayer.prefab");
        }

        static InputActionProperty Read(string name, string path, string type) => new InputActionProperty(new InputAction(name, InputActionType.Value, path, expectedControlType: type));
        static void Player()
        {
            var g = new GameObject("Player"); var p = g.AddComponent<LocalPlayer>(); p.settings = Settings(); p.trackingSpace = Forge.Child(g.transform, "Tracking Space").transform;
            var eyes = Forge.Child(p.trackingSpace, "Eyes"); eyes.tag = "MainCamera"; var cam = p.eyes = eyes.AddComponent<Camera>(); cam.nearClipPlane = 0.03f; cam.farClipPlane = 420f; cam.allowHDR = false; cam.allowMSAA = true; cam.useOcclusionCulling = false; /* it hid parts of the room people were looking at, and two small maps have nothing to gain from it */ cam.clearFlags = CameraClearFlags.Skybox; eyes.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false; data.renderShadows = false; data.requiresDepthOption = CameraOverrideOption.Off; data.requiresColorOption = CameraOverrideOption.Off;
            var head = eyes.AddComponent<TrackedPoseDriver>(); head.positionInput = Read("Head Position", "<XRHMD>/centerEyePosition", "Vector3"); head.rotationInput = Read("Head Rotation", "<XRHMD>/centerEyeRotation", "Quaternion"); head.trackingStateInput = Read("Head Tracking", "<XRHMD>/trackingState", "Integer"); head.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            var ring = Forge.Child(eyes.transform, "Comfort Ring", layer: Layers.Private).AddComponent<UI.Vignette>(); ring.player = p; ring.material = Forge.Mat("M_Vignette", "Larpilla/Fade", m => m.SetColor("_Color", Color.black));

            p.probe = Forge.Child(g.transform, "Probe", layer: 2).AddComponent<SphereCollider>(); p.probe.isTrigger = true; p.probe.radius = 0.05f; // only ever used to measure overlaps
            Rigidbody Pusher(string name, float radius) { var b = Forge.Child(g.transform, name, layer: Layers.Body); b.AddComponent<SphereCollider>().radius = radius; var r = b.AddComponent<Rigidbody>(); r.isKinematic = true; r.useGravity = false; r.interpolation = RigidbodyInterpolation.None; r.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; return r; }
            p.leftBody = Pusher("Left Hand Body", 0.075f); p.rightBody = Pusher("Right Hand Body", 0.075f); p.torsoBody = Pusher("Torso Body", 0.17f);

            p.avatar = Ape(g.transform, true); var sound = p.avatar.gameObject.AddComponent<SurfaceAudio>(); sound.player = p; sound.avatar = p.avatar;
            sound.slide = Forge.Speaker(Forge.Child(p.trackingSpace, "Slide Sound"), Forge.Loop("slide"), 0f, 0f); sound.wind = Forge.Speaker(Forge.Child(p.trackingSpace, "Rush Sound"), Forge.Loop("rush"), 0f, 0f);
            var grab = g.AddComponent<Grabber>(); grab.player = p; grab.loose = 1 << Layers.Loose | 1 << Layers.Block;
            var toast = Forge.Child(g.transform, "Toast", layer: Layers.Private).AddComponent<Toast>(); toast.eyes = eyes.transform; var rules = g.AddComponent<GridPresenter>(); rules.player = p; rules.toast = toast; rules.ring = ring;
            Forge.Use("ShotEffects", g.transform, Vector3.zero, Quaternion.identity); var shooter = g.AddComponent<Shooter>(); shooter.player = p; shooter.outfit = p.avatar.GetComponent<CosmeticMount>(); shooter.prefab = Forge.Load<GameObject>(Forge.Prefabs + "Pistol.prefab").GetComponent<Pistol>();
            var menu = Forge.Child(g.transform, "Wrist Menu", layer: Layers.Private).AddComponent<WristMenu>(); menu.player = p; menu.enabled = true;
            Forge.Child(g.transform, "Terms", layer: Layers.Private).AddComponent<TermsPanel>().player = p;
            var angler = Forge.Child(g.transform, "Fishing").AddComponent<Angler>(); angler.player = p; angler.outfit = shooter.outfit; angler.toast = toast; Forge.Child(g.transform, "Catch Card", layer: Layers.Private).AddComponent<CatchCard>().player = p; Forge.Child(g.transform, "Cheers", layer: Layers.Private).AddComponent<Cheers>().player = p;
            g.AddComponent<SavingsKeeper>().player = p; Forge.Child(g.transform, "Pet Keeper").AddComponent<PetKeeper>().player = p; g.AddComponent<SoloRoom>().player = p; var travel = g.AddComponent<Travel>(); travel.player = p; travel.ring = ring;
            var panel = Forge.Child(g.transform, "Developer Panel", layer: Layers.Private).AddComponent<DevPanel>(); panel.player = p; panel.overlay = Forge.Mat("M_Overlay", "Larpilla/Overlay");
            Forge.Save(g, Forge.Prefabs + "Player.prefab");
        }

        // ---- the Grid ----------------------------------------------------------------------------------------------

        static void Grid()
        {
            Make("Pistol", g =>
            {
                var body = Forge.Prop("pistol", g.transform, "Body").transform; var p = g.AddComponent<Pistol>(); p.slide = body.Find("slide"); p.trigger = body.Find("trigger"); p.magazine = body.Find("mag");
                p.muzzle = At(g.transform, "Muzzle", Forge.Anchor("pistol", "muzzle")); p.port = At(g.transform, "Port", Forge.Anchor("pistol", "port"));
                var star = Forge.Keep("Muzzle Flash", () =>
                {   // a round flare seen from ahead, and two tongues along the barrel seen from the side
                    var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
                    void Card(Vector3 at, Vector3 x, Vector3 y) { int k = v.Count; v.AddRange(new[] { at - x - y, at + x - y, at + x + y, at - x + y }); u.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }); t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
                    Card(Vector3.forward * 0.03f, Vector3.right * 0.085f, Vector3.up * 0.085f); Card(Vector3.forward * 0.10f, Vector3.right * 0.042f, Vector3.forward * 0.13f); Card(Vector3.forward * 0.10f, Vector3.up * 0.042f, Vector3.forward * 0.13f);
                    var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, u); m.SetColors(v.Select(_ => Color.white).ToList()); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
                });
                p.flash = Forge.Child(p.muzzle, "Flash").transform; Forge.Skin(p.flash.gameObject, star, Forge.Glow("M_Flash", "T_Glow", new Color(5f, 3.2f, 1.1f), 0.02f, 90f)); p.flash.gameObject.SetActive(false);
            });
            Make("ShotEffects", g =>
            {
                var fx = g.AddComponent<ShotFx>(); fx.streak = Forge.Glow("M_Streak", "T_Glow", new Color(4f, 2.7f, 1.1f), 0.05f, 160f); Material Light(string name, Color c) => Forge.Mat(name, "Larpilla/Glow", m => { m.SetTexture("_MainTex", Texture2D.whiteTexture); m.SetColor("_Color", c); m.SetFloat("_FadeNear", 0.02f); m.SetFloat("_FadeFar", 160f); });
                fx.mark = Light("M_ShotMark", new Color(0.35f, 2.4f, 2.2f)); fx.dot = Light("M_SightDot", new Color(3f, 0.25f, 0.18f)); fx.shellMesh = Forge.Meshes(Forge.Models + "shell.fbx")["body"]; fx.shellSkin = Forge.Props;
                ParticleSystem Puff(string name, Material m, int most, float life, float size, float speed, float weight) { var p = Forge.Particles(Forge.Child(g.transform, name), m, 0, 0f, life, size, speed, most, Color.white); var main = p.main; main.playOnAwake = false; main.gravityModifier = weight; return p; }
                fx.sparks = Puff("Sparks", Forge.Glow("M_ShotSpark", "T_Glow", new Color(3f, 2.2f, 1.2f), 0.05f, 90f), 160, 0.32f, 0.030f, 3.4f, 1.1f); Forge.Emit(fx.sparks, ParticleSystemShapeType.Cone, Vector3.one, 0.01f); var cone = fx.sparks.shape; cone.angle = 48f;
                fx.fluff = Puff("Stuffing", Forge.Sprite("M_Stuffing", Color.white), 260, 0.95f, 0.095f, 0f, 0.30f); var drag = fx.fluff.limitVelocityOverLifetime; drag.enabled = true; drag.dampen = 0.09f; drag.limit = 0.25f;
            });
            Make("PracticeTarget", g =>
            {
                var t = g.AddComponent<PracticeTarget>(); var p = Forge.Prop("target", g.transform, "Cardboard"); t.board = p.transform.Find("board"); var hit = Forge.Child(t.board, "Hit", new Vector3(0f, 0.32f, 0f), layer: Layers.Target);
                Forge.Box(hit, new Vector3(0f, -0.08f, 0f), new Vector3(0.46f, 0.48f, 0.04f)); Forge.Box(hit, new Vector3(0f, 0.28f, 0f), new Vector3(0.44f, 0.34f, 0.04f)); Forge.Tagged(hit.transform, SurfaceType.Cardboard, true); var stand = Forge.Child(g.transform, "Solid"); Forge.Box(stand, new Vector3(0f, 0.03f, 0f), new Vector3(0.42f, 0.06f, 0.26f)); Forge.Tagged(stand.transform, SurfaceType.Plastic);
            });
            Make("GridCube", g => { Forge.Prop("gridcube", g.transform, "Cube", still: true); g.AddComponent<Turning>(); });
        }

        // ---- cosmetics ---------------------------------------------------------------------------------------------

        static void Cosmetic(string key)
        {
            const string Folder = Forge.Root + "Cosmetics/Models/"; var info = Forge.Info(Folder + key + ".json"); var meshes = File.Exists(Folder + key + ".fbx") ? Forge.Meshes(Folder + key + ".fbx") : new Dictionary<string, Mesh>();
            var g = new GameObject(key); var piece = g.AddComponent<CosmeticPiece>(); piece.hideFromWearer = info.hideFromWearer; var parts = new List<CosmeticPiece.Part>(); var draw = new List<Renderer>(); var pivots = new Dictionary<string, Transform>();
            foreach (var p in info.parts)
            {   // the outer object sits at the ape's own origin, the inner one where the part turns
                var hang = Forge.Child(g.transform, p.name).transform; var turn = Forge.Child(hang, "Pivot", p.pivot); draw.Add(Forge.Skin(turn, meshes[p.name], Forge.Props)); pivots[p.name] = turn.transform; parts.Add(new CosmeticPiece.Part { root = hang, bone = (ApeBone)Enum.Parse(typeof(ApeBone), p.bone) });
            }
            if (info.skins.Length > 0)
            {
                var body = (GameObject)PrefabUtility.InstantiatePrefab(Forge.Load<GameObject>(Folder + key + "_skin.fbx"), g.transform); body.name = "Garment"; if (body.TryGetComponent(out Animator idle)) UnityEngine.Object.DestroyImmediate(idle);
                var hips = body.GetComponentsInChildren<Transform>(true).First(t => t.name == "Hips"); piece.skins = body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach (var s in piece.skins) { s.sharedMaterial = info.skins.First(k => k.name == s.name).material switch { "knit" => Forge.Knit, "shiny" => Forge.Shiny, "metal" => Forge.Armour, _ => Forge.Cloth }; s.rootBone = hips; s.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.4f); s.shadowCastingMode = ShadowCastingMode.On; s.receiveShadows = false; s.lightProbeUsage = LightProbeUsage.Off; s.skinnedMotionVectors = false; draw.Add(s); }
            }
            piece.motions = info.motions.Select(m => new CosmeticPiece.Motion { target = pivots[m.name], axis = m.axis, speed = m.speed, swing = m.swing }).ToArray();
            if (info.preset.Length > 0) { var aura = Forge.Child(g.transform, "Aura"); var glow = Aura(aura, info.preset); parts.Add(new CosmeticPiece.Part { root = aura.transform, bone = ApeBone.Chest }); piece.particles = new[] { glow }; draw.Add(glow.GetComponent<Renderer>()); }
            piece.parts = parts.ToArray(); piece.renderers = draw.ToArray(); if (key.StartsWith("held_") && !Hanging.Contains(key)) piece.show = Upright(g, Turned.Contains(key), Necks.Contains(key)); Forge.Save(g, Forge.Resources + "Cosmetics/" + key + ".prefab");
        }

        /// <summary>Held things whose best side is the other one, those held by the neck, and those that hang down by themselves.</summary>
        static readonly HashSet<string> Turned = new HashSet<string> { "held_guitar", "held_ukulele", "held_book" }, Necks = new HashSet<string> { "held_guitar", "held_ukulele" }, Hanging = new HashSet<string> { "held_lantern", "held_stormlamp", "held_balloon" };
        /// <summary>Things in a hand point forwards. On show they stand up, turned to the side where there is most to see.</summary>
        static Quaternion Upright(GameObject g, bool turned, bool neck)
        {
            var at = new List<Vector3>(); var face = new List<Vector3>(); foreach (var f in g.GetComponentsInChildren<MeshFilter>())
            {
                using var all = MeshUtility.AcquireReadOnlyMeshData(f.sharedMesh); var m = all[0]; using var v = new NativeArray<Vector3>(m.vertexCount, Allocator.Temp); m.GetVertices(v); Matrix4x4 to = f.transform.localToWorldMatrix; for (int s = 0; s < m.subMeshCount; s++) { using var t = new NativeArray<int>(m.GetSubMesh(s).indexCount, Allocator.Temp); m.GetIndices(t, s); for (int i = 0; i + 2 < t.Length; i += 3) { Vector3 a = to.MultiplyPoint3x4(v[t[i]]), b = to.MultiplyPoint3x4(v[t[i + 1]]), c = to.MultiplyPoint3x4(v[t[i + 2]]); at.Add((a + b + c) / 3f); face.Add(Vector3.Cross(b - a, c - a)); } }
            }
            Vector3 view = Vector3.right; float most = 0f; for (int d = 0; d < 180; d += 5) { Vector3 n = Quaternion.Euler(0f, 0f, d) * Vector3.right; float seen = 0f; foreach (var f in face) seen += Mathf.Abs(Vector3.Dot(f, n)); if (seen > most * 1.0001f) { most = seen; view = n; } }
            Vector3 across = Vector3.Cross(view, Vector3.forward), mid = Vector3.zero; float sum = 0f, xx = 0f, yy = 0f, xy = 0f; for (int i = 0; i < at.Count; i++) { float w = face[i].magnitude; mid += at[i] * w; sum += w; } mid /= Mathf.Max(sum, 1e-9f); for (int i = 0; i < at.Count; i++) { float w = face[i].magnitude, x = Vector3.Dot(at[i] - mid, Vector3.forward), y = Vector3.Dot(at[i] - mid, across); xx += w * x * x; yy += w * y * y; xy += w * x * y; }
            float angle = 0.5f * Mathf.Atan2(2f * xy, xx - yy); Vector3 up = Mathf.Abs(xx - yy) + Mathf.Abs(xy) < 0.12f * (xx + yy) ? Vector3.forward : Vector3.forward * Mathf.Cos(angle) + across * Mathf.Sin(angle); if (Mathf.Abs(up.z) < 0.7f) up = Vector3.forward; if (up.z < 0f != neck) up = -up; return Quaternion.LookRotation(Vector3.forward, Quaternion.Euler(0f, 0f, -18f) * Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(turned ? -view : view, up));
        }

        /// <summary>Fur, not cloth: the ape's own shader on a skeleton of their own.</summary>
        static void Legs(string key)
        {
            var g = new GameObject(key); var piece = g.AddComponent<CosmeticPiece>(); var legs = g.AddComponent<ApeLegs>(); var body = (GameObject)PrefabUtility.InstantiatePrefab(Forge.Load<GameObject>(Forge.Root + "Cosmetics/Models/" + key + "_skin.fbx"), g.transform); body.name = "Legs"; if (body.TryGetComponent(out Animator idle)) UnityEngine.Object.DestroyImmediate(idle);
            foreach (var l in body.GetComponentsInChildren<LODGroup>(true)) UnityEngine.Object.DestroyImmediate(l); // see Ape
            var all = body.GetComponentsInChildren<Transform>(true); Transform Bone(string n) => all.First(b => b.name == n); legs.bones = new[] { "_L", "_R" }.SelectMany(side => new[] { "Thigh", "Knee", "Shin", "Foot", "Toes" }.Select(n => Bone(n + side))).ToArray(); legs.skins = new[] { "Legs_LOD0", "Legs_LOD1" }.Select(n => Bone(n).GetComponent<SkinnedMeshRenderer>()).ToArray();
            var fur = Forge.Mat("M_ApeLegs", "Larpilla/Ape", m => { m.SetTexture("_MainTex", Forge.Tex("T_ApeLegs_Albedo")); m.SetTexture("_Surface", Forge.Tex("T_ApeLegs_Normal")); m.SetFloat("_FurGain", 2.6f); });
            foreach (var s in legs.skins) { s.sharedMaterial = fur; s.rootBone = Bone("Root"); s.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.4f); s.shadowCastingMode = ShadowCastingMode.On; s.receiveShadows = false; s.lightProbeUsage = LightProbeUsage.Off; s.skinnedMotionVectors = false; }
            piece.renderers = legs.skins.Cast<Renderer>().ToArray(); Forge.Save(g, Forge.Resources + "Cosmetics/" + key + ".prefab");
        }

        // ---- pets --------------------------------------------------------------------------------------------------
        static void Pets()
        {
            foreach (var kind in PetKinds.All) for (int c = 0; c < 4; c++) Pet("pet_" + kind.Key + "_" + c, kind.Key == "bubble"); foreach (var (name, cell, wide) in new[] { ("heart", 1, 0.075f), ("star", 2, 0.075f), ("bubble", 0, 0.275f) })
            {
                var g = new GameObject("bit_" + name); float u = cell % 4 * 0.25f, v = 0.75f - cell / 4 * 0.25f; var quad = Forge.Keep("Bit_" + name, () => { float h = wide * 0.5f; var m = new Mesh { vertices = new[] { new Vector3(-h, -h), new Vector3(h, -h), new Vector3(h, h), new Vector3(-h, h) }, uv = new[] { new Vector2(u + 0.25f, v), new Vector2(u, v), new Vector2(u, v + 0.25f), new Vector2(u + 0.25f, v + 0.25f) }, triangles = new[] { 0, 1, 2, 0, 2, 3 }, colors = Enumerable.Repeat(Color.white, 4).ToArray() }; m.RecalculateNormals(); m.RecalculateBounds(); return m; });
                Forge.Skin(g, quad, Forge.Mat("M_Auras", "Larpilla/Particle", x => { x.SetTexture("_MainTex", Forge.Tex("T_Auras")); x.SetColor("_Color", Color.white); })).shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Forge.Save(g, Forge.Resources + "Pets/bit_" + name + ".prefab");
            }
        }
        /// <summary>What hangs on what. Feet stay on the ground while the body bobs, so legs hang on nothing.</summary>
        static string Above(string part, bool fish) => part switch { "head" => "body", "jaw" or "lids" or "ear_l" or "ear_r" => "head", "tail" or "wing_l" or "wing_r" => fish ? "head" : "body", "claw_l" or "claw_r" => "body", "tail2" => "tail", _ => "" };
        /// <summary>All the parts of a pet in one mesh that bends at its joints: one thing to draw, however many legs it has.</summary>
        static void Pet(string key, bool fish)
        {
            var info = Forge.Info(Forge.Models + key + ".json"); var meshes = Forge.Meshes(Forge.Models + key + ".fbx"); var g = new GameObject(key); var bones = info.parts.Select(p => Forge.Child(g.transform, p.name, p.pivot).transform).ToArray(); foreach (var b in bones) { var up = bones.FirstOrDefault(x => x.name == Above(b.name, fish)); if (up != null) b.SetParent(up, true); } foreach (var b in bones) b.gameObject.AddComponent<PetBone>().rest = b.localPosition;
            var mesh = Forge.Keep(key, () =>
            {
                var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>(); var w = new List<BoneWeight>(); for (int i = 0; i < bones.Length; i++) { var m = meshes[info.parts[i].name]; int from = v.Count; foreach (var p in m.vertices) { v.Add(p + info.parts[i].pivot); w.Add(new BoneWeight { boneIndex0 = i, weight0 = 1f }); } n.AddRange(m.normals); u.AddRange(m.uv); c.AddRange(m.colors); foreach (int q in m.triangles) t.Add(from + q); }
                var all = new Mesh(); all.SetVertices(v); all.SetNormals(n); all.SetUVs(0, u); all.SetColors(c); all.SetTriangles(t, 0); all.boneWeights = w.ToArray(); all.bindposes = bones.Select(b => b.worldToLocalMatrix * g.transform.localToWorldMatrix).ToArray(); all.RecalculateBounds(); return all;
            });
            var r = Forge.Child(g.transform, "Skin").AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = mesh; r.bones = bones; r.rootBone = bones.First(b => b.name == "body"); r.sharedMaterial = Forge.Props; r.quality = SkinQuality.Bone1; r.localBounds = new Bounds(new Vector3(0f, 0.08f, 0f), Vector3.one * 0.85f); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; var l = g.AddComponent<ProbeLit>(); l.renderers = new Renderer[] { r }; Forge.Save(g, Forge.Resources + "Pets/" + key + ".prefab");
        }

        /// <summary>The small pictures in T_Auras, in their order there.</summary>
        static readonly string[] Pictures = { "bubbles", "hearts", "stars", "snow", "leaves", "notes", "embers", "petals", "money", "fish", "glow" };
        /// <summary>How each kind of glitter moves: how many a second, how long, how big, how fast up or down, how much it wanders, turns and circles.</summary>
        static (float rate, float life, float size, float rise, float wander, float turn, float orbit) Habit(string preset) => preset switch
        {
            "bubbles" => (7f, 3.0f, 0.065f, 0.20f, 0.30f, 0f, 0f), "hearts" => (6f, 2.2f, 0.070f, 0.26f, 0.22f, 0f, 0f), "stars" => (12f, 1.6f, 0.060f, 0.04f, 0.15f, 60f, 0.7f), "snow" => (18f, 3.2f, 0.040f, -0.26f, 0.25f, 40f, 0f), "leaves" => (7f, 3.4f, 0.080f, -0.20f, 0.45f, 120f, 0.9f),
            "notes" => (5f, 2.4f, 0.080f, 0.22f, 0.40f, 0f, 0f), "embers" => (26f, 1.5f, 0.035f, 0.55f, 0.55f, 0f, 0f), "petals" => (9f, 3.6f, 0.055f, -0.18f, 0.45f, 140f, 0.8f), "money" => (8f, 2.2f, 0.070f, -0.42f, 0.10f, 0f, 0f), "fish" => (6f, 4.0f, 0.100f, 0f, 0.12f, 0f, 1.3f), _ => (9f, 2.6f, 0.05f, 0.04f, 0.45f, 0f, 0f)
        };
        static ParticleSystem Aura(GameObject g, string preset)
        {
            int picture = Array.IndexOf(Pictures, preset); if (picture >= 0)
            {
                var h = Habit(preset); var q = Forge.Particles(g, Forge.Mat("M_Auras", "Larpilla/Particle", x => { x.SetTexture("_MainTex", Forge.Tex("T_Auras")); x.SetColor("_Color", Color.white); }), 0, h.rate, h.life, h.size, 0f, 80, Color.white, h.orbit == 0f); var pages = q.textureSheetAnimation; pages.enabled = true; pages.numTilesX = pages.numTilesY = 4; pages.animation = ParticleSystemAnimationType.WholeSheet; pages.frameOverTime = 0f; pages.startFrame = (picture + 0.1f) / 16f;
                Forge.Emit(q, ParticleSystemShapeType.Sphere, new Vector3(1f, 0.85f, 1f), 0.46f); var body = q.shape; body.position = new Vector3(0f, h.rise < 0f ? 0.62f : 0.38f, 0f); body.radiusThickness = 0.25f; var v = q.velocityOverLifetime; v.enabled = true; v.space = h.orbit == 0f ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local; v.x = 0f; v.y = h.rise; v.z = 0f; v.orbitalY = h.orbit; if (h.wander > 0f) Forge.Wander(q, h.wander * 0.5f, 0.7f);
                if (h.turn > 0f) { var spin = q.rotationOverLifetime; spin.enabled = true; spin.z = new ParticleSystem.MinMaxCurve(-h.turn * Mathf.Deg2Rad, h.turn * Mathf.Deg2Rad); var start = q.main; start.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f); }
                return q;
            }
            // The object stays at the ape's origin, where Attach expects it, so the cloud is raised inside the emitter.
            var tint = preset == "fireflies" ? new Color(1.5f, 1.3f, 0.35f) : preset == "sparkle" ? new Color(1.6f, 1.2f, 1.9f) : new Color(0.3f, 2.2f, 1.7f); var m = Forge.Glow("M_Aura_" + preset, "T_Glow", tint, 0.12f, 40f);
            var p = Forge.Particles(g, m, 0, preset == "sparkle" ? 26f : 9f, preset == "sparkle" ? 0.7f : 2.6f, preset == "sparkle" ? 0.035f : 0.05f, 0.04f, 60, Color.white); Forge.Emit(p, ParticleSystemShapeType.Sphere, Vector3.one, preset == "staff" ? 0.52f : 0.45f); var s = p.shape; s.position = new Vector3(0f, 0.42f, 0f);
            if (preset == "staff") { var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local; v.orbitalY = 1.6f; s.shapeType = ParticleSystemShapeType.Circle; s.rotation = new Vector3(90f, 0f, 0f); s.radiusThickness = 0f; var main = p.main; main.simulationSpace = ParticleSystemSimulationSpace.Local; } else Forge.Wander(p, preset == "sparkle" ? 0.15f : 0.45f, 0.8f);
            return p;
        }

        // ---- loose things ------------------------------------------------------------------------------------------

        static PhysicsMaterial Feel(string name, float bounce, float grip) { string path = Forge.Materials + "Physics/" + name + ".physicMaterial"; Forge.Folder(Forge.Materials + "Physics"); var m = Forge.TryLoad<PhysicsMaterial>(path); if (m == null) { m = new PhysicsMaterial(name); AssetDatabase.CreateAsset(m, path); } m.bounciness = bounce; m.staticFriction = m.dynamicFriction = grip; m.bounceCombine = PhysicsMaterialCombine.Maximum; m.frictionCombine = PhysicsMaterialCombine.Average; EditorUtility.SetDirty(m); return m; }
        static void Toy(string kind, string model, float mass, string sound, SurfaceType surface, bool climbable, float bounce, Action<GameObject> shape, Vector3? hold = null)
        {
            var g = Forge.Prop(model, null, kind, layer: climbable ? Layers.Block : Layers.Loose); shape(g); var feel = Feel("PM_" + kind, bounce, bounce > 0.5f ? 0.45f : 0.6f); foreach (var c in g.GetComponents<Collider>()) c.sharedMaterial = feel;
            var r = g.AddComponent<Rigidbody>(); r.mass = mass; r.linearDamping = 0.05f; r.angularDamping = 0.25f; r.interpolation = RigidbodyInterpolation.Interpolate; r.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var t = g.AddComponent<Throwable>(); t.sound = sound; t.climbable = climbable; if (hold.HasValue) t.hold = hold.Value; Forge.Tagged(t, surface, true); Forge.Save(g, Forge.Resources + "Toys/" + kind + ".prefab");
        }
        static void Ball(GameObject g, Vector3 at, float r) { var s = g.AddComponent<SphereCollider>(); s.center = at; s.radius = r; }
        static void Hull(GameObject g, string name, Vector3[] points, int[] triangles) { var c = g.AddComponent<MeshCollider>(); c.sharedMesh = Forge.Keep(name, () => { var m = new Mesh { vertices = points, triangles = triangles }; m.RecalculateNormals(); m.RecalculateBounds(); return m; }); c.convex = true; }
        static void Toys()
        {
            Toy("BALL", "basketball", 0.6f, "hit_rubber", SurfaceType.Rubber, false, 0.80f, g => Ball(g, Vector3.zero, 0.122f)); Toy("DUCK", "toy_duck", 0.4f, "hit_plastic", SurfaceType.Plastic, false, 0.35f, g => { Ball(g, new Vector3(0f, 0f, -0.02f), 0.15f); Ball(g, new Vector3(0f, 0.185f, 0.13f), 0.10f); });
            Toy("CRATE", "toy_crate", 6f, "hit_plank", SurfaceType.Wood, true, 0.05f, g => Forge.Box(g, Vector3.zero, Vector3.one * 0.50f), new Vector3(0f, -0.05f, 0.34f)); Toy("CUSHION", "toy_cushion", 1.2f, "hit_carpet", SurfaceType.Fabric, true, 0.10f, g => Forge.Box(g, Vector3.zero, new Vector3(0.68f, 0.16f, 0.68f)), new Vector3(0f, -0.03f, 0.36f));
            const float W = 0.55f, L = 0.95f, H = 0.21f; Vector3[] ramp = { new Vector3(-W, -H, L), new Vector3(W, -H, L), new Vector3(W, -H, -L), new Vector3(-W, -H, -L), new Vector3(-W, H, -L), new Vector3(W, H, -L) };
            Toy("RAMP", "toy_ramp", 7f, "hit_plank", SurfaceType.Wood, true, 0.05f, g => Hull(g, "Hull_Ramp", ramp, new[] { 0, 1, 2, 0, 2, 3, 0, 4, 5, 0, 5, 1, 3, 2, 5, 3, 5, 4, 0, 3, 4, 1, 5, 2 }), new Vector3(0f, 0f, 1.02f));
            const int N = 14; var drum = Enumerable.Range(0, N * 2).Select(i => new Vector3(Mathf.Cos(i / 2 * Mathf.PI * 2f / N) * 0.30f, i % 2 == 0 ? -0.45f : 0.45f, Mathf.Sin(i / 2 * Mathf.PI * 2f / N) * 0.30f)).ToArray(); var skin = new List<int>(); for (int i = 0; i < N; i++) { int a = i * 2, b = (i + 1) % N * 2; skin.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 }); if (i > 0 && i < N - 1) skin.AddRange(new[] { 0, a, b, 1, b + 1, a + 1 }); }
            Toy("BARREL", "toy_barrel", 8f, "hit_metal", SurfaceType.Metal, true, 0.15f, g => Hull(g, "Hull_Barrel", drum, skin.ToArray()), new Vector3(0f, 0f, 0.38f));
        }

        // ---- fixtures ----------------------------------------------------------------------------------------------

        static GameObject Make(string name, Action<GameObject> build) { var g = new GameObject(name); build(g); return Forge.Save(g, Forge.Prefabs + name + ".prefab"); }
        static Transform At(Transform parent, string name, Forge.AnchorInfo a) => Forge.Child(parent, name, a.position, a.Turn).transform;
        static void Things()
        {
            Make("FishScale", g =>
            {
                var body = Forge.Prop("fishscale", g.transform, "Body", still: true).transform; var m = g.AddComponent<FishMarket>(); m.tray = body.Find("tray"); m.needle = body.Find("needle"); m.top = Forge.Anchor("fishscale", "tray").position; Forge.Tagged(Forge.Box(Forge.Child(g.transform, "Solid Foot"), new Vector3(0f, 0.05f, -0.04f), new Vector3(0.92f, 0.10f, 0.74f)), SurfaceType.Wood); Forge.Tagged(Forge.Box(Forge.Child(g.transform, "Solid Post"), new Vector3(0f, 0.60f, -0.22f), new Vector3(0.12f, 1.05f, 0.12f)), SurfaceType.Metal); Forge.Tagged(Forge.Box(Forge.Child(g.transform, "Solid Dial"), new Vector3(0f, 1.30f, -0.16f), new Vector3(0.50f, 0.50f, 0.10f)), SurfaceType.Metal);
                var tray = Forge.Child(m.tray, "Solid Tray"); Forge.Tagged(Forge.Box(tray, new Vector3(0f, -0.005f, 0f), new Vector3(0.70f, 0.03f, 0.56f)), SurfaceType.Metal, true); foreach (int s in new[] { -1, 1 }) { Forge.Box(tray, new Vector3(s * 0.375f, 0.018f, 0f), new Vector3(0.05f, 0.075f, 0.56f)); Forge.Box(tray, new Vector3(0f, 0.018f, s * 0.305f), new Vector3(0.70f, 0.075f, 0.05f)); }
            });
            Make("Computer", g =>
            {
                Transform On(string part) => At(g.transform, part, Forge.Anchor("computer", part)); Forge.Prop("computer", g.transform, "Case", still: true); var t = g.AddComponent<TerminalView>(); t.screen = On("screen"); t.keyBed = On("keyBed"); t.sliders = On("sliders"); t.swatch = On("swatch");
                t.hum = Forge.Speaker(g, Forge.Loop("computer"), 0.35f, 1f, 0.5f, 5f, true); g.AddComponent<VolumeFollower>().loudness = 0.35f; void Block(string name, Vector3 at, Vector3 size, Quaternion? turn = null) => Forge.Tagged(Forge.Box(Forge.Child(g.transform, name, at, turn), Vector3.zero, size), SurfaceType.Plastic);
                Block("Solid Monitor", new Vector3(0.170f, 0.555f, -0.150f), new Vector3(0.74f, 0.52f, 0.34f)); Block("Solid Lamp", new Vector3(-0.390f, 0.515f, -0.060f), new Vector3(0.35f, 0.43f, 0.34f)); Block("Solid Desk", new Vector3(0f, 0.150f, -0.060f), new Vector3(1.18f, 0.30f, 0.44f)); Vector3 n = t.keyBed.localRotation * Vector3.forward; Block("Solid Keys", new Vector3(0f, 0.180f, 0.250f) - n * 0.040f, new Vector3(1.20f, 0.35f, 0.06f), t.keyBed.localRotation);
            });
            Make("CameraPad", g =>
            {
                Transform On(string part) => At(g.transform, part, Forge.Anchor("campad", part)); Forge.Prop("campad", g.transform, "Body"); var c = g.AddComponent<Capture.CameraPad>(); c.screen = On("screen"); c.controls = On("controls"); c.back = On("back"); c.front = On("front"); c.lamps = g.GetComponentsInChildren<Renderer>().Where(r => r.name == "lamp").ToArray();
            });
            Make("Scoreboard", g => g.AddComponent<Scoreboard>()); Make("GridBoard", g => g.AddComponent<GridBoard>()); Make("ReflexWall", g => g.AddComponent<ReflexWall>()); Make("ShopCounter", g => g.AddComponent<ShopCounter>());
            Make("CostumeBoard", g => g.AddComponent<CostumeBoard>()); Make("Coach", g => { var c = g.AddComponent<Coach>(); c.ape = Ape(g.transform, false); c.clothes = c.ape.GetComponent<CosmeticMount>(); c.films = Forge.Load<TextAsset>(Forge.Resources + "Coach.bytes"); }); Make("Mannequin", g => { var m = g.AddComponent<Mannequin>(); m.ape = Ape(g.transform, false); m.clothes = m.ape.GetComponent<CosmeticMount>(); });
            Make("ShopStand", g => { var s = g.AddComponent<ShopStand>(); s.pivot = Forge.Child(g.transform, "Display", new Vector3(0f, 0.32f, 0f)).transform; });
            Make("Radio", g => { Forge.Prop("radio", g.transform, "Box", still: true); Forge.Speaker(g, Forge.Loop("den_radio"), 0.6f, 1f, 1.2f, 14f, true); var v = g.AddComponent<VolumeFollower>(); v.music = true; v.loudness = 0.6f; });
            Make("Swing", g => { Forge.Prop("swing", g.transform, "Seat"); g.AddComponent<Pendulum>().length = 5.2f; Forge.Box(g, new Vector3(0f, -5.2f, 0f), new Vector3(0.62f, 0.06f, 0.30f)); foreach (float x in new[] { -0.27f, 0.27f }) { var c = g.AddComponent<CapsuleCollider>(); c.center = new Vector3(x, -2.6f, 0f); c.height = 5.2f; c.radius = 0.028f; } Forge.Tagged(g.transform, SurfaceType.Rope, true); });
            Make("RopeSwing", g => { Forge.Prop("rope", g.transform, "Rope"); g.AddComponent<Pendulum>().length = 4f; var c = g.AddComponent<CapsuleCollider>(); c.center = new Vector3(0f, -2.1f, 0f); c.height = 4.2f; c.radius = 0.042f; foreach (float k in new[] { 0.55f, 0.70f, 0.85f, 1f }) Ball(g, new Vector3(0f, -4f * k, 0f), 0.075f); Forge.Tagged(g.transform, SurfaceType.Rope, true); });
            Make("MovingPlatform", g => { Forge.Prop("platform", g.transform, "Deck"); g.AddComponent<MovingPlatform>(); Forge.Box(g, new Vector3(0f, 0.02f, 0f), new Vector3(2.6f, 0.26f, 2.6f)); Forge.Tagged(g.transform, SurfaceType.Rubber, true); });
            Make("LaunchPad", g => { Forge.Prop("launchpad", g.transform, "Pad", still: true); var l = g.AddComponent<Launcher>(); l.radius = 0.85f; l.bed = g.GetComponentsInChildren<Transform>().First(t => t.name == "bed"); var c = Forge.Child(g.transform, "Solid"); Forge.Box(c, new Vector3(0f, 0.04f, 0f), new Vector3(1.5f, 0.08f, 1.5f)); Forge.Tagged(c.transform, SurfaceType.Rubber); });
            Make("Gate", g =>
            {
                var gate = g.AddComponent<MapGate>(); var s = Forge.Child(g.transform, "Shutter"); Forge.Prop("shutter", s.transform, "Slats"); Forge.Box(s, new Vector3(0f, 1.5f, 0f), new Vector3(3.2f, 3f, 0.12f)); Forge.Tagged(s.transform, SurfaceType.Metal, true); gate.shutter = s.transform; gate.motor = Forge.Speaker(g, Forge.Loop("motor"), 0.6f, 1f, 1f, 14f); g.AddComponent<VolumeFollower>().loudness = 0.6f;
                var lamp = Forge.Prop("gate_lamp", s.transform, "Lamp"); lamp.transform.localPosition = new Vector3(0f, 2.1f, 0.055f); lamp.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); gate.lamp = lamp.GetComponentsInChildren<Renderer>().First(r => r.name == "lamp");
            });
            Make("Campfire", g => { Fire(g, 1f); });
            Make("Hearth", g => { Fire(g, 0.62f); });
        }

        static void Fire(GameObject g, float size)
        {
            var cross = Forge.Keep("Flame", () => { var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); for (int i = 0; i < 3; i++) { float a = i * Mathf.PI / 3f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.36f; int k = v.Count; v.AddRange(new[] { -d, d, d + Vector3.up, -d + Vector3.up }); u.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }); t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); } var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.SetColors(Enumerable.Repeat(Color.white, v.Count).ToList()); m.RecalculateNormals(); m.RecalculateBounds(); return m; });
            var flame = Forge.Child(g.transform, "Flame"); flame.transform.localScale = Vector3.one * (size * 0.95f); Forge.Skin(flame, cross, Forge.Glow("M_Flame", "T_Flame", new Color(1.9f, 1.25f, 0.8f), 0.15f, 70f, 0.45f)); flame.AddComponent<Flame>();
            var sparks = Forge.Particles(Forge.Child(g.transform, "Sparks", new Vector3(0f, 0.3f * size, 0f)), Forge.Glow("M_Spark", "T_Glow", new Color(2.6f, 1.1f, 0.3f), 0.2f, 50f), 0, 9f * size, 1.6f, 0.022f, 0.5f, 40, Color.white); Forge.Emit(sparks, ParticleSystemShapeType.Sphere, Vector3.one, 0.16f * size); Forge.Drift(sparks, new Vector3(-0.15f, 0.7f, -0.15f), new Vector3(0.15f, 1.5f, 0.15f)); Forge.Wander(sparks, 0.35f, 0.9f);
            Forge.Speaker(g, Forge.Loop("fire"), 0.7f * size, 1f, 1f, 13f, true); g.AddComponent<VolumeFollower>().loudness = 0.7f * size;
        }
    }
}
