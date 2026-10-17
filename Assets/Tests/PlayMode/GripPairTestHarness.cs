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
        public Vector3 ExpectedOffset;
        public Quaternion ExpectedRotation;
        public Collider[] Obstacles;
        public int FramesObserved { get; private set; }
        public float MaxOffsetError { get; private set; }
        public float MaxRotationError { get; private set; }
        public bool PairBoundsOverlapped { get; private set; }
        public bool ObstacleOverlapObserved { get; private set; }

        public GripPairTestHarness Init(Component player, Component block, Vector3 offset,
            Quaternion rotation, Collider[] obstacles)
        {
            Player = player;
            Block = block;
            Input = Vector2.one;
            ExpectedOffset = offset;
            ExpectedRotation = rotation;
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
            MaxOffsetError = Mathf.Max(MaxOffsetError,
                Vector3.Distance(Player.transform.position - Block.transform.position, ExpectedOffset));
            MaxRotationError = Mathf.Max(MaxRotationError, Quaternion.Angle(ExpectedRotation, Block.transform.rotation));
            PairBoundsOverlapped |= Player.GetComponent<CharacterController>().bounds.Intersects(Block.GetComponent<BoxCollider>().bounds);
            if (Obstacles == null) return;
            foreach (var obstacle in Obstacles)
                if (obstacle != null && obstacle.bounds.Intersects(Block.GetComponent<BoxCollider>().bounds))
                    ObstacleOverlapObserved = true;
        }
    }
}
