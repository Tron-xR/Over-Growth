using System.Reflection;
using UnityEngine;

namespace Game.Interaction.PlayMode.Tests
{
    public sealed class GripPairTestHarness : MonoBehaviour
    {
        public Component Player;
        public Component Block;
        public Vector2 Input;
        public bool Running;
        public Vector3 ExpectedLocalOffset;
        public Quaternion InitialRotation;
        public Collider[] Obstacles;
        public int FramesObserved { get; private set; }
        public float MaxOffsetError { get; private set; }
        public float MaxTiltDegrees { get; private set; }
        public bool RotationChanged { get; private set; }
        public bool PairBoundsOverlapped { get; private set; }
        public bool ObstacleOverlapObserved { get; private set; }
        public bool PlayerObstacleOverlapObserved { get; private set; }

        public GripPairTestHarness Init(Component player, Component block, Vector3 offset,
            Quaternion rotation, Collider[] obstacles)
        {
            Player = player;
            Block = block;
            Input = Vector2.one;
            ExpectedLocalOffset = offset;
            InitialRotation = rotation;
            Obstacles = obstacles;
            return this;
        }

        void Update()
        {
            if (Running && Player != null && Block != null)
                Block.GetType().GetMethod("MoveGrip", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Invoke(Block, new object[] { Player, Input, Time.deltaTime });
        }

        void LateUpdate()
        {
            if (Player == null || Block == null) return;
            FramesObserved++;
            MaxOffsetError = Mathf.Max(MaxOffsetError, Vector3.Distance(
                Quaternion.Inverse(Block.transform.rotation) * (Player.transform.position - Block.transform.position), ExpectedLocalOffset));
            MaxTiltDegrees = Mathf.Max(MaxTiltDegrees, Vector3.Angle(Block.transform.up, Vector3.up));
            RotationChanged |= Quaternion.Angle(InitialRotation, Block.transform.rotation) > 0.1f;
            var playerCollider = Player.GetComponent<CharacterController>();
            var blockCollider = Block.GetComponent<BoxCollider>();
            PairBoundsOverlapped |= Physics.ComputePenetration(playerCollider, playerCollider.transform.position,
                playerCollider.transform.rotation, blockCollider, blockCollider.transform.position, blockCollider.transform.rotation,
                out _, out _);
            if (Obstacles == null) return;
            foreach (var obstacle in Obstacles)
            {
                if (obstacle != null && Physics.ComputePenetration(blockCollider, blockCollider.transform.position,
                        blockCollider.transform.rotation, obstacle, obstacle.transform.position, obstacle.transform.rotation,
                        out _, out _))
                    ObstacleOverlapObserved = true;
                if (obstacle != null && Physics.ComputePenetration(playerCollider, playerCollider.transform.position,
                        playerCollider.transform.rotation, obstacle, obstacle.transform.position, obstacle.transform.rotation,
                        out _, out _))
                    PlayerObstacleOverlapObserved = true;
            }
        }
    }
}
