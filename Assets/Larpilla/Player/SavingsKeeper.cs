using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Larpilla.Economy;
using Larpilla.Fishing;
using UnityEngine;

namespace Larpilla.Player
{
    /// <summary>Keeps the career safe while the game runs, and counts the things that happen all the time.</summary>
    public sealed class SavingsKeeper : MonoBehaviour
    {
        public LocalPlayer player; float minute, metres, prizeAt; int looked = -1; Vector3 was; bool jumped = true;
        void OnEnable() { if (player != null) player.Teleported += Jump; } void OnDisable() { if (player != null) player.Teleported -= Jump; Savings.Save(); }
        void Jump() => jumped = true;
        void OnApplicationPause(bool paused) { if (paused) Savings.Save(); }
        void Update()
        {
            Savings.Tick(); if (player.Body == null) return; Vector3 at = player.Body.HeadPosition; float d = jumped ? 0f : (at - was).magnitude; jumped = false; was = at; if (d < 1f && !player.Held) metres += d;
            if (Time.unscaledTime > prizeAt && looked != Savings.Career.Version) { prizeAt = Time.unscaledTime + 1f; looked = Savings.Career.Version; Cosmetics.Closet.Deserve(); }
            if (metres >= 10f) { int m = (int)metres; metres -= m; Savings.Career.Count(Stat.MetresTravelled, m); }
            minute += Time.unscaledDeltaTime; if (minute > 60f) { minute = 0f; Savings.Career.Count(Stat.MinutesPlayed); Savings.Career.Roll(); }
        }
    }
}
