using UnityEngine;

namespace Game.Player
{
    /// Cosmetic motion for the player model: lean, wheel spin, dash stretch, landing squash, brain bob.
    public class PlayerVisual : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField] PlayerVisualConfig config;
        [SerializeField] Transform body;
        [SerializeField] Transform wheel;
        [SerializeField] Transform brain;
        [SerializeField] TrailRenderer dashTrail;

        Vector3 lastPosition, lastVelocity, lean, leanVelocity, brainRest;
        float squash, squashVelocity, fallSpeed;
        bool wasGrounded = true;

        void Awake()
        {
            if (player == null || config == null || body == null || wheel == null || brain == null)
            {
                Debug.LogError("PlayerVisual requires player, config, body, wheel, and brain references.", this);
                enabled = false;
                return;
            }
            brainRest = brain.localPosition;
            lastPosition = player.transform.position;
            if (dashTrail != null) dashTrail.emitting = false;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 delta = player.transform.position - lastPosition;
            lastPosition = player.transform.position;
            if (delta.sqrMagnitude > 4f) // Teleport, not motion.
            {
                lastVelocity = Vector3.zero;
                if (dashTrail != null) dashTrail.Clear();
                return;
            }

            Vector3 velocity = delta / dt;
            Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
            // A held block moves in physics steps, so per-frame speed jumps between zero and too fast.
            if (player.IsGrabbing) flat = Vector3.Lerp(lastVelocity, flat, 1f - Mathf.Exp(-dt / config.grabSpeedSmoothTime));
            Vector3 acceleration = player.IsGrabbing ? Vector3.zero : (flat - lastVelocity) / dt;
            lastVelocity = flat;

            Vector3 leanGoal = Vector3.ClampMagnitude(flat * config.leanPerSpeed + acceleration * config.leanPerAcceleration, config.maxLean);
            lean = Vector3.SmoothDamp(lean, leanGoal, ref leanVelocity, config.leanSmoothTime);
            Vector3 localLean = player.transform.InverseTransformDirection(lean);
            body.localRotation = Quaternion.Euler(localLean.z, 0f, -localLean.x);

            float forward = Vector3.Dot(delta, player.transform.forward);
            wheel.Rotate(Vector3.right, forward / config.wheelRadius * Mathf.Rad2Deg, Space.Self);

            UpdateSquash(velocity.y, dt);
            brain.localPosition = brainRest + Vector3.up * (Mathf.Sin(Time.time * config.brainBobSpeed) * config.brainBobHeight);
            if (dashTrail != null) dashTrail.emitting = player.IsDashing;
        }

        void UpdateSquash(float verticalSpeed, float dt)
        {
            bool grounded = player.IsGrounded;
            if (!grounded) fallSpeed = Mathf.Max(fallSpeed, -verticalSpeed);
            else
            {
                if (!wasGrounded && fallSpeed > 2f) squashVelocity -= fallSpeed * config.landingSquashPerSpeed;
                fallSpeed = 0f;
            }
            wasGrounded = grounded;

            float goal = player.IsDashing ? config.dashStretch : 0f;
            float step = Mathf.Min(dt, 1f / 60f); // Keeps the spring stable through frame hitches.
            squashVelocity += ((goal - squash) * config.springStiffness - squashVelocity * config.springDamping) * step;
            squash = Mathf.Clamp(squash + squashVelocity * step, -0.4f, 0.5f);

            // Dashing stretches forward; landing squashes down. Volume stays roughly constant.
            float side = 1f / Mathf.Sqrt(1f + Mathf.Abs(squash));
            body.localScale = squash >= 0f
                ? new Vector3(side, side, 1f + squash)
                : new Vector3(1f - squash * 0.5f, 1f + squash, 1f - squash * 0.5f);
        }
    }
}
