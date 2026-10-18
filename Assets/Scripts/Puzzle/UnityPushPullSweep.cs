using Game.Puzzle.Logic;
using UnityEngine;
using NVector3 = System.Numerics.Vector3;
using NQuaternion = System.Numerics.Quaternion;

namespace Game.Puzzle
{
    public sealed class UnityPushPullSweep : IPushPullSweep
    {
        const int HitCapacity = 32;
        readonly IPushable pushable;
        readonly Transform player;
        readonly CharacterController controller;
        readonly int layers;
        readonly RaycastHit[] hits = new RaycastHit[HitCapacity];
        readonly Collider[] overlaps = new Collider[HitCapacity];

        public UnityPushPullSweep(IPushable pushable, Transform player, CharacterController controller, LayerMask layers)
        {
            this.pushable = pushable;
            this.player = player;
            this.controller = controller;
            this.layers = layers.value;
        }

        public float SweepObject(PairPose from, NVector3 delta) => SweepBox(ToUnity(from.objectPosition), ToUnity(from.objectRotation), ToUnity(delta));
        public float SweepPlayer(PairPose from, NVector3 delta) => SweepCapsule(ToUnity(from.playerPosition), ToUnity(from.playerRotation), ToUnity(delta));

        public bool CanRotate(PairPose from, PairPose to, float maxStepDegrees)
        {
            float angle = Quaternion.Angle(ToUnity(from.objectRotation), ToUnity(to.objectRotation));
            int steps = Mathf.Max(1, Mathf.CeilToInt(angle / Mathf.Max(0.1f, maxStepDegrees)));
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                Vector3 objectPosition = Vector3.Lerp(ToUnity(from.objectPosition), ToUnity(to.objectPosition), t);
                Quaternion objectRotation = Quaternion.Slerp(ToUnity(from.objectRotation), ToUnity(to.objectRotation), t);
                Vector3 playerPosition = Vector3.Lerp(ToUnity(from.playerPosition), ToUnity(to.playerPosition), t);
                Quaternion playerRotation = Quaternion.Slerp(ToUnity(from.playerRotation), ToUnity(to.playerRotation), t);
                if (BoxOverlaps(objectPosition, objectRotation) || CapsuleOverlaps(playerPosition, playerRotation)) return false;
            }
            return true;
        }

        public bool HasGroundSupport(PairPose pose)
        {
            Vector3 half = BoxHalfExtents();
            Vector3 center = BoxCenter(ToUnity(pose.objectPosition), ToUnity(pose.objectRotation));
            Quaternion rotation = ToUnity(pose.objectRotation);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 corner = center + rotation * new Vector3(half.x * x, -half.y + 0.08f, half.z * z);
                if (!Physics.Raycast(corner, Vector3.down, 0.25f, layers, QueryTriggerInteraction.Ignore)) return false;
            }
            return true;
        }

        public bool SnapPathClear(Vector3 targetPosition)
        {
            Vector3 delta = targetPosition - player.position;
            return SweepCapsule(player.position, player.rotation, delta) >= delta.magnitude - 0.001f;
        }

        public bool PlayerCapsuleClear(Vector3 position, Quaternion rotation, out Collider blocker)
        {
            blocker = null;
            Vector3 center, point0, point1;
            float radius;
            Capsule(position, rotation, out center, out point0, out point1, out radius);
            int count = Physics.OverlapCapsuleNonAlloc(point0, point1, radius, overlaps, layers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider other = overlaps[i];
                overlaps[i] = null;
                if (IsPlayerCollider(other)) continue;
                blocker = other;
                return false;
            }
            return true;
        }

        float SweepBox(Vector3 position, Quaternion rotation, Vector3 delta)
        {
            float distance = delta.magnitude;
            if (distance <= 0f) return 0f;
            int count = Physics.BoxCastNonAlloc(BoxCenter(position, rotation), BoxHalfExtents(), delta / distance,
                hits, rotation, distance, layers, QueryTriggerInteraction.Ignore);
            float nearest = distance;
            for (int i = 0; i < count; i++)
            {
                Collider other = hits[i].collider;
                if (other == null || other.isTrigger || IsPairCollider(other)) continue;
                nearest = Mathf.Min(nearest, hits[i].distance);
            }
            return nearest;
        }

        float SweepCapsule(Vector3 position, Quaternion rotation, Vector3 delta)
        {
            float distance = delta.magnitude;
            if (distance <= 0f) return 0f;
            Capsule(position, rotation, out _, out Vector3 point0, out Vector3 point1, out float radius);
            int count = Physics.CapsuleCastNonAlloc(point0, point1, radius, delta / distance, hits, distance,
                layers, QueryTriggerInteraction.Ignore);
            float nearest = distance;
            for (int i = 0; i < count; i++)
            {
                Collider other = hits[i].collider;
                if (other == null || other.isTrigger || IsPairCollider(other)) continue;
                nearest = Mathf.Min(nearest, hits[i].distance);
            }
            return nearest;
        }

        bool BoxOverlaps(Vector3 position, Quaternion rotation)
        {
            int count = Physics.OverlapBoxNonAlloc(BoxCenter(position, rotation), BoxHalfExtents(), overlaps,
                rotation, layers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider other = overlaps[i];
                overlaps[i] = null;
                if (!IsBlockSelfCollider(other)) return true;
            }
            return false;
        }

        bool CapsuleOverlaps(Vector3 position, Quaternion rotation) => !PlayerCapsuleClear(position, rotation, out _);

        bool IsPairCollider(Collider other) => other == null || other.isTrigger || other == pushable.Collider ||
            other.transform.IsChildOf(pushable.Transform) || other.transform == player || other.transform.IsChildOf(player);

        bool IsPlayerCollider(Collider other) => other == null || other.isTrigger ||
            other.transform == player || other.transform.IsChildOf(player);

        bool IsBlockSelfCollider(Collider other) => other == null || other.isTrigger ||
            other == pushable.Collider || other.transform.IsChildOf(pushable.Transform);

        Vector3 BoxCenter(Vector3 position, Quaternion rotation) => position + rotation * Vector3.Scale(pushable.Collider.center, pushable.Transform.lossyScale);

        Vector3 BoxHalfExtents()
        {
            Vector3 half = Vector3.Scale(pushable.Collider.size * 0.5f, Abs(pushable.Transform.lossyScale));
            return Vector3.Max(Vector3.one * 0.001f, half - Vector3.one * pushable.Config.collisionSkin);
        }

        void Capsule(Vector3 position, Quaternion rotation, out Vector3 center, out Vector3 point0, out Vector3 point1, out float radius)
        {
            Vector3 scale = Abs(player.lossyScale);
            float horizontalScale = Mathf.Max(scale.x, scale.z);
            radius = Mathf.Max(0.001f, controller.radius * horizontalScale - controller.skinWidth * horizontalScale);
            float height = Mathf.Max(controller.height * scale.y, radius * 2f);
            center = position + rotation * Vector3.Scale(controller.center, player.lossyScale);
            float halfSegment = Mathf.Max(0f, height * 0.5f - radius);
            point0 = center + Vector3.up * halfSegment;
            point1 = center - Vector3.up * halfSegment;
        }

        static Vector3 Abs(Vector3 value) => new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
        static Vector3 ToUnity(NVector3 value) => new Vector3(value.X, value.Y, value.Z);
        static Quaternion ToUnity(NQuaternion value) => new Quaternion(value.X, value.Y, value.Z, value.W);

    }
}
