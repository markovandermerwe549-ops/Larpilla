using System;
using UnityEngine;

namespace Larpilla.Physics
{
    /// <summary>
    /// A clock every machine agrees on without talking about it: seconds since midnight UTC. Platforms and swings that
    /// are pure functions of it are in the same place for everyone.
    /// </summary>
    public static class SharedClock { public static float Now => (float)DateTime.UtcNow.TimeOfDay.TotalSeconds; }
}
