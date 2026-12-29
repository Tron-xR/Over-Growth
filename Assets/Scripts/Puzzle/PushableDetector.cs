using UnityEngine;

namespace Game.Puzzle
{
    public sealed class PushableDetector : MonoBehaviour
    {
        [SerializeField] Transform player;
        [SerializeField] LayerMask pushableLayers;
        [SerializeField, Min(0.1f)] float searchRadius = 3f;
        [SerializeField, Range(-1f, 1f)] float minimumForwardDot = 0.15f;
        readonly Collider[] overlaps = new Collider[48];
        IPushable nearest;

        public IPushable Nearest => nearest;

        void Awake()
        {
            if (player == null) player = transform;
        }

        void Update() => Refresh();

        public IPushable Refresh()
        {
            IPushable previous = nearest;
            nearest = null;
            if (player == null) { (previous?.Component as Pushable)?.SetNearestHighlight(false); return null; }
            Vector3 origin = player.position + Vector3.up * 0.5f;
            int count = Physics.OverlapSphereNonAlloc(origin, searchRadius, overlaps, pushableLayers, QueryTriggerInteraction.Ignore);
            float bestDistance = float.PositiveInfinity;
            int bestId = int.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider candidateCollider = overlaps[i];
                overlaps[i] = null;
                if (candidateCollider == null || !candidateCollider.enabled || candidateCollider.isTrigger) continue;
                Pushable component = candidateCollider.GetComponentInParent<Pushable>();
                IPushable candidate = component;
                if (component == null || !component.isActiveAndEnabled || candidate.IsGripping || candidate.Config == null) continue;
                Vector3 point = candidate.Collider.bounds.ClosestPoint(origin);
                Vector3 toward = point - origin;
                toward.y = 0f;
                float distance = toward.sqrMagnitude;
                if (distance > candidate.Config.grabRange * candidate.Config.grabRange) continue;
                if (distance > 0.0001f && Vector3.Dot(player.forward, toward.normalized) < minimumForwardDot) continue;
                int id = candidate.Component.GetInstanceID();
                if (distance > bestDistance || (Mathf.Approximately(distance, bestDistance) && id >= bestId)) continue;
                nearest = candidate;
                bestDistance = distance;
                bestId = id;
            }
            if (previous != nearest) (previous?.Component as Pushable)?.SetNearestHighlight(false);
            (nearest?.Component as Pushable)?.SetNearestHighlight(true);
            return nearest;
        }
    }
}
