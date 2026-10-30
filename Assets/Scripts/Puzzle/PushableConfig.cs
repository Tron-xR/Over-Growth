using UnityEngine;

namespace Game.Puzzle
{
    public enum PushableMode { Kinematic, PhysicsDriven }
    public enum PushableAxisMode { Free, AxisLocked }
    public enum RotationPivot { Player, ObjectCenter, ContactPoint }
    public enum GapEdgeBehavior { Stop, FallAndRelease }

    [CreateAssetMenu(menuName = "Game/Puzzles/Pushable Config", fileName = "PushableConfig")]
    public sealed class PushableConfig : ScriptableObject
    {
        public PushableMode mode;
        public PushableAxisMode axisMode = PushableAxisMode.AxisLocked;
        [Min(0.01f)] public float mass = 0.8f;
        [Min(0.1f)] public float grabRange = 1.7f;
        [Min(0f)] public float gripDistance = 0.2f;
        [Min(0f)] public float maxLag = 0.15f;
        [Min(0.01f)] public float gridSize = 1f;
        public bool snapToGrid;
        public bool allowWorldX = true;
        public bool allowWorldZ = true;
        public bool showGripFeedback = true;
        public bool devDebug;
        public Material feedbackMaterial;
        [Min(0f)] public float moveSpeed = 2.4f;
        [Min(0f)] public float speedMultiplier = 1f;
        [Min(0f)] public float acceleration = 2.5f;
        [Min(0f)] public float deceleration = 5f;
        [Min(0f)] public float minimumForceMassRatio = 0.35f;
        [Min(0f)] public float turnRateDegreesPerSecond = 110f;
        [Min(0f)] public float turnRateMultiplier = 1f;
        [Min(0.01f)] public float snapDuration = 0.15f;
        [Min(0f)] public float collisionSkin = 0.025f;
        [Min(0.1f)] public float maxTurnStepDegrees = 5f;
        public RotationPivot pivot = RotationPivot.Player;
        public GapEdgeBehavior gapEdgeBehavior = GapEdgeBehavior.Stop;
        public LayerMask collisionLayers = ~0;
        [Min(0f)] public float killPlaneY = -5f;
        [Min(0f)] public float batteryCostPerSecond;
        [Min(0f)] public float blockedShake = 0.05f;
        public AudioClip scrapeLoop;
        public AudioClip heavyScrapeLoop;
        [TextArea] public string tooHeavyThought = "This object is too heavy for my current parts.";
    }
}
