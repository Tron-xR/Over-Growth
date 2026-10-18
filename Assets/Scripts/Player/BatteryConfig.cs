using UnityEngine;

namespace Game.Player
{
    [CreateAssetMenu(menuName = "Game/Battery Config", fileName = "BatteryConfig")]
    public class BatteryConfig : ScriptableObject
    {
        [Min(0f)] public float max = 100f;
        [Min(0f)] public float baseDrainPerSecond = 0.5f;
        [Min(0f)] public float runDrainMultiplier = 1.8f;
        [Min(0f)] public float idleDrainPerSecond = 0.02f;
        [Range(0f, 1f)] public float lowBatteryThreshold = 0.2f;
        public Color lowBatteryColor = new Color(1f, 0.25f, 0.18f, 1f);
        public Color refillFeedbackColor = new Color(0.4f, 1f, 0.75f, 1f);
        [Min(0f)] public float refillFeedbackSeconds = 0.5f;
        [Min(0f)] public float lowBatteryPulseSpeed = 3f;
    }
}
