using UnityEngine;

namespace Game.Player
{
    [CreateAssetMenu(menuName = "Game/Player Visual Config", fileName = "PlayerVisualConfig")]
    public class PlayerVisualConfig : ScriptableObject
    {
        [Min(0.01f)] public float wheelRadius = 0.42f;
        [Tooltip("Degrees of lean per unit/second of speed.")]
        [Min(0f)] public float leanPerSpeed = 1.6f;
        [Tooltip("Degrees of lean per unit/second squared of acceleration.")]
        [Min(0f)] public float leanPerAcceleration = 0.35f;
        [Range(0f, 45f)] public float maxLean = 20f;
        [Min(0.01f)] public float leanSmoothTime = 0.09f;
        [Tooltip("Seconds of speed smoothing while holding a block, which moves in physics steps instead of frames.")]
        [Min(0.01f)] public float grabSpeedSmoothTime = 0.1f;
        [Tooltip("Body stretch along the dash: 0.25 = 25% longer.")]
        [Range(0f, 1f)] public float dashStretch = 0.28f;
        [Min(1f)] public float springStiffness = 260f;
        [Min(0f)] public float springDamping = 16f;
        [Min(0f)] public float landingSquashPerSpeed = 0.35f;
        [Min(0f)] public float brainBobHeight = 0.025f;
        [Min(0f)] public float brainBobSpeed = 2.2f;
    }
}
