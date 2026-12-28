using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Larpilla.Arcade;
using Larpilla.Arena;
using Larpilla.Pets;
using Larpilla.Audio;
using Larpilla.Cosmetics;
using Larpilla.Fishing;
using Larpilla.Maps;
using Larpilla.Training;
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
            public MapLayout Map; public Transform Root, Things; public string Folder; public MapAtmosphere Air; public DayCycle Day; public WorldFacts.Map Facts;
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
            var ground = Forge.Mat($"M_{name}_World", "Larpilla/World", m => { m.SetTexture("_Albedo", Forge.Load<Texture2DArray>(atlas + "_Albedo.jpg")); m.SetTexture("_Surface", Forge.Load<Texture2DArray>(atlas + "_Surface.jpg")); m.SetTexture("_LightA", a); m.SetTexture("_LightB", b != null ? b : Texture2D.blackTexture); m.SetFloat("_LightRange", 6f); m.SetFloat("_RowFlip", flip); m.SetFloat("_Joins", Forge.Meshes(j.Folder + name + ".fbx").Any(k => k.Key.StartsWith("World") && k.Value.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord4)) ? 1f : 0f); m.SetFloat("_Sheen", name == "Grid" ? 0.35f : name == "City" || name == "Caves" ? 1.5f : name == "Den" ? 0.6f : 1f); if (name == "Den") m.SetFloat("_Detail", 0.55f); });
            var leaves = Forge.Mat($"M_{name}_Foliage", "Larpilla/Foliage", m => { m.SetFloat("_Wind", name == "Mountains" ? 0.12f : 0.35f); m.SetColor("_Fire", PulseColour(j.Map.pulse)); });
            var parent = Forge.Child(j.Root, "World").transform; var all = new Bounds(); bool any = false;
            foreach (var kv in Forge.Meshes(j.Folder + name + ".fbx"))
            {
                bool leaf = kv.Key.StartsWith("Foliage"), water = kv.Key.StartsWith("Water"); var g = Forge.Child(parent, kv.Key, layer: water ? 4 : 0); var r = Forge.Skin(g, kv.Value, leaf ? leaves : water ? Water(name, kv.Key) : ground);
                if (water) continue; j.Pulsing.Add(r); GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ReflectionProbeStatic); if (!leaf) { if (any) all.Encapsulate(r.bounds); else { all = r.bounds; any = true; } }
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
            m.SetTexture("_Noise", Forge.Tex("T_Noise")); bool stream = mesh.EndsWith("stream"), lake = mesh.EndsWith("lake"), sea = mesh.EndsWith("sea"), moon = mesh.EndsWith("moon"), cave = mesh.EndsWith("_cave"); m.SetVector("_Flow", stream ? new Vector4(0f, 0.16f, 0.35f, 0.38f) : lake ? new Vector4(0.01f, 0.012f, 0.18f, 0.16f) : new Vector4(0.03f, 0.04f, 0.30f, 0.34f));
            if (lake) { m.SetColor("_Shallow", new Color(0.10f, 0.42f, 0.46f)); m.SetColor("_Deep", new Color(0.01f, 0.06f, 0.10f)); m.SetFloat("_Alpha", 0.72f); m.SetFloat("_Foam", 0.08f); }
            if (map != "Lake") return; m.SetFloat("_Room", 0f); m.SetFloat("_Open", moon || cave ? 0.06f : 1f); m.SetFloat("_Alpha", 0.74f); m.SetFloat("_Foam", stream ? 0.24f : sea ? 0.13f : 0.07f); if (sea) m.SetVector("_Flow", new Vector4(0.020f, 0.014f, 0.10f, 0.30f));
            (Color near, Color far) = moon ? (new Color(0.20f, 0.34f, 0.85f), new Color(0.03f, 0.05f, 0.26f)) : cave ? (new Color(0.12f, 0.55f, 0.60f), new Color(0.01f, 0.12f, 0.18f)) : sea ? (new Color(0.10f, 0.64f, 0.72f), new Color(0.01f, 0.20f, 0.42f)) : stream ? (new Color(0.20f, 0.60f, 0.62f), new Color(0.03f, 0.24f, 0.32f)) : (new Color(0.15f, 0.66f, 0.62f), new Color(0.01f, 0.27f, 0.36f)); m.SetColor("_Shallow", near); m.SetColor("_Deep", far);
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
            if (m.name == "Plaza") { var d = j.Day = j.Root.gameObject.AddComponent<DayCycle>(); d.air = air; d.volume = volume; d.nightSound = Forge.Speaker(Forge.Child(j.Root, "Night Sound"), Forge.Loop("crickets"), 0f, 0f); }
            if (m.name == "Lake") { var d = j.Day = j.Root.gameObject.AddComponent<DayCycle>(); d.air = air; d.volume = volume; d.nightSound = Forge.Speaker(Forge.Child(j.Root, "Night Sound"), Forge.Loop("crickets"), 0f, 0f); var w = Forge.Child(j.Root, "Water").AddComponent<WaterVolume>(); w.charted = true; var hunt = Forge.Child(j.Root, "Coins").AddComponent<CoinHunt>(); hunt.map = m.name; hunt.places = Forge.Load<TextAsset>(Forge.Resources + "Coins" + m.name + ".json"); Forge.Child(j.Root, "Fish").AddComponent<FishSchool>().map = m.name; }
            bool night = m.name is "City" or "Grid"; air.sky = Forge.Mat($"M_Sky_{m.name}", "Larpilla/Sky", k => { k.SetTexture("_Noise", Forge.Tex("T_Noise")); k.SetColor("_Top", m.skyTop.gamma); k.SetColor("_Low", m.skyLow.gamma); k.SetFloat("_Strength", m.skyStrength); k.SetColor("_Floor", m.name == "Lake" ? new Color(0.02f, 0.22f, 0.40f, 1f) : Color.clear); k.SetFloat("_Stars", night ? 0.8f : 0f); k.SetFloat("_CloudAmount", !m.outdoors ? 0f : night ? 0.5f : 0.35f); k.SetColor("_Cloud", night ? new Color(0.32f, 0.17f, 0.42f) : m.name == "Mountains" ? Color.white : new Color(1f, 0.8f, 0.66f)); }); RenderSettings.skybox = air.sky;
        }

        // ---- things ------------------------------------------------------------------------------------------------

        static readonly string[] Alone = { "forest", "city", "cave", "mountain", "hangar", "backrooms" }; // beds of sound that surround you; the rest come from a place

        /// <summary>What to build for each kind of mark. Null: the mark is only information for the rules or the tests.</summary>
        static readonly Dictionary<string, Action<Job, MapMark>> Kinds = new Dictionary<string, Action<Job, MapMark>>
        {
            ["fishspot"] = null, ["icehole"] = null, ["lesson"] = (j, m) => Near(Empty(j, m, "How To Fish"), 34f).AddComponent<FishingLesson>(), ["portal"] = Arch, ["modegate"] = Mode, ["aquarium"] = Tank, ["runpad"] = null, ["machine"] = Machine, ["petboard"] = (j, m) => Near(Empty(j, m, "Pet Board"), 14f).AddComponent<PetBoard>().size = Size(m), ["petpen"] = (j, m) => { var p = Empty(j, m, "Pet Pen").AddComponent<PetPen>(); p.radius = m.radius; p.who = m.item.Split(' '); }, ["instrument"] = (j, m) => Near(Empty(j, m, "Band " + m.item), 40f).AddComponent<BandInstrument>().kind = (Instrument)m.index, ["arcadeboard"] = (j, m) => Near(Empty(j, m, "Arcade Board"), 20f).AddComponent<ArcadeBoard>().size = Size(m), ["toyshelf"] = (j, m) => Near(Empty(j, m, "Toy Shelf"), 12f).AddComponent<ToyShelf>().size = Size(m), ["drill"] = (j, m) => { var s = Near(Empty(j, m, "Sign " + m.item), 24f).AddComponent<DrillSign>(); s.move = m.item; s.index = m.index; s.size = Size(m); }, ["bell"] = (j, m) => { var g = Empty(j, m, "Bell " + m.item); var b = g.AddComponent<TrainingBell>(); b.move = m.item; b.index = m.index; b.bell = Forge.Prop("training_bell", g.transform, "Swing").transform; }, ["runboard"] = Runs, ["fountain"] = Fountain, ["swingdoor"] = (j, m) => { var d = Empty(j, m, "Door").AddComponent<SwingDoor>(); d.size = Size(m); d.right = m.index == 1; if (ColorUtility.TryParseHtmlString(m.item, out var c)) d.color = c; }, ["newsboard"] = (j, m) => Near(Empty(j, m, "News"), 18f).AddComponent<NewsBoard>().size = Size(m), ["adboard"] = (j, m) => { var a = Empty(j, m, "Advertisement").AddComponent<AdBoard>(); a.size = Size(m); a.first = m.index; }, ["butterflies"] = Butterflies, ["scale"] = (j, m) => Near(Put(j, m, "FishScale"), 34f), ["questboard"] = (j, m) => Near(Empty(j, m, "Quest Board"), j.Map.name == "Plaza" ? 16f : 26f).AddComponent<QuestBoard>().size = Size(m),
            ["rodrack"] = (j, m) => Near(Empty(j, m, "Rod Rack"), 20f).AddComponent<RodRack>().size = new Vector2(3.2f, m.height), ["baitbar"] = (j, m) => Near(Empty(j, m, "Tackle Counter"), 20f).AddComponent<TackleCounter>().size = Size(m), ["fishbook"] = (j, m) => Near(Empty(j, m, "Larpopedia")).AddComponent<Larpopedia>().size = Size(m), ["fishwall"] = (j, m) => Near(Empty(j, m, "Trophies")).AddComponent<TrophyWall>().size = Size(m),
            ["spawn"] = null, ["entry"] = null, ["shop"] = null, ["slide"] = null, ["ball"] = null, ["throwable"] = null, // the last two are placed all at once, from the same facts the host uses
            ["computer"] = (j, m) => Put(j, m, "Computer").transform.localScale = Vector3.one * 1.25f, /* keys as wide as an ape's finger wants them */ ["camera"] = (j, m) => Put(j, m, "CameraPad"), ["label"] = (j, m) => Label(Empty(j, m, "Sign " + m.item), m.item, m.height, Inks[Mathf.Clamp(m.index, 0, Inks.Length - 1)], m.index != 4 ? Face.Title : Face.Body), ["radio"] = (j, m) => Put(j, m, "Radio"), ["counter"] = (j, m) => Put(j, m, "ShopCounter"), ["gridboard"] = (j, m) => { var b = Put(j, m, "GridBoard").GetComponent<GridBoard>(); b.size = Size(m); b.leave = m.index == 1; }, ["target"] = (j, m) => Put(j, m, "PracticeTarget"), ["gridcube"] = (j, m) => Put(j, m, "GridCube"), ["music"] = Music,
            ["ownerwall"] = (j, m) => Empty(j, m, "Owner Wall").AddComponent<OwnerWall>().size = Size(m),
            ["scoreboard"] = (j, m) => Near(Put(j, m, "Scoreboard"), j.Map.name == "Plaza" ? 16f : 30f).GetComponent<Scoreboard>().size = Size(m), ["arcade"] = (j, m) => Put(j, m, "ReflexWall").GetComponent<ReflexWall>().size = Size(m),
            ["mannequin"] = (j, m) => Put(j, m, "Mannequin").GetComponent<Mannequin>().costume = m.item, ["stand"] = (j, m) => { var s = Near(Put(j, m, "ShopStand"), 13f).GetComponent<ShopStand>(); s.index = m.index; s.shelf = m.item ?? ""; }, ["wardrobe"] = (j, m) => { var b = Near(Put(j, m, "CostumeBoard"), 13f).GetComponent<CostumeBoard>(); b.size = Size(m); b.first = m.index; }, ["campfire"] = (j, m) => Put(j, m, "Campfire"), ["hearth"] = (j, m) => Put(j, m, "Hearth"),
            ["ropeswing"] = (j, m) => { var g = Put(j, m, "RopeSwing"); float k = m.length > 0f ? m.length / 4f : 1f; g.transform.localScale = new Vector3(1f, k, 1f); g.GetComponent<Pendulum>().length = 4f * k; }, ["swing"] = (j, m) => Put(j, m, "Swing"),
            ["platform"] = (j, m) => { var p = Put(j, m, "MovingPlatform").GetComponent<MovingPlatform>(); p.distance = m.length; p.phase = m.index / 3f; p.period = 9f + m.index * 1.5f; },
            ["launchpad"] = (j, m) => Put(j, m, "LaunchPad").GetComponent<Launcher>().speed = m.height, ["trampoline"] = (j, m) => { var l = Empty(j, m, "Trampoline").AddComponent<Launcher>(); l.spring = true; l.radius = m.radius; l.speed = m.height; },
            ["watervolume"] = (j, m) => { var w = Empty(j, m, "Water").AddComponent<WaterVolume>(); w.radius = m.radius; w.depth = m.depth; },
            ["zipline"] = (j, m) => { var z = Empty(j, m, "Zip Line").AddComponent<ZipLine>(); z.end = m.target; z.whirr = Forge.Speaker(Forge.Child(z.transform, "Whirr"), Forge.Loop("zip"), 0f, 0.6f, 1f, 12f); },
            ["gate"] = Gate, ["mirror"] = Mirror, ["hoop"] = Hoop, ["cabinet"] = Cabinet, ["secret"] = Treasure, ["crown"] = Treasure, ["ambience"] = Ambience, ["echo"] = (j, m) => Echo(j, m.position, m.radius, m.radius * 2f, AudioReverbPreset.StoneCorridor),
            ["waterfall"] = Waterfall, ["sunshaft"] = Shaft, ["fireflies"] = Fireflies, ["drips"] = Drips, ["leaves"] = (j, m) => Weather(j, 1, 6f, 7f, 0.11f, 10f, new Color(0.85f, 0.55f, 0.22f), new Vector3(-0.5f, -1.1f, -0.4f), new Vector3(0.6f, -0.6f, 0.6f), 0.7f, null), ["snowfall"] = Snowfall, ["rain"] = Rain
        };

        static readonly Color[] Inks = { Palette.Teal, Palette.Hazard, Palette.Bone, Palette.Card, Palette.Bone, Palette.Ink };
        /// <summary>One of the games in the arcade. Its number says which.</summary>
        static void Machine(Job j, MapMark m)
        {
            var g = Near(Empty(j, m, "Machine " + m.item + " " + m.index % Machines.Each), 18f); ArcadeMachine a = Machines.KindOf(m.index) switch { MachineId.Hoops => g.AddComponent<HoopsMachine>(), MachineId.Bonk => g.AddComponent<BonkMachine>(), MachineId.Arms => g.AddComponent<ArmsMachine>(), MachineId.Beat => g.AddComponent<BeatMachine>(), MachineId.Claw => g.AddComponent<ClawMachine>(), _ => g.AddComponent<ScreenMachine>() }; a.index = m.index; if (a is BeatMachine b) b.clips = JsonUtility.FromJson<SongBook>(Forge.Load<TextAsset>(Forge.Resources + "Beat.json").text).songs.Select(s => Forge.Loop(s.clip)).ToArray();
        }
        static GameObject Near(GameObject g, float range = 26f) { g.AddComponent<NearOnly>().range = range; return g; }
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
            const float T = 0.09f; var frame = Forge.Child(g.transform, "Frame"); void Bar(Vector3 at, float turn, float length) { var b = Forge.Prop("plank", frame.transform, "Frame", still: true); b.transform.localPosition = at; b.transform.localRotation = Quaternion.Euler(0f, 0f, turn); b.transform.localScale = new Vector3(length, 1f, 1f); }
            foreach (int s in new[] { -1, 1 }) { Bar(new Vector3(0f, s * (m.height * 0.5f + T * 0.4f), 0.01f), 0f, m.width + T * 2f); Bar(new Vector3(s * (m.width * 0.5f + T * 0.4f), 0f, 0.008f), 90f, m.height + T); }
            Forge.Merge(frame, $"Frame_{Mathf.RoundToInt(m.width * 100)}_{Mathf.RoundToInt(m.height * 100)}");
            Near(Forge.Child(g.transform, "Legs Switch", new Vector3(-m.width * 0.5f - 0.05f, -0.40f, 0.055f)), 10f).AddComponent<LegsSwitch>(); // on the right as you look at it, where an ape can reach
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
                "Den" => (UnlockRule.CrowsNest, "YOU MADE IT TO THE TOP! THE REAL CROWN IS YOURS", "crown_gold"), "Forest" => (UnlockRule.CrowsNest, "THE CROW'S NEST! THE REAL CROWN IS YOURS", "crown_gold"), "Lake" => (UnlockRule.CrowsNest, "TOP OF THE LAKE! THE REAL CROWN IS YOURS", "crown_gold"), "City" => (UnlockRule.Free, "KING OF THE ROOFTOPS", "crown_cardboard"), "Mountains" => (UnlockRule.Free, "TOP OF THE WORLD", "crown_gold"),
                "golden_banana" => (UnlockRule.GoldenBanana, "THE GOLDEN BANANA! THERE IS A NEW BERET IN THE SHOP", "golden_banana"), "plaza_banana" => (UnlockRule.Free, "A BANANA ON A CUSHION. NOBODY SAW YOU", "golden_banana"), "plaza_hat" => (UnlockRule.Free, "YOU ARE STANDING ON A HAT", "token"), "plaza_joystick" => (UnlockRule.Free, "THE BIGGEST JOYSTICK IN TOWN. IT STEERS NOTHING", "token"), "plaza_alley" => (UnlockRule.Free, "SOMEBODY LOST A TOKEN BEHIND THE ARCADE", "token"), "golden_token" => (UnlockRule.Free, "A GOLDEN TOKEN. NO MACHINE TAKES THEM ANY MORE", "token"), "dragon_hoard" => (UnlockRule.Free, "YOU ROBBED A CARDBOARD DRAGON", "chest"), "ice_throne" => (UnlockRule.Free, "LONG MAY YOU REIGN, OR UNTIL IT MELTS", ""),
                _ => throw new InvalidOperationException("No treasure called " + what)
            };
            t.rule = (int)rule; t.line = line; t.secret = j.Map.name.ToUpperInvariant() + " " + what.Replace('_', ' ').ToUpperInvariant();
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
        /// <summary>Music that belongs to one map: as loud everywhere in it, silent outside, and turned down with the music slider.</summary>
        static void Music(Job j, MapMark m) { var g = Empty(j, m, "Music"); var s = Forge.Speaker(g, Forge.Loop(m.item), 0.5f, 1f, 24f, 60f, true); s.spread = 180f; var v = g.AddComponent<VolumeFollower>(); v.music = true; v.loudness = 0.5f; }
        static void Echo(Job j, Vector3 at, float near, float far, AudioReverbPreset kind) { var z = Forge.Child(j.Things, "Echo", at).AddComponent<AudioReverbZone>(); z.reverbPreset = kind; z.minDistance = near; z.maxDistance = far; }

        static void Waterfall(Job j, MapMark m)
        {
            var pool = j.Of("watervolume").OrderBy(w => (w.position - m.position).sqrMagnitude).Select(w => w.position).DefaultIfEmpty(Vector3.down).First(); if (pool == Vector3.down) { pool = j.Of("ambience").First(a => a.item == "waterfall").position; pool.y = 0f; } Vector3 far = pool - m.position; far.y = 0f; far.Normalize(); Vector3 across = Vector3.Cross(Vector3.up, far); float drop = m.position.y - pool.y;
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
        static void Snowfall(Job j, MapMark m)
        {
            if (m.radius <= 0f) { Weather(j, 2, 80f, 6f, 0.035f, 7f, Color.white, new Vector3(-0.9f, -1.6f, -0.6f), new Vector3(0.3f, -1.0f, 0.4f), 0.35f, null); return; } // falls everywhere in the map, or only over one cold corner of it
            var p = Forge.Particles(Forge.Child(j.Things, "Snow", m.position), Forge.Sprite("M_Snow_" + j.Map.name, Color.white), 2, 150f, 9f, 0.05f, 0f, 1500, Color.white); Forge.Emit(p, ParticleSystemShapeType.Box, new Vector3(m.radius * 1.7f, 1f, m.radius * 1.1f)); Forge.Drift(p, new Vector3(-0.7f, -1.5f, -0.5f), new Vector3(0.3f, -0.9f, 0.4f)); Forge.Wander(p, 0.35f, 0.3f); var turn = p.rotationOverLifetime; turn.enabled = true; turn.z = new ParticleSystem.MinMaxCurve(-1.4f, 1.4f);
        }
        static void Butterflies(Job j, MapMark m)
        {
            var p = Forge.Particles(Forge.Child(j.Things, "Butterflies", m.position), Forge.Sprite("M_Butterfly", Color.white), 3, m.index / 9f, 9f, 0.075f, 0.1f, m.index, Color.white); Forge.Emit(p, ParticleSystemShapeType.Box, new Vector3(m.radius * 2f, 1.6f, m.radius * 2f)); Forge.Wander(p, 1.5f, 0.6f); var main = p.main; main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.72f, 0.20f), new Color(0.45f, 0.75f, 1f));
            var flap = p.sizeOverLifetime; flap.enabled = true; flap.separateAxes = true; var k = new AnimationCurve(); for (int i = 0; i <= 40; i++) k.AddKey(i / 40f, i % 2 == 0 ? 1f : 0.25f); flap.x = new ParticleSystem.MinMaxCurve(1f, k); flap.y = flap.z = new ParticleSystem.MinMaxCurve(1f);
        }
        static void Arch(Job j, MapMark m)
        {
            var g = Empty(j, m, "Way to " + m.map); var p = g.AddComponent<Portal>(); p.place = (byte)Array.IndexOf(Places.Maps, m.map); p.size = Size(m); var pane = Forge.Child(g.transform, "Shimmer", new Vector3(0f, m.height * 0.5f, 0f)); p.pane = Forge.Skin(pane, Forge.Pane(m.width, m.height), Forge.Glow("M_Portal", "T_Glow", new Color(0.18f, 0.85f, 0.75f), 0.4f, 70f, 0.15f)); var back = Forge.Child(g.transform, "Shimmer Back", new Vector3(0f, m.height * 0.5f, 0f), Quaternion.Euler(0f, 180f, 0f)); Forge.Skin(back, Forge.Pane(m.width, m.height), p.pane.sharedMaterial);
            var s = Forge.Particles(Forge.Child(g.transform, "Sparks", new Vector3(0f, m.height * 0.5f, 0f)), Forge.Glow("M_PortalSpark", "T_Glow", new Color(0.4f, 1.7f, 1.4f), 0.2f, 45f), 0, 16f, 1.8f, 0.05f, 0.12f, 60, Color.white); Forge.Emit(s, ParticleSystemShapeType.Box, new Vector3(m.width * 0.9f, m.height * 0.9f, 0.1f)); Forge.Wander(s, 0.4f, 0.5f);
        }
        static bool Outside(Job j) => j.Map.name is "Lake" or "Plaza";
        /// <summary>The way into a game: a curtain of light with sparks in it. ModeGate does the talking.</summary>
        static void Mode(Job j, MapMark m)
        {
            var g = Empty(j, m, "Gate " + m.map); var p = g.AddComponent<ModeGate>(); p.place = (byte)Array.IndexOf(Places.Maps, m.map); p.size = Size(m); p.title = m.item; p.left = m.index == 1; bool grid = m.map == "Grid"; var c = grid ? new Color(0.75f, 0.12f, 0.95f) : new Color(0.10f, 0.62f, 0.85f);
            var pane = Forge.Child(g.transform, "Curtain", new Vector3(0f, m.height * 0.5f, 0f)); p.pane = Forge.Skin(pane, Forge.Pane(m.width, m.height), Forge.Glow("M_Mode_" + m.map, "T_Glow", c, 0.4f, 70f, 0.15f));
            var s = Forge.Particles(Forge.Child(g.transform, "Sparks", new Vector3(0f, m.height * 0.5f, 0.05f)), Forge.Glow("M_ModeSpark_" + m.map, "T_Glow", c * 2f, 0.2f, 45f), 0, 22f, 1.8f, 0.05f, 0.12f, 70, Color.white); Forge.Emit(s, ParticleSystemShapeType.Box, new Vector3(m.width * 0.9f, m.height * 0.9f, 0.1f)); Forge.Wander(s, 0.4f, 0.5f);
        }
        static void Tank(Job j, MapMark m)
        {
            var g = Empty(j, m, "Aquarium"); var a = g.AddComponent<Aquarium>(); a.size = new Vector3(m.width, m.height, 0.55f); a.sea = m.item == "sea"; var box = Forge.Child(g.transform, "Solid"); Forge.Box(box, new Vector3(0f, 0f, 0.29f), new Vector3(m.width + 0.26f, m.height + 0.26f, 0.60f)); Forge.Tagged(box.transform, SurfaceType.Glass);
            var glass = Forge.Child(g.transform, "Glass", new Vector3(0f, 0f, 0.565f)); Forge.Skin(glass, Forge.Pane(m.width, m.height), Forge.Glow("M_TankGlass", "T_Glow", new Color(0.02f, 0.07f, 0.08f), 0.02f, 60f));
            var b = a.bubbles = Forge.Particles(Forge.Child(g.transform, "Bubbles", new Vector3(0f, -m.height * 0.5f + 0.16f, 0.28f)), Forge.Mat("M_Auras", "Larpilla/Particle", x => { x.SetTexture("_MainTex", Forge.Tex("T_Auras")); x.SetColor("_Color", Color.white); }), 0, 14f, 3.6f, 0.045f, 0f, 70, Color.white, false); var pages = b.textureSheetAnimation; pages.enabled = true; pages.numTilesX = pages.numTilesY = 4; pages.animation = ParticleSystemAnimationType.WholeSheet; pages.frameOverTime = 0f; pages.startFrame = 0.1f / 16f; Forge.Emit(b, ParticleSystemShapeType.Box, new Vector3(m.width * 0.9f, 0.02f, 0.3f)); var v = b.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local; v.x = 0f; v.y = (m.height - 0.25f) / 4.7f; v.z = 0f; var main = b.main; main.playOnAwake = false;
        }
        /// <summary>The board of the timed runs, and with it the runs themselves and the coach.</summary>
        static void Runs(Job j, MapMark m) { Near(Empty(j, m, "Run Board"), 22f).AddComponent<RunBoard>().size = Size(m); Forge.Child(j.Things, "Runs").AddComponent<RunYard>().map = j.Map.name; Put(j, m, "Coach"); }
        /// <summary>Water running over the rim of the upper bowl, all the way round.</summary>
        static void Fountain(Job j, MapMark m)
        {
            var p = Forge.Particles(Forge.Child(j.Things, "Fountain", m.position, Quaternion.Euler(-90f, 0f, 0f)), Forge.Sprite("M_Fountain", new Color(0.80f, 0.93f, 1f, 0.75f)), 0, 260f, 0.42f, 0.055f, 0.55f, 200, Color.white); Forge.Emit(p, ParticleSystemShapeType.Circle, Vector3.one, m.radius); var s = p.shape; s.radiusThickness = 0f; var main = p.main; main.gravityModifier = 1f; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var r = p.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1.6f;
        }
        static void Rain(Job j, MapMark m)
        {
            var w = Weather(j, 0, Outside(j) ? 520f : 260f, 9f, Outside(j) ? 0.019f : 0.012f, 1.1f, Outside(j) ? new Color(0.80f, 0.90f, 1f, 0.62f) : new Color(0.55f, 0.62f, 0.85f, 0.35f), new Vector3(-0.6f, -13f, -0.2f), new Vector3(-0.2f, -11f, 0.2f), 0f, "rain"); var r = w.weather.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.035f; r.lengthScale = Outside(j) ? 2.5f : 1f; if (j.Day != null) { j.Day.rain = w; j.Day.rainSound = w.sound; w.sound = null; } // here the sky decides when
        }

        // ---- things that need the whole map ------------------------------------------------------------------------

        static void Together(Job j)
        {
            foreach (var p in j.Facts.props) { var g = (GameObject)PrefabUtility.InstantiatePrefab(Forge.Load<GameObject>(Forge.Resources + "Toys/" + p.kind + ".prefab"), j.Things); g.transform.position = p.at; g.GetComponent<Throwable>().id = (ushort)p.id; }
        }
    }
}
