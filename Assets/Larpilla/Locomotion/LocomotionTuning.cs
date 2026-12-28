using System;
using UnityEngine;

namespace Larpilla.Locomotion
{
    /// <summary>Every number that shapes how movement feels. Edited through a LocomotionSettings asset.</summary>
    [Serializable]
    public class LocomotionTuning
    {
        [Header("Body")]
        [Tooltip("Sphere around the headset.")] public float headRadius = 0.13f;
        [Tooltip("Sphere for the torso, hung below the head.")] public float torsoRadius = 0.17f;
        [Tooltip("Distance from head centre to torso centre.")] public float torsoDrop = 0.34f;

        [Header("Hands")]
        public float handRadius = 0.05f;
        [Tooltip("Furthest a hand may be from the head, in metres.")] public float maxReach = 1.05f;
        [Tooltip("Scales real arm movement. Players may adjust this inside the fair range.")] public float armScale = 1f;
        [Tooltip("A hand this close to the surface it was holding still counts as holding it.")] public float contactSkin = 0.004f;
        [Tooltip("A held hand snaps back to the controller beyond this distance if nothing is in the way.")] public float unstickDistance = 0.45f;

        [Tooltip("When a hand is stuck short of its controller, the body makes room at this speed. It never turns into a jump.")] public float roomSpeed = 1.5f;

        [Header("Launch")]
        public float gravity = 9.81f;
        [Tooltip("Time over which hand speed is averaged. Longer is smoother, shorter is twitchier.")] public float velocityWindow = 0.085f;
        [Tooltip("Pushing slower than this never launches, so resting hands stay still.")] public float minLaunchSpeed = 0.30f;
        public float launchMultiplier = 1.12f;
        [Tooltip("Fastest a push can throw you.")] public float maxLaunchSpeed = 7.0f;
        [Tooltip("Hard limit from any source, including falls and launch pads.")] public float terminalSpeed = 24f;

        public const float MinArmScale = 0.90f, MaxArmScale = 1.15f;

        public LocomotionTuning Clone() => (LocomotionTuning)MemberwiseClone();

        /// <summary>Clamps player-adjustable values into the range the host accepts.</summary>
        public void ClampToFairRange()
        {
            armScale = Mathf.Clamp(armScale, MinArmScale, MaxArmScale);
            maxReach = Mathf.Clamp(maxReach, 0.8f, 1.05f * MaxArmScale);
            maxLaunchSpeed = Mathf.Clamp(maxLaunchSpeed, 1f, 8.5f);
            launchMultiplier = Mathf.Clamp(launchMultiplier, 1f, 1.25f);
        }
    }
}
