using UnityEngine;

namespace Larpilla.Locomotion
{
    /// <summary>The movement feel, as an asset. The developer panel edits a copy while the game runs.</summary>
    [CreateAssetMenu(menuName = "Larpilla/Locomotion Settings")]
    public sealed class LocomotionSettings : ScriptableObject { public LocomotionTuning tuning = new LocomotionTuning(); }
}
