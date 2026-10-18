using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace Game.Puzzle
{
    sealed class UnityPairSweep : Logic.IPairSweep
    {
        readonly Transform blockTransform;
        readonly BoxCollider blockCollider;
        readonly CharacterController playerController;
        readonly Transform playerTransform;
        readonly Collider[] blockColliders;
        readonly Collider[] playerColliders;
        readonly LayerMask layers;

        public UnityPairSweep(GripBlock block, Player.PlayerController player, LayerMask layers)
        {
            blockTransform = block.transform;
            blockCollider = block.Collider;
            playerController = player.GetComponent<CharacterController>();
            playerTransform = player.transform;
            blockColliders = block.GetComponentsInChildren<Collider>();
            playerColliders = player.GetComponentsInChildren<Collider>();
            this.layers = layers;
        }

        public Logic.GripSweepHit SweepBlock(NVector2 origin, NVector2 delta)
        {
            Vector3 movement = new Vector3(delta.X, 0f, delta.Y);
            float distance = movement.magnitude;
            if (distance <= 0f) return Logic.GripSweepHit.None;
            Bounds bounds = blockCollider.bounds;
            Vector3 center = bounds.center + new Vector3(origin.X - blockTransform.position.x, 0f,
                origin.Y - blockTransform.position.z);
            RaycastHit[] hits = Physics.BoxCastAll(center, bounds.extents, movement / distance,
                blockTransform.rotation, distance, layers, QueryTriggerInteraction.Ignore);
            return NearestHit(hits, distance, movement / distance, bounds.min.y);
        }

        public Logic.GripSweepHit SweepPlayer(NVector2 origin, NVector2 delta)
        {
            Vector3 movement = new Vector3(delta.X, 0f, delta.Y);
            float distance = movement.magnitude;
            if (distance <= 0f) return Logic.GripSweepHit.None;
            Vector3 shift = new Vector3(origin.X - playerTransform.position.x, 0f,
                origin.Y - playerTransform.position.z);
            Vector3 center = playerTransform.TransformPoint(playerController.center) + shift;
            Vector3 scale = playerTransform.lossyScale;
            float lateralScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float verticalScale = Mathf.Abs(scale.y);
            float skin = playerController.skinWidth * Mathf.Max(lateralScale, verticalScale);
            float radius = playerController.radius * lateralScale + skin;
            float height = playerController.height * verticalScale + 2f * skin;
            center += Vector3.up * skin;
            float halfSegment = Mathf.Max(0f, height * 0.5f - radius);
            RaycastHit[] hits = Physics.CapsuleCastAll(center + Vector3.up * halfSegment,
                center - Vector3.up * halfSegment, radius, movement / distance, distance, layers,
                QueryTriggerInteraction.Ignore);
            return NearestHit(hits, distance, movement / distance, center.y - height * 0.5f);
        }

        Logic.GripSweepHit NearestHit(RaycastHit[] hits, float maxDistance, Vector3 direction, float sweepBottom)
        {
            RaycastHit nearest = default;
            bool found = false;
            foreach (RaycastHit hit in hits)
            {
                Collider candidate = hit.collider;
                if (candidate == null || IsOneOf(candidate, blockColliders) || IsOneOf(candidate, playerColliders)) continue;
                if (Logic.GripLogic.IsBelowSweep(candidate.bounds.max.y, sweepBottom)) continue;
                if (!Logic.GripLogic.IsBlockingNormal(new NVector2(direction.x, direction.z),
                        new System.Numerics.Vector3(hit.normal.x, hit.normal.y, hit.normal.z))) continue;
                if (hit.distance >= maxDistance || (found && hit.distance >= nearest.distance)) continue;
                nearest = hit;
                found = true;
            }
            return found ? new Logic.GripSweepHit(nearest.distance, nearest.collider.name,
                new System.Numerics.Vector3(nearest.point.x, nearest.point.y, nearest.point.z),
                new System.Numerics.Vector3(nearest.normal.x, nearest.normal.y, nearest.normal.z)) : Logic.GripSweepHit.None;
        }

        static bool IsOneOf(Collider candidate, Collider[] colliders)
        {
            foreach (Collider collider in colliders) if (candidate == collider) return true;
            return false;
        }
    }
}
