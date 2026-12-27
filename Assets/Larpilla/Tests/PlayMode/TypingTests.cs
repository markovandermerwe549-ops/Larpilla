using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Larpilla.Computer;
using Larpilla.Locomotion;
using Larpilla.Player;
using Larpilla.Protocol;
using Larpilla.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Larpilla.Tests
{
    /// <summary>
    /// Types on the computer the way people in headsets do: shaky, beside the middle of the key, at odd angles, low over
    /// the other keys and straight through the ones they press, because nothing solid stops them.
    /// </summary>
    public sealed class TypingTests
    {
        sealed class Sloppy : IPlayerInput
        {
            readonly System.Random dice; readonly Vector3[] tip = new Vector3[2]; readonly Quaternion[] turn = { Quaternion.identity, Quaternion.identity }; Vector3 from, to; Quaternion turnFrom, turnTo; float clock, length = 1f; int hand = 1; bool going, placed; public int Buzzes; float time;
            /// <summary>From the middle of each hand to the end of the finger one sees, in the hand's own space.</summary>
            public readonly Vector3[] Seen = new Vector3[2];
            public Sloppy(int seed) { dice = new System.Random(seed); } public bool IsVR => true; public bool Busy => going; public void Rumble(bool l, float s, float d) => Buzzes++; public void Dispose() { }
            public float Any(float lo, float hi) => Mathf.Lerp(lo, hi, (float)dice.NextDouble()); public float Bell(float s) => (float)(Math.Sqrt(-2.0 * Math.Log(1.0 - dice.NextDouble())) * Math.Cos(2.0 * Math.PI * dice.NextDouble())) * s;
            public void Go(int h, Vector3 where, Quaternion how, float seconds) { if (!placed) { placed = true; tip[0] = where + Vector3.left * 0.5f + Vector3.up * 0.2f; tip[1] = where + Vector3.up * 0.1f; turn[0] = turn[1] = how; } hand = h; from = tip[h]; turnFrom = turn[h]; to = where; turnTo = how; clock = 0f; length = Mathf.Max(0.02f, seconds); going = true; }
            public PlayerFrame Read(ArmLocomotionSolver body, float dt)
            {
                time += dt; if (going) { clock += dt; float k = Mathf.Clamp01(clock / length), s = k * k * (3f - 2f * k); tip[hand] = Vector3.Lerp(from, to, s); turn[hand] = Quaternion.Slerp(turnFrom, turnTo, s); if (k >= 1f) going = false; }
                var back = Quaternion.Inverse(body.Yaw); Vector3 head = new Vector3(0f, 1.5f, 0f), shake = new Vector3(Mathf.Sin(time * 47f), Mathf.Sin(time * 53f + 1f), Mathf.Sin(time * 41f + 2f)) * 0.0016f; Vector3 Local(int h) => placed ? head + back * (tip[h] + shake - turn[h] * Seen[h] - body.HeadPosition) : head + new Vector3(h == 0 ? -0.24f : 0.24f, -0.25f, 0.28f);
                return new PlayerFrame { HeadRotation = Quaternion.Euler(20f, 0f, 0f), LeftRotation = back * turn[0], RightRotation = back * turn[1], Pose = new LocomotionInput { Head = head, LeftHand = Local(0), RightHand = Local(1) }, LeftFingers = new FingerPose { Grip = 1f, Thumb = 1f }, RightFingers = new FingerPose { Grip = 1f, Thumb = 1f } };
            }
        }

        /// <summary>Read from the bones of the ape itself, so this cannot agree with the game by accident.</summary>
        static Vector3 SeenFinger(LocalPlayer p, bool left)
        {
            string s = left ? "_L" : "_R"; Transform Bone(string n) => p.avatar.GetComponentsInChildren<Transform>(true).First(t => t.name == n + s); Vector3 a = Bone("Index2").position, b = Bone("Index3").position; Vector3 end = b + (b - a).normalized * 0.0476f, // nine tenths of the last piece of finger, measured on the model
                hand = left ? p.Body.Left.Position : p.Body.Right.Position; return Quaternion.Inverse(left ? p.LeftHandRotation : p.RightHandRotation) * (end - hand);
        }

        static int Apart(string a, string b) { var d = new int[a.Length + 1, b.Length + 1]; for (int i = 0; i <= a.Length; i++) d[i, 0] = i; for (int j = 0; j <= b.Length; j++) d[0, j] = j; for (int i = 1; i <= a.Length; i++) for (int j = 1; j <= b.Length; j++) d[i, j] = Mathf.Min(Mathf.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1)); return d[a.Length, b.Length]; }

        [UnityTest, Timeout(200000)]
        public IEnumerator SloppyHandsTypeWhatTheyMean()
        {
            Services.StayOffline = true; LogAssert.ignoreFailingMessages = true; string agreed = PlayerProfile.Current.agreed; PlayerProfile.Current.agreed = TermsPanel.Stamp; int rate = Application.targetFrameRate, sync = QualitySettings.vSyncCount; yield return SceneManager.LoadSceneAsync("Boot"); float start = Time.realtimeSinceStartup; while (UnityEngine.Object.FindAnyObjectByType<BootScreen>() != null) { Assert.Less(Time.realtimeSinceStartup - start, 60f); yield return null; }
            var p = LocalPlayer.Instance; p.eyes.cullingMask = 0; foreach (var m in UnityEngine.Object.FindObjectsByType<Cosmetics.Mirror>(FindObjectsSortMode.None)) m.enabled = false; Capture.CameraPad.Instance.gameObject.SetActive(false); QualitySettings.vSyncCount = 0; Application.targetFrameRate = 72;
            var me = new Sloppy(11); p.Drive(me); var pc = UnityEngine.Object.FindAnyObjectByType<TerminalView>(); Vector3 face = pc.screen.forward; face.y = 0f; Vector3 stand = pc.keyBed.position + face.normalized * 0.42f; stand.y = 0.52f; p.Teleport(stand, Quaternion.LookRotation(-face).eulerAngles.y); yield return new WaitForSeconds(0.8f); foreach (int h in new[] { 0, 1 }) me.Seen[h] = SeenFinger(p, h == 0);
            var typed = new StringBuilder(); var keys = pc.Pad.GetComponentsInChildren<PressButton>().Where(b => b.name.StartsWith("Key ") && b.name.Length == 5).ToDictionary(b => b.name[4]); foreach (var k in keys) { char c = k.Key; k.Value.Pressed += () => typed.Append(c); }
            const string All = "QWERTYUIOPASDFGHJKLZXCVBNM1234567890"; var meant = new StringBuilder(); Vector3 stood = p.Body.HeadPosition; float pushed = 0f; int hand = 1;
            for (int i = 0; i < 110; i++)
            {
                char c = i % 9 == 8 ? meant[meant.Length - 1] : All[(int)me.Any(0f, All.Length - 0.01f)]; var key = keys[c].transform; float unit = key.lossyScale.x; Vector3 n = key.forward, side = key.right, up = key.up; hand = c != (meant.Length > 0 ? meant[meant.Length - 1] : ' ') && me.Any(0f, 1f) < 0.3f ? 1 - hand : hand;
                Quaternion how = Quaternion.LookRotation(-n, up) * Quaternion.Euler(me.Any(-38f, 24f), me.Any(-22f, 22f), me.Any(-20f, 20f)); Vector3 aim = key.position + side * me.Bell(0.0055f) + up * me.Bell(0.0055f); float over = me.Any(0.034f, 0.075f), deep = me.Any(-0.030f, 0.010f);
                me.Go(hand, aim + n * over, how, me.Any(0.11f, 0.22f)); while (me.Busy) yield return null; me.Go(hand, aim + n * deep + side * me.Bell(0.004f), how, me.Any(0.07f, 0.15f)); while (me.Busy) yield return null; yield return new WaitForSeconds(me.Any(0f, 0.09f)); me.Go(hand, aim + n * over, how, me.Any(0.07f, 0.14f)); while (me.Busy) yield return null;
                meant.Append(c); pushed = Mathf.Max(pushed, (p.Body.HeadPosition - stood).magnitude); if (unit < 0f) yield break;
            }
            yield return new WaitForSeconds(0.2f); int wrong = Apart(meant.ToString(), typed.ToString()); Debug.Log($"TYPING {meant.Length} keys, {wrong} mistakes, {typed.Length} came out, pushed away {pushed * 100f:0.0} cm\nMEANT {meant}\nTYPED {typed}"); Services.StayOffline = false; PlayerProfile.Current.agreed = agreed; Application.targetFrameRate = rate; QualitySettings.vSyncCount = sync;
            Assert.LessOrEqual(wrong, 2, $"meant {meant} but typed {typed}"); Assert.Less(pushed, 0.02f, "Typing must not push anybody away.");
        }
    }
}
