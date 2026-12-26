using System;
using System.IO;
using System.Linq;
using Larpilla.Maps;
using Larpilla.Networking;
using Larpilla.Player;
using Larpilla.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Larpilla.EditorTools
{
    /// <summary>The first scene: the player, the network, the titles, and nothing else. Maps load around it.</summary>
    public static class BootForge
    {
        public const string Path = Forge.Scenes + "Boot.unity";

        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); MapForge.QuietLighting(); var den = JsonUtility.FromJson<MapLayout>(File.ReadAllText(Forge.Root + "Maps/Den/Den_Layout.json")); var home = den.marks.First(m => m.kind == "spawn");
            RenderSettings.skybox = Forge.Mat("M_Sky_Titles", "Larpilla/Sky", m => { m.SetTexture("_Noise", Forge.Tex("T_Noise")); m.SetColor("_Top", new Color(0.015f, 0.03f, 0.06f)); m.SetColor("_Low", new Color(0.03f, 0.30f, 0.30f)); m.SetFloat("_Strength", 0.55f); m.SetFloat("_Stars", 0.7f); m.SetFloat("_CloudAmount", 0.42f); m.SetColor("_Cloud", new Color(0.05f, 0.16f, 0.19f)); });

            var game = new GameObject("Game"); game.AddComponent<MapStreamer>(); game.AddComponent<GraphicsQuality>();
            // The titles play high above every map, on a floor only big enough to stand on.
            Vector3 stage = new Vector3(0f, 400f, 0f); var floor = Forge.Box(Forge.Child(null, "Title Floor", stage), new Vector3(0f, -0.1f, 0f), new Vector3(8f, 0.2f, 8f)); Forge.Tagged(floor, SurfaceType.Concrete);
            var player = ((GameObject)PrefabUtility.InstantiatePrefab(Forge.Load<GameObject>(Forge.Prefabs + "Player.prefab"))).GetComponent<LocalPlayer>(); player.transform.position = stage; var menu = player.GetComponentInChildren<WristMenu>(); menu.home = home.position; menu.homeYaw = home.yaw;

            var net = new GameObject("Network"); var transport = net.AddComponent<UnityTransport>(); var manager = net.AddComponent<NetworkManager>(); manager.NetworkConfig = new NetworkConfig { NetworkTransport = transport, ConnectionApproval = true, EnableSceneManagement = false, ForceSamePrefabs = false, TickRate = 30 }; manager.RunInBackground = true; manager.LogLevel = Unity.Netcode.LogLevel.Normal;
            var room = net.AddComponent<NetRoom>(); room.network = manager; room.transport = transport; room.player = player; room.remotePrefab = Forge.Load<GameObject>(Forge.Prefabs + "RemotePlayer.prefab").GetComponent<RemotePlayer>();
            // The online half lives in an assembly that can be switched off, so it is found by name.
            var online = Type.GetType("Larpilla.Online.OnlineServices, Larpilla.Online"); if (online != null) { var o = net.AddComponent(online); online.GetField("player").SetValue(o, player); online.GetField("room").SetValue(o, room); } else Debug.LogWarning("Built without online services (LARPILLA_OFFLINE is defined).");

            var titles = new GameObject("Titles") { layer = Layers.Stage }; var boot = titles.AddComponent<BootScreen>(); boot.player = player; boot.spawn = home.position; boot.spawnYaw = home.yaw; boot.stage = Forge.Child(titles.transform, "Stage", layer: Layers.Stage).transform;
            var logo = Forge.Prop("logo", boot.stage, "Logo", layer: Layers.Stage); boot.pieces = logo.transform.Cast<Transform>().OrderBy(t => t.name).ToArray();
            boot.shell = Forge.Skin(Forge.Child(titles.transform, "Dark", layer: Layers.Stage), Forge.Ball("Shell", true), Forge.Mat("M_Dark", "Larpilla/Fade", m => m.SetColor("_Color", new Color(0.004f, 0.008f, 0.012f)))); boot.shell.transform.localScale = Vector3.one * 0.5f;
            var dust = Forge.Particles(Forge.Child(titles.transform, "Dust", stage + Vector3.up, layer: Layers.Stage), Forge.Glow("M_TitleDust", "T_Glow", new Color(0.25f, 0.55f, 0.5f), 0.3f, 30f), 0, 9f, 7f, 0.035f, 0.03f, 80, Color.white); Forge.Emit(dust, ParticleSystemShapeType.Box, new Vector3(9f, 4f, 9f)); Forge.Wander(dust, 0.25f, 0.3f);
            Forge.Folder(Forge.Scenes); EditorSceneManager.SaveScene(scene, Path);
        }

        /// <summary>One set of occlusion data for all scenes, because Unity only ever uses one at a time.</summary>
        public static void Occlude()
        {
            var first = EditorSceneManager.OpenScene(Path, OpenSceneMode.Single); foreach (string map in MapStreamer.All) EditorSceneManager.OpenScene(Forge.Scenes + map + ".unity", OpenSceneMode.Additive);
            EditorSceneManager.SetActiveScene(first); StaticOcclusionCulling.smallestOccluder = 3.5f; StaticOcclusionCulling.smallestHole = 0.35f; StaticOcclusionCulling.backfaceThreshold = 100f; if (!StaticOcclusionCulling.Compute()) Debug.LogWarning("Occlusion culling was not baked. The game still runs, it just draws more than it needs to.");
            EditorSceneManager.SaveOpenScenes(); EditorSceneManager.OpenScene(Path, OpenSceneMode.Single);
        }
    }
}
