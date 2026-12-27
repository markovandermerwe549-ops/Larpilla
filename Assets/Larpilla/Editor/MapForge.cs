using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Larpilla.Audio;
using Larpilla.Cosmetics;
using Larpilla.Maps;
using Larpilla.Physics;
using Larpilla.Room;
using Larpilla.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Larpilla.EditorTools
{
    /// <summary>
    /// Turns each map's meshes, light and layout file into a Unity scene. The layout says what goes where; this says
    /// what each thing is. A kind it does not know stops the build instead of being quietly left out.
    /// </summary>
    public static class MapForge
    {
        sealed class Job
        {
            public MapLayout Map; public Transform Root, Things; public string Folder; public MapAtmosphere Air; public WorldFacts.Map Facts;
            public readonly List<AudioSource> Ambience = new List<AudioSource>(); public readonly List<Renderer> Pulsing = new List<Renderer>();
            public IEnumerable<MapMark> Of(string kind) => Map.marks.Where(m => m.kind == kind).OrderBy(m => m.index);
        }

        public static void All() { var facts = JsonUtility.FromJson<WorldFacts>(File.ReadAllText(Forge.Resources + "WorldFacts.json")); foreach (string name in MapStreamer.All) Build(name, facts); }

        static void Build(string name, WorldFacts facts)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); QuietLighting();
            var j = new Job { Folder = Forge.Root + "Maps/" + name + "/", Root = new GameObject(name).transform, Facts = facts.Find(name) }; j.Map = JsonUtility.FromJson<MapLayout>(File.ReadAllText(j.Folder + name + "_Layout.json")); j.Things = Forge.Child(j.Root, "Things").transform;
            World(j); Solid(j); Air(j); foreach (var m in j.Map.marks) if (Kinds.TryGetValue(m.kind, out var place)) place?.Invoke(j, m); else throw new InvalidOperationException($"{name}: nothing knows how to build a '{m.kind}'.");
            Together(j); j.Air.ambience = j.Ambience.ToArray(); Forge.Folder(Forge.Scenes); EditorSceneManager.SaveScene(scene, Forge.Scenes + name + ".unity");
        }

        /// <summary>All light is baked by the art pipeline, so Unity's own baking stays out of the way.</summary>
        public static void QuietLighting()
        {
            string path = Forge.Root + "Settings/Quiet.lighting"; var s = Forge.TryLoad<LightingSettings>(path); if (s == null) { s = new LightingSettings { bakedGI = false, realtimeGI = false }; AssetDatabase.CreateAsset(s, path); }
            Lightmapping.lightingSettings = s; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.fog = false; RenderSettings.skybox = null;
        }

        // ---- the world itself --------------------------------------------------------------------------------------

        static string AtlasName(string a) => char.ToUpperInvariant(a[0]) + a.Substring(1);
        static Color PulseColour(string pulse) => pulse == "fire" ? new Color(1f, 0.6f, 0.25f) : pulse == "crystal" ? new Color(0.3f, 0.8f, 1f) : new Color(1f, 0.9f, 0.7f);

        static void World(Job j)
        {
            string name = j.Map.name, atlas = Forge.Root + "Textures/T_" + AtlasName(j.Map.atlas); var a = Forge.Load<Texture2D>(j.Folder + $"T_{name}_LightA.png"); var b = Forge.TryLoad<Texture2D>(j.Folder + $"T_{name}_LightB.png"); float flip = Forge.RowFlip();
            var ground = Forge.Mat($"M_{name}_World", "Larpilla/World", m => { m.SetTexture("_Albedo", Forge.Load<Texture2DArray>(atlas + "_Albedo.jpg")); m.SetTexture("_Surface", Forge.Load<Texture2DArray>(atlas + "_Surface.jpg")); m.SetTexture("_LightA", a); m.SetTexture("_LightB", b != null ? b : Texture2D.blackTexture); m.SetFloat("_LightRange", 6f); m.SetFloat("_RowFlip", flip); m.SetFloat("_Sheen", name == "City" || name == "Caves" ? 1.5f : name == "Den" ? 0.6f : 1f); if (name == "Den") m.SetFloat("_Detail", 0.55f); });
            var leaves = Forge.Mat($"M_{name}_Foliage", "Larpilla/Foliage", m => { m.SetFloat("_Wind", name == "Mountains" ? 0.12f : 0.35f); m.SetColor("_Fire", PulseColour(j.Map.pulse)); });
            var parent = Forge.Child(j.Root, "World").transform; var all = new Bounds(); bool any = false;
            foreach (var kv in Forge.Meshes(j.Folder + name + ".fbx"))
            {
                bool leaf = kv.Key.StartsWith("Foliage"), water = kv.Key.StartsWith("Water"); var g = Forge.Child(parent, kv.Key, layer: water ? 4 : 0); var r = Forge.Skin(g, kv.Value, leaf ? leaves : water ? Water(name, kv.Key) : ground);
                if (water) continue; j.Pulsing.Add(r); GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic | (leaf ? 0 : StaticEditorFlags.OccluderStatic)); if (!leaf) { if (any) all.Encapsulate(r.bounds); else { all = r.bounds; any = true; } }
            }
            // The art pipeline and Unity must agree about axes and scale, or nothing below lands where it should.
            if (!any || !all.Intersects(j.Map.Bounds) || (all.center - j.Map.Bounds.center).magnitude > j.Map.Bounds.extents.magnitude * 0.5f) throw new InvalidOperationException($"{name}: imported meshes span {all}, but the layout expects {j.Map.Bounds}. Check the FBX import settings (scale 1, no axis conversion).");
            var probe = Forge.Child(j.Root, "Reflections", Centre(j) + Vector3.up * 2.2f).AddComponent<ReflectionProbe>(); probe.mode = ReflectionProbeMode.Custom; probe.customBakedTexture = Forge.Load<Cubemap>(j.Folder + $"T_{name}_Reflect.png"); probe.intensity = 2f; probe.size = j.Map.Bounds.size * 2f; // rendered by the art pipeline at half strength, so highlights fit in an ordinary picture
            Lamp(j);
        }
        /// <summary>Where players arrive, which is as good a place as any to stand and look around.</summary>
        static Vector3 Centre(Job j) => j.Of("spawn").First().position;

        static void Lamp(Job j)
        {
            var g = Forge.Child(j.Root, "Shadow Sun"); g.transform.rotation = Quaternion.LookRotation(-(j.Map.outdoors && j.Map.sun.y < 0.95f ? new Vector3(j.Map.sun.x, Mathf.Max(j.Map.sun.y, 0.55f), j.Map.sun.z) : new Vector3(0.18f, 1f, 0.12f)).normalized);
            var l = g.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1f; l.shadows = LightShadows.Soft; l.shadowStrength = 1f; l.enabled = false; var s = g.AddComponent<ShadowSun>(); s.map = j.Map.name; s.strength = j.Map.outdoors ? 0.55f : 0.45f;
        }

        static Material Water(string map, string mesh) => Forge.Mat("M_" + mesh.Replace("Water_", map + "_"), "Larpilla/Water", m =>
        {
            m.SetTexture("_Noise", Forge.Tex("T_Noise")); bool stream = mesh.EndsWith("stream"), lake = mesh.EndsWith("lake"); m.SetVector("_Flow", stream ? new Vector4(0f, 0.16f, 0.35f, 0.38f) : lake ? new Vector4(0.01f, 0.012f, 0.18f, 0.16f) : new Vector4(0.03f, 0.04f, 0.30f, 0.34f));
            if (lake) { m.SetColor("_Shallow", new Color(0.10f, 0.42f, 0.46f)); m.SetColor("_Deep", new Color(0.01f, 0.06f, 0.10f)); m.SetFloat("_Alpha", 0.72f); m.SetFloat("_Foam", 0.08f); }
        });

        static void Solid(Job j)
        {
            var parent = Forge.Child(j.Root, "Collision").transform; int n = 0;
            foreach (var kv in Forge.Meshes(j.Folder + j.Map.name + "_Collision.fbx")) { var g = Forge.Child(parent, kv.Key); var c = g.AddComponent<MeshCollider>(); c.sharedMesh = kv.Value; Forge.Tagged(c, (SurfaceType)Enum.Parse(typeof(SurfaceType), kv.Key.Split('_')[1])); n++; }
            if (n == 0) throw new InvalidOperationException(j.Map.name + " has no collision.");
        }

        static void Air(Job j)
        {
            var m = j.Map; var pulse = j.Root.gameObject.AddComponent<LightPulse>(); pulse.pattern = (LightPulse.Pattern)Enum.Parse(typeof(LightPulse.Pattern), AtlasName(m.pulse)); pulse.targets = j.Pulsing.ToArray();
            var volume = j.Root.gameObject.AddComponent<LightVolume>(); volume.data = Forge.Load<TextAsset>(j.Folder + m.name + "_LightVolume.bytes"); volume.pulse = pulse;
            var air = j.Air = j.Root.gameObject.AddComponent<MapAtmosphere>(); air.mapName = m.name; air.bounds = m.Bounds; air.fog = m.fog; air.fogSun = m.fogSun; air.skyTop = m.skyTop; air.skyLow = m.skyLow; air.fogDensity = m.fogDensity; air.skyStrength = m.skyStrength; air.sun = m.sun.normalized; air.outdoors = m.outdoors;
            bool night = m.name == "City"; air.sky = Forge.Mat($"M_Sky_{m.name}", "Larpilla/Sky", k => { k.SetTexture("_Noise", Forge.Tex("T_Noise")); k.SetColor("_Top", m.skyTop.gamma); k.SetColor("_Low", m.skyLow.gamma); k.SetFloat("_Strength", m.skyStrength); k.SetFloat("_Stars", night ? 0.8f : 0f); k.SetFloat("_CloudAmount", !m.outdoors ? 0f : night ? 0.5f : 0.35f); k.SetColor("_Cloud", night ? new Color(0.32f, 0.17f, 0.42f) : m.name == "Mountains" ? Color.white : new Color(1f, 0.8f, 0.66f)); }); RenderSettings.skybox = air.sky;
        }

        // ---- things ------------------------------------------------------------------------------------------------

        static readonly string[] Alone = { "forest", "city", "cave", "mountain", "hangar", "backrooms" }; // beds of sound that surround you; the rest come from a place

        /// <summary>What to build for each kind of mark. Null: the mark is only information for the rules or the tests.</summary>
        static readonly Dictionary<string, Action<Job, MapMark>> Kinds = new Dictionary<string, Action<Job, MapMark>>
        {
            ["spawn"] = null, ["entry"] = null, ["hide"] = null, ["shop"] = null, ["patrol"] = null, ["slide"] = null, ["ball"] = null, ["throwable"] = null, ["checkpoint"] = null, // the last three are placed all at once, from the same facts the host uses
            ["computer"] = (j, m) => Put(j, m, "Computer"), ["camera"] = (j, m) => Put(j, m, "CameraPad"), ["label"] = (j, m) => Label(Empty(j, m, "Sign " + m.item), m.item, m.height, Inks[Mathf.Clamp(m.index, 0, Inks.Length - 1)], m.index < 4 ? Face.Title : Face.Body), ["radio"] = (j, m) => Put(j, m, "Radio"), ["counter"] = (j, m) => Put(j, m, "ShopCounter"), ["fuse"] = (j, m) => Put(j, m, "FuseBox").GetComponent<FuseBox>().index = m.index, ["exit"] = (j, m) => Put(j, m, "ExitDoor"), ["gravitydial"] = (j, m) => Put(j, m, "GravityDial"),
            ["scoreboard"] = (j, m) => Put(j, m, "Scoreboard").GetComponent<Scoreboard>().size = Size(m), ["modeboard"] = (j, m) => Put(j, m, "ModeBoard").GetComponent<ModeBoard>().size = Size(m), ["parkourboard"] = (j, m) => Put(j, m, "ParkourBoard").GetComponent<ParkourBoard>().size = Size(m), ["arcade"] = (j, m) => Put(j, m, "ReflexWall").GetComponent<ReflexWall>().size = Size(m), ["dispenser"] = (j, m) => Put(j, m, "ToyDispenser").GetComponent<ToyDispenser>().size = Size(m),
            ["board"] = (j, m) => Put(j, m, "NoticeBoard"), ["stand"] = (j, m) => Put(j, m, "ShopStand").GetComponent<ShopStand>().index = m.index, ["campfire"] = (j, m) => Put(j, m, "Campfire"), ["hearth"] = (j, m) => Put(j, m, "Hearth"),
            ["ropeswing"] = (j, m) => { var g = Put(j, m, "RopeSwing"); float k = m.length > 0f ? m.length / 4f : 1f; g.transform.localScale = new Vector3(1f, k, 1f); g.GetComponent<Pendulum>().length = 4f * k; }, ["swing"] = (j, m) => Put(j, m, "Swing"),
            ["platform"] = (j, m) => { var p = Put(j, m, "MovingPlatform").GetComponent<MovingPlatform>(); p.distance = m.length; p.phase = m.index / 3f; p.period = 9f + m.index * 1.5f; },
            ["launchpad"] = (j, m) => Put(j, m, "LaunchPad").GetComponent<Launcher>().speed = m.height, ["trampoline"] = (j, m) => { var l = Empty(j, m, "Trampoline").AddComponent<Launcher>(); l.spring = true; l.radius = m.radius; l.speed = m.height; },
            ["watervolume"] = (j, m) => { var w = Empty(j, m, "Water").AddComponent<WaterVolume>(); w.radius = m.radius; w.depth = m.depth; }, ["gravity"] = (j, m) => Empty(j, m, "Gravity Chamber").AddComponent<GravityZone>().size = new Vector3(m.width, m.height, m.length),
            ["zipline"] = (j, m) => { var z = Empty(j, m, "Zip Line").AddComponent<ZipLine>(); z.end = m.target; z.whirr = Forge.Speaker(Forge.Child(z.transform, "Whirr"), Forge.Loop("zip"), 0f, 0.6f, 1f, 12f); },
            ["gate"] = Gate, ["mirror"] = Mirror, ["hoop"] = Hoop, ["cabinet"] = Cabinet, ["secret"] = Treasure, ["crown"] = Treasure, ["ambience"] = Ambience, ["echo"] = (j, m) => Echo(j, m.position, m.radius, m.radius * 2f, AudioReverbPreset.StoneCorridor),
            ["waterfall"] = Waterfall, ["sunshaft"] = Shaft, ["fireflies"] = Fireflies, ["drips"] = Drips, ["leaves"] = (j, m) => Weather(j, 1, 6f, 7f, 0.11f, 10f, new Color(0.85f, 0.55f, 0.22f), new Vector3(-0.5f, -1.1f, -0.4f), new Vector3(0.6f, -0.6f, 0.6f), 0.7f, null), ["snowfall"] = (j, m) => Weather(j, 2, 80f, 6f, 0.035f, 7f, Color.white, new Vector3(-0.9f, -1.6f, -0.6f), new Vector3(0.3f, -1.0f, 0.4f), 0.35f, null), ["rain"] = Rain
        };

        static readonly Color[] Inks = { Palette.Teal, Palette.Hazard, Palette.Bone, Palette.Card, Palette.Bone };
        static Vector2 Size(MapMark m) => new Vector2(m.width, m.height);
        static GameObject Put(Job j, MapMark m, string prefab) => Forge.Use(prefab, j.Things, m.position, m.Rotation);
        static GameObject Empty(Job j, MapMark m, string name) { var g = Forge.Child(j.Things, name); g.transform.SetPositionAndRotation(m.position, m.Rotation); return g; }

        static void Gate(Job j, MapMark m)
        {
            // Marks point out of the map. The player comes from inside, so the shutter's good side faces back.
            var g = Forge.Use("Gate", j.Things, m.position, m.Rotation * Quaternion.Euler(0f, 180f, 0f)); g.name = "Gate to " + m.map; var gate = g.GetComponent<MapGate>(); gate.map = m.map; gate.height = m.height; float w = m.width + 0.12f, h = m.height + 0.06f;
            gate.shutter.Find("Slats").localScale = new Vector3(w / 3.2f, h / 3f, 1f); var box = gate.shutter.GetComponent<BoxCollider>(); box.size = new Vector3(w, h, 0.12f); box.center = new Vector3(0f, h * 0.5f, 0f); gate.shutter.Find("Lamp").localPosition = new Vector3(0f, h * 0.70f, 0.055f);
        }

        static void Mirror(Job j, MapMark m)
        {
            var g = Empty(j, m, "Mirror"); var mirror = g.AddComponent<Mirror>(); mirror.size = Size(m); mirror.layers = ~Layers.Unseen;
            mirror.glass = Forge.Skin(Forge.Child(g.transform, "Glass"), Forge.Pane(m.width, m.height), Forge.Mat("M_Mirror", "Larpilla/Screen", k => { k.SetFloat("_Mirror", 1f); k.EnableKeyword("LARP_MIRROR"); }));
            const float T = 0.09f; void Bar(Vector3 at, float turn, float length) { var b = Forge.Prop("plank", g.transform, "Frame", still: true); b.transform.localPosition = at; b.transform.localRotation = Quaternion.Euler(0f, 0f, turn); b.transform.localScale = new Vector3(length, 1f, 1f); }
            foreach (int s in new[] { -1, 1 }) { Bar(new Vector3(0f, s * (m.height * 0.5f + T * 0.4f), 0.01f), 0f, m.width + T * 2f); Bar(new Vector3(s * (m.width * 0.5f + T * 0.4f), 0f, 0.008f), 90f, m.height + T); }
            Forge.Child(g.transform, "Legs Switch", new Vector3(-m.width * 0.5f - 0.05f, -0.40f, 0.055f)).AddComponent<LegsSwitch>(); // on the right as you look at it, where an ape can reach
        }

        static void Hoop(Job j, MapMark m)
        {
            var g = Empty(j, m, "Hoop"); var h = g.AddComponent<Hoop>(); h.radius = m.radius;
            var board = Forge.Child(g.transform, "Score"); board.transform.SetPositionAndRotation(m.position + m.Rotation * new Vector3(0f, 0.76f, -0.42f), m.Rotation); h.score = Label(board, "0", 0.22f, Palette.Hazard, Face.Mono);
            h.confetti = Forge.Particles(Forge.Child(g.transform, "Confetti", new Vector3(0f, 0.1f, 0f)), Forge.Sprite("M_Confetti", Color.white), 3, 0f, 1.6f, 0.06f, 2.6f, 60, Color.white); var main = h.confetti.main; main.playOnAwake = false; main.loop = false; main.gravityModifier = 0.5f; main.startColor = new ParticleSystem.MinMaxGradient(Palette.Hazard, Palette.Teal); var e = h.confetti.emission; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 34) }); Forge.Emit(h.confetti, ParticleSystemShapeType.Sphere, Vector3.one, 0.2f);
        }
        static LarpText Label(GameObject g, string text, float size, Color color, Face face) { var t = g.AddComponent<LarpText>(); g.GetComponent<MeshRenderer>().sharedMaterial = Forge.Load<Material>(Forge.Resources + "M_Text.mat"); t.Text = text; t.size = size; t.color = color; t.face = face; return t; }

        static void Cabinet(Job j, MapMark m)
        {
            var g = Empty(j, m, "Cabinet"); var c = g.AddComponent<ArcadeCabinet>(); c.note = m.index; g.transform.rotation = m.Rotation * Quaternion.Euler(-80f, 0f, 0f); // buttons on a nearly level deck
            var glow = Forge.Child(j.Things, "Cabinet Screen"); glow.transform.SetPositionAndRotation(m.position + m.Rotation * new Vector3(0f, 0.32f, -0.21f), m.Rotation * Quaternion.Euler(-14f, 0f, 0f)); c.screen = Forge.Skin(glow, Forge.Pane(0.58f, 0.46f), Forge.Glow("M_CabinetGlow", "T_Glow", Color.black, 0.05f, 30f));
        }

        static void Treasure(Job j, MapMark m)
        {
            bool crown = m.kind == "crown"; string what = crown ? j.Map.name : m.item; var g = Empty(j, m, "Treasure"); var t = g.AddComponent<TreasureSpot>(); t.spin = Forge.Child(g.transform, "Turntable").transform;
            (UnlockRule rule, string line, string model) = what switch
            {
                "Den" => (UnlockRule.CrowsNest, "YOU MADE IT TO THE TOP! THE REAL CROWN IS YOURS", "crown_gold"), "Forest" => (UnlockRule.CrowsNest, "THE CROW'S NEST! THE REAL CROWN IS YOURS", "crown_gold"), "City" => (UnlockRule.Free, "KING OF THE ROOFTOPS", "crown_cardboard"), "Mountains" => (UnlockRule.Free, "TOP OF THE WORLD", "crown_gold"),
                "golden_banana" => (UnlockRule.GoldenBanana, "THE GOLDEN BANANA! THERE IS A NEW BERET IN THE SHOP", "golden_banana"), "golden_token" => (UnlockRule.Free, "A GOLDEN TOKEN. NO MACHINE TAKES THEM ANY MORE", "token"), "dragon_hoard" => (UnlockRule.Free, "YOU ROBBED A CARDBOARD DRAGON", "chest"), "ice_throne" => (UnlockRule.Free, "LONG MAY YOU REIGN, OR UNTIL IT MELTS", ""),
                _ => throw new InvalidOperationException("No treasure called " + what)
            };
            t.rule = (int)rule; t.line = line;
            if (model.StartsWith("crown"))
            {   // the wearable itself, taken off its invisible head
                var mesh = Forge.Meshes(Forge.Root + "Cosmetics/Models/" + model + ".fbx").Values.First(); var c = Forge.Child(t.spin, model, -mesh.bounds.center * 1.3f); c.transform.localScale = Vector3.one * 1.3f; Forge.Skin(c, mesh, Forge.Props); c.AddComponent<ProbeLit>().still = true;
            }
            else if (model.Length > 0) { var c = Forge.Prop(model, t.spin, still: true); if (model == "chest") { c.transform.SetParent(g.transform, false); c.transform.localPosition = new Vector3(0f, -0.35f, 0f); } }
            t.sparkle = Forge.Particles(Forge.Child(g.transform, "Sparkle"), Forge.Glow("M_Treasure", "T_Glow", new Color(2.2f, 1.6f, 0.5f), 0.15f, 45f), 0, 5f, 1.1f, 0.05f, 0.12f, 60, Color.white); Forge.Emit(t.sparkle, ParticleSystemShapeType.Sphere, Vector3.one, 0.32f);
        }

        // ---- air, water and sound ----------------------------------------------------------------------------------

        static void Ambience(Job j, MapMark m)
        {
            bool bed = Alone.Contains(m.item); var g = Empty(j, m, "Sound of " + m.item); var s = bed ? Forge.Speaker(g, Forge.Loop(m.item), 0.55f, 0f) : Forge.Speaker(g, Forge.Loop(m.item), 0.8f, 1f, 3f, m.item == "wind" ? 42f : 28f); j.Ambience.Add(s);
            if (bed && !j.Map.outdoors) Echo(j, j.Map.Bounds.center, j.Map.Bounds.extents.magnitude * 0.7f, j.Map.Bounds.extents.magnitude, m.item == "cave" ? AudioReverbPreset.Cave : m.item == "hangar" ? AudioReverbPreset.Hangar : AudioReverbPreset.CarpetedHallway);
        }
        static void Echo(Job j, Vector3 at, float near, float far, AudioReverbPreset kind) { var z = Forge.Child(j.Things, "Echo", at).AddComponent<AudioReverbZone>(); z.reverbPreset = kind; z.minDistance = near; z.maxDistance = far; }

        static void Waterfall(Job j, MapMark m)
        {
            var pool = j.Of("watervolume").OrderBy(w => (w.position - m.position).sqrMagnitude).First().position; Vector3 far = pool - m.position; far.y = 0f; far.Normalize(); Vector3 across = Vector3.Cross(Vector3.up, far); float drop = m.position.y - pool.y;
            var sheet = Forge.Keep(j.Map.name + "_Fall", () =>
            {   // water leaves the rock sideways and drops like anything else
                const int Rows = 16, Columns = 6; var v = new List<Vector3>(); var u = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>(); float time = Mathf.Sqrt(2f * drop / 9.81f), run = 0f; Vector3 last = Vector3.zero;
                for (int r = 0; r <= Rows; r++)
                {
                    float s = time * r / Rows; Vector3 p = far * (1.3f + 2.2f * s) + Vector3.down * (0.5f * 9.81f * s * s); if (r > 0) run += (p - last).magnitude; last = p; float w = Mathf.Lerp(m.width * 0.66f, m.width * 1.08f, r / (float)Rows);
                    for (int i = 0; i <= Columns; i++) { float x = i / (float)Columns; v.Add(p + across * ((x - 0.5f) * w) - far * (Mathf.Pow(Mathf.Abs(x - 0.5f) * 2f, 2f) * 0.35f)); u.Add(new Vector2((x - 0.5f) * w, -run)); c.Add(new Color(x, 1f, 1f, 1f)); }
                }
                for (int r = 0; r < Rows; r++) for (int i = 0; i < Columns; i++) { int a = r * (Columns + 1) + i, b = a + Columns + 1; t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
                var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetUVs(0, u); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
            });
            var g = Forge.Child(j.Things, "Waterfall", m.position, layer: 4); Forge.Skin(g, sheet, Forge.Mat("M_Waterfall", "Larpilla/Water", k => { k.SetTexture("_Noise", Forge.Tex("T_Noise")); k.SetFloat("_Fall", 1f); k.EnableKeyword("LARP_FALL"); k.SetFloat("_Alpha", 0.9f); }));
            var foot = m.position + far * (1.3f + 2.2f * Mathf.Sqrt(2f * drop / 9.81f)); foot.y = pool.y; var mist = Forge.Particles(Forge.Child(j.Things, "Mist", foot + Vector3.up * 0.2f), Forge.Sprite("M_Mist", new Color(0.80f, 0.90f, 0.95f, 0.16f)), 0, 14f, 2.4f, 1.7f, 0.5f, 48, Color.white); Forge.Emit(mist, ParticleSystemShapeType.Box, new Vector3(m.width * 0.9f, 0.1f, 0.8f)); Forge.Drift(mist, new Vector3(-0.3f, 0.35f, 0.1f), new Vector3(0.3f, 0.9f, 0.7f));
        }

        static void Shaft(Job j, MapMark m)
        {
            var along = j.Map.sun.normalized; var g = Forge.Child(j.Things, "Sun Shaft", m.position - along * (m.height * 0.5f)); g.transform.rotation = Quaternion.FromToRotation(Vector3.up, along); var beam = Forge.Glow("M_SunShaft", "T_Glow", new Color(0.22f, 0.15f, 0.07f), 2.2f, 75f);
            foreach (float a in new[] { 0f, 90f }) Forge.Skin(Forge.Child(g.transform, "Beam", Vector3.zero, Quaternion.Euler(0f, a, 0f)), Forge.Pane(m.width, m.height), beam);
        }

        static void Fireflies(Job j, MapMark m)
        {
            var p = Forge.Particles(Forge.Child(j.Things, "Fireflies", m.position), Forge.Glow("M_Firefly", "T_Glow", new Color(1.6f, 1.5f, 0.35f), 0.4f, 45f), 0, m.index / 6f, 6f, 0.055f, 0.05f, m.index, Color.white); Forge.Emit(p, ParticleSystemShapeType.Box, new Vector3(m.radius * 2f, 2.4f, m.radius * 2f)); Forge.Wander(p, 0.55f, 0.35f);
        }

        static void Drips(Job j, MapMark m)
        {
            var p = Forge.Particles(Forge.Child(j.Things, "Drips", m.position), Forge.Glow("M_Drip", "T_Glow", new Color(0.35f, 0.9f, 1.1f), 0.3f, 40f), 0, m.index * 0.6f, 2.2f, 0.035f, 0f, 40, Color.white); var main = p.main; main.gravityModifier = 1f; Forge.Emit(p, ParticleSystemShapeType.Box, new Vector3(m.radius * 2f, 0.2f, m.radius * 2f));
        }

        static WeatherFollow Weather(Job j, int sprite, float rate, float above, float size, float life, Color colour, Vector3 slow, Vector3 fast, float wander, string sound)
        {
            var g = Forge.Child(j.Root, "Weather"); var w = g.AddComponent<WeatherFollow>(); w.map = j.Map.name; w.above = above; w.weather = Forge.Particles(g, Forge.Sprite("M_Weather_" + j.Map.name, colour), sprite, rate, life, size, 0f, Mathf.CeilToInt(rate * life * 1.4f) + 8, Color.white); Forge.Emit(w.weather, ParticleSystemShapeType.Box, new Vector3(26f, 1f, 26f)); Forge.Drift(w.weather, slow, fast); if (wander > 0f) Forge.Wander(w.weather, wander, 0.3f);
            if (sprite != 1) { var hit = w.weather.collision; hit.enabled = true; hit.type = ParticleSystemCollisionType.World; hit.mode = ParticleSystemCollisionMode.Collision3D; hit.quality = ParticleSystemCollisionQuality.Low; hit.collidesWith = 1; hit.lifetimeLoss = 1f; hit.bounce = 0f; hit.enableDynamicColliders = false; } // roofs keep the weather out
            var turn = w.weather.rotationOverLifetime; turn.enabled = sprite != 0; turn.z = new ParticleSystem.MinMaxCurve(-1.4f, 1.4f); if (sound != null) w.sound = Forge.Speaker(g, Forge.Loop(sound), 0f, 0f); return w;
        }
        static void Rain(Job j, MapMark m)
        {
            var w = Weather(j, 0, 260f, 9f, 0.012f, 1.1f, new Color(0.55f, 0.62f, 0.85f, 0.35f), new Vector3(-0.6f, -13f, -0.2f), new Vector3(-0.2f, -11f, 0.2f), 0f, "rain"); var r = w.weather.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.035f; r.lengthScale = 1f;
        }

        // ---- things that need the whole map ------------------------------------------------------------------------

        static void Together(Job j)
        {
            foreach (var p in j.Facts.props) { var g = (GameObject)PrefabUtility.InstantiatePrefab(Forge.Load<GameObject>(Forge.Resources + "Toys/" + p.kind + ".prefab"), j.Things); g.transform.position = p.at; g.GetComponent<Throwable>().id = (ushort)p.id; }
            var gates = j.Of("checkpoint").ToArray();
            if (gates.Length > 0)
            {
                var course = Forge.Child(j.Things, "Course").AddComponent<ParkourCourse>(); course.radius = gates[0].radius; var spots = new List<Transform>(); var rings = new List<Renderer>();
                for (int i = 0; i < gates.Length; i++)
                {   // every ring faces along the way you run through it
                    Vector3 way = gates[Mathf.Min(i + 1, gates.Length - 1)].position - gates[Mathf.Max(i - 1, 0)].position; way.y = 0f; var g = Forge.Use("Checkpoint", course.transform, gates[i].position, Quaternion.LookRotation(way.normalized)); g.name = i == 0 ? "Start" : "Gate " + i; spots.Add(g.transform); rings.Add(g.GetComponentsInChildren<Renderer>().First(r => r.name == "body"));
                }
                course.gates = spots.ToArray(); course.rings = rings.ToArray();
            }
            if (j.Of("patrol").Any()) Forge.Use("Understudy", j.Things, j.Of("patrol").First().position, Quaternion.identity);
            var lava = Forge.Child(j.Root, "Lava").AddComponent<LavaFloor>(); lava.level = j.Facts.lava; lava.hidden = j.Map.Bounds.min.y - 4f; Vector3 c = j.Map.Bounds.center, size = j.Map.Bounds.size;
            var flat = Forge.Keep("Sheet", () => { var v = new List<Vector3>(); var t = new List<int>(); const int N = 8; for (int y = 0; y <= N; y++) for (int x = 0; x <= N; x++) v.Add(new Vector3(x / (float)N - 0.5f, 0f, y / (float)N - 0.5f)); for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { int a = y * (N + 1) + x, b = a + N + 1; t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); } var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m; });
            var top = Forge.Child(lava.transform, "Surface", new Vector3(c.x, lava.hidden, c.z)); top.transform.localScale = new Vector3(size.x, 1f, size.z); lava.surface = Forge.Skin(top, flat, Forge.Mat("M_Lava", "Larpilla/Lava", m => m.SetTexture("_Noise", Forge.Tex("T_Noise")))); lava.surface.enabled = false; lava.bubbling = Forge.Speaker(lava.gameObject, Forge.Loop("lava"), 0f, 0f);
        }
    }
}
