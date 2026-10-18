using Game.Player;
using Game.Puzzle.Logic;
using UnityEngine;

namespace Game.Puzzle
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider), typeof(GripBlock))]
    public sealed class PhysicsGripBlock : MonoBehaviour
    {
        Rigidbody body;
        GripBlock grip;
        PlayerController player;
        Vector3 socketOffset;
        Vector3 target;
        Vector3 error;
        bool active;

        public Vector3 DebugTarget => target;
        public Vector3 DebugError => error;
        public Vector3 DebugVelocity => body != null ? body.linearVelocity : Vector3.zero;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            grip = GetComponent<GripBlock>();
        }

        public void BeginGrip(PlayerController owner, Vector3 offset, GripConfig config)
        {
            player = owner;
            socketOffset = offset;
            body.mass = config.mass;
            body.linearDamping = config.drag;
            body.constraints |= RigidbodyConstraints.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = false;
            active = true;
        }

        public Vector3 LimitPlayerDelta(Vector3 requested, float maxLag)
        {
            System.Numerics.Vector3 currentTarget = PhysicsGripLogic.Target(ToNumerics(player.transform.position), ToNumerics(socketOffset));
            System.Numerics.Vector3 allowed = PhysicsGripLogic.LimitPlayerDelta(
                PhysicsGripLogic.Error(currentTarget, ToNumerics(body.position)), ToNumerics(requested), maxLag);
            return ToUnity(allowed);
        }

        public void EndGrip()
        {
            active = false;
            player = null;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        void FixedUpdate()
        {
            if (!active || player == null || !grip.isActiveAndEnabled) return;
            GripConfig config = grip.Config;
            float force = player.Loadout?.PushPullForce ?? 1f;
            float speed = GripLogic.Speed(force, config.mass, config.minimumForceMassRatio, config.speedScale, config.maxSpeed);
            Vector3 horizontalVelocity = body.linearVelocity;
            if (speed <= 0f)
            {
                body.linearVelocity = new Vector3(0f, horizontalVelocity.y, 0f);
                return;
            }

            System.Numerics.Vector3 targetN = PhysicsGripLogic.Target(ToNumerics(player.transform.position), ToNumerics(socketOffset));
            System.Numerics.Vector3 errorN = PhysicsGripLogic.Error(targetN, ToNumerics(body.position));
            target = ToUnity(targetN);
            error = ToUnity(errorN);
            Vector3 desired = ToUnity(PhysicsGripLogic.TargetVelocity(errorN, Time.fixedDeltaTime, config.velocityGain, speed));
            float acceleration = GripLogic.Acceleration(force, config.mass, config.accelerationScale, config.maxAcceleration);
            Vector3 velocity = ToUnity(PhysicsGripLogic.ApproachVelocity(ToNumerics(body.linearVelocity), ToNumerics(desired), acceleration, Time.fixedDeltaTime));
            body.linearVelocity = velocity;
        }

        void OnDrawGizmosSelected()
        {
            if (grip == null || !grip.DevDebug) return;
            Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(target, 0.08f);
            Gizmos.color = Color.yellow; Gizmos.DrawLine(transform.position, target);
            Gizmos.color = Color.magenta; Gizmos.DrawLine(transform.position, transform.position + DebugVelocity);
        }

        static System.Numerics.Vector3 ToNumerics(Vector3 value) => new System.Numerics.Vector3(value.x, value.y, value.z);
        static Vector3 ToUnity(System.Numerics.Vector3 value) => new Vector3(value.X, value.Y, value.Z);
    }
}
