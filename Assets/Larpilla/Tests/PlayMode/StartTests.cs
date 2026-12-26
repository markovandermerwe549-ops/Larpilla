using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Larpilla.Maps;
using Larpilla.Player;
using Larpilla.Room;
using Larpilla.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>Plays the real game from its first scene and visits every map. Set LARPILLA_SHOTS to a folder to keep pictures.</summary>
    public sealed class StartTests
    {
        [SetUp] public void Begin() => Services.StayOffline = true;
        [TearDown] public void End() => Services.StayOffline = false;

        readonly List<string> errors = new List<string>();
        void Hear(string text, string stack, LogType type) { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(text + "\n" + stack); }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheGameStartsAndEveryMapHoldsThePlayer()
        {
            LogAssert.ignoreFailingMessages = true; Application.logMessageReceived += Hear;
            try
            {
                yield return SceneManager.LoadSceneAsync("Boot"); float start = Time.realtimeSinceStartup;
                yield return Shot("0_titles", 2.2f);
                while (UnityEngine.Object.FindAnyObjectByType<BootScreen>() != null) { Assert.Less(Time.realtimeSinceStartup - start, 60f, "The titles never ended.\n" + string.Join("\n", errors)); yield return null; }
                Assert.AreEqual("Den", MapAtmosphere.CurrentMap); var player = LocalPlayer.Instance; var lost = new List<string>();
                foreach (var map in WorldFacts.Shipped.maps)
                {
                    float asked = Time.realtimeSinceStartup; MapStreamer.Instance.Request(map.name, true); while (!MapStreamer.Instance.IsReady(map.name)) { Assert.Less(Time.realtimeSinceStartup - asked, 40f, map.name + " did not load"); yield return null; }
                    Vector3 at = map.spawns[0]; player.Teleport(at, map.name == "Den" ? 180f : 0f); float until = Time.time + 1.6f; while (Time.time < until) yield return null;
                    if (Vector3.Distance(player.Body.HeadPosition, at) > 1.6f) lost.Add($"{map.name}: put at {at}, ended at {player.Body.HeadPosition}"); if (MapAtmosphere.CurrentMap != map.name) lost.Add($"{map.name}: the game thinks this is {MapAtmosphere.CurrentMap}");
                    yield return Shot("1_" + map.name, 0f); if (map.name != "Den") MapStreamer.Instance.Release(map.name);
                }
                // a real room over the network layer, hosted here
                var room = Networking.NetRoom.Instance; Assert.IsTrue(room.StartLocal(true), "The room would not open."); float opened = Time.realtimeSinceStartup;
                while (!room.IsOpen) { Assert.Less(Time.realtimeSinceStartup - opened, 10f, "The host never got into its own room.\n" + string.Join("\n", errors)); yield return null; }
                Assert.AreEqual(1, room.Client.Count); room.Leave(); yield return null; yield return null;
                Assert.IsEmpty(lost, string.Join("\n", lost)); Assert.IsEmpty(errors, string.Join("\n----\n", errors.Distinct().Take(12)));
            }
            finally { Application.logMessageReceived -= Hear; }
        }

        [Test] public void OnlyAHostCanTurnYouAway()
        {
            foreach (string netcode in new[] { "[Disconnect Event][Client-1][TransportClientId-4294967296][ProtocolTimeout] Connection closed due to timed out.", "Disconnected due to host shutting down.", "Something Unity thinks of next year" }) Assert.AreEqual("CONNECTION LOST", Networking.NetRoom.Said(netcode));
            foreach (string host in new[] { "ROOM IS FULL", "UPDATE YOUR GAME TO JOIN", "BANNED FOR 3 DAYS", "YOU WERE REMOVED FROM THIS ROOM" }) Assert.AreEqual(host, Networking.NetRoom.Said(host)); Assert.AreEqual("", Networking.NetRoom.Said(null));
        }

        static IEnumerator Shot(string name, float wait)
        {
            float until = Time.time + wait; while (Time.time < until) yield return null; string folder = Environment.GetEnvironmentVariable("LARPILLA_SHOTS"); if (string.IsNullOrEmpty(folder) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) yield break;
            var cam = LocalPlayer.Instance.eyes; var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); RenderTexture.active = null; File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), t.EncodeToJPG(90)); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(t);
        }
    }
}
