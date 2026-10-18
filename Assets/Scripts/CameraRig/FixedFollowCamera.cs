using UnityEngine;

namespace Game.CameraRig
{
    /// Fixed-angle top-down follow. No player rotation of camera.
    public class FixedFollowCamera : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] CameraRigConfig config;
        Vector3 vel;
        float shakeRemaining;
        float shakeAmplitude;

        public void SetTarget(Transform t) => target = t;

        public void Shake(float amplitude)
        {
            shakeAmplitude = Mathf.Max(shakeAmplitude, amplitude);
            shakeRemaining = Mathf.Max(shakeRemaining, 0.12f);
        }

        void Start()
        {
            if (config == null) Debug.LogError("FixedFollowCamera requires a CameraRigConfig.", this);
            else if (target) transform.rotation = Quaternion.LookRotation(target.position + Vector3.up * config.lookAtHeight - transform.position);
        }

        void LateUpdate()
        {
            if (!target || config == null) return;

            Vector3 focus = target.position + Vector3.up * config.lookAtHeight;
            Vector3 desired = target.position + config.offset;
            Vector3 safe = ClipToObstruction(focus, desired);
            bool obstructed = (safe - desired).sqrMagnitude > 0.0001f;
            if (obstructed)
            {
                transform.position = safe;
                vel = Vector3.zero;
            }
            else
            {
                Vector3 smoothed = Vector3.SmoothDamp(transform.position, desired, ref vel, Mathf.Max(0.01f, config.smoothTime));
                transform.position = ClipToObstruction(focus, smoothed);
            }

            transform.rotation = Quaternion.LookRotation(focus - transform.position, Vector3.up);
            if (shakeRemaining > 0f)
            {
                float strength = shakeAmplitude * Mathf.Clamp01(shakeRemaining / 0.12f);
                transform.position += transform.right * (Mathf.Sin(Time.unscaledTime * 65f) * strength);
                shakeRemaining -= Time.unscaledDeltaTime;
                if (shakeRemaining <= 0f) shakeAmplitude = 0f;
            }
        }

        Vector3 ClipToObstruction(Vector3 origin, Vector3 destination)
        {
            Vector3 offset = destination - origin;
            float distance = offset.magnitude;
            if (distance <= 0f || !Physics.SphereCast(origin, config.collisionRadius, offset / distance,
                    out RaycastHit hit, distance, config.obstructionLayers, QueryTriggerInteraction.Ignore))
                return destination;

            float safeDistance = Mathf.Max(0.05f, hit.distance - config.collisionPadding);
            return origin + offset / distance * safeDistance;
        }
    }
}
