using UnityEngine;

namespace Game.Puzzle
{
    public enum GripMode { KinematicPair, PhysicsDriven }

    [CreateAssetMenu(menuName = "Game/Puzzles/Grip Config", fileName = "GripConfig")]
    public class GripConfig : ScriptableObject
    {
        public GripMode mode = GripMode.KinematicPair;
        [Min(0.01f)] public float mass = 0.8f;
        [Min(0f)] public float drag = 5f;
        [Range(0f, 1f)] public float friction = 0.2f;
        [Min(0.1f)] public float grabRange = 1.5f;
        [Min(0f)] public float socketGap = 0.05f;
        [Min(0.01f)] public float snapDuration = 0.2f;
        [Min(0f)] public float minimumForceMassRatio = 0.5f;
        [Min(0f)] public float speedScale = 0.9f;
        [Min(0f)] public float maxSpeed = 1.8f;
        [Min(0f)] public float accelerationScale = 3f;
        [Min(0f)] public float maxAcceleration = 5f;
        [Min(0f)] public float velocityGain = 8f;
        [Min(0.01f)] public float maxLag = 0.2f;
        [Min(0f)] public float sweepSkin = 0.02f;
        public LayerMask collisionLayers = Physics.DefaultRaycastLayers;
        public bool snapToGrid;
        [Min(0.01f)] public float gridSize = 1f;
        public float killPlaneY = -5f;
        public bool devDebug;
        [TextArea] public string tooHeavyThought = "This block is too heavy for my current parts.";

        PhysicsMaterial slideMaterial;
        public PhysicsMaterial SlideMaterial
        {
            get
            {
                if (slideMaterial == null)
                    slideMaterial = new PhysicsMaterial("Grip Block Slide")
                    {
                        staticFriction = friction,
                        dynamicFriction = friction,
                        frictionCombine = PhysicsMaterialCombine.Minimum
                    };
                return slideMaterial;
            }
        }
    }
}
