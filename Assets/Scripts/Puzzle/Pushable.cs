using UnityEngine;

namespace Game.Puzzle
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class Pushable : MonoBehaviour, IPushable
    {
        [SerializeField] PushableConfig config;
        Rigidbody body;
        BoxCollider box;
        Vector3 startPosition;
        Quaternion startRotation;
        bool gripping;
        PushPullGrabber owner;

        public Pushable Component => this;
        public Transform Transform => transform;
        public PushableConfig Config => config;
        public BoxCollider Collider => box;
        public Rigidbody Body => body;
        public Pose WorldPose => new Pose(body.position, body.rotation);
        public bool IsGripping => gripping;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            box = GetComponent<BoxCollider>();
            startPosition = transform.position;
            startRotation = transform.rotation;
            if (config == null)
            {
                Debug.LogError("Pushable requires a PushableConfig.", this);
                enabled = false;
                return;
            }
            body.mass = config.mass;
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        public void BeginGrip(PushPullGrabber grabber)
        {
            if (gripping || config == null) return;
            owner = grabber;
            gripping = true;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.useGravity = false;
            body.mass = config.mass;
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.isKinematic = config.mode == PushableMode.Kinematic;
        }

        public void MoveTo(Pose pose, float deltaTime)
        {
            if (!gripping) return;
            if (config.mode == PushableMode.Kinematic)
                body.MovePosition(pose.position);
            else
                body.linearVelocity = deltaTime > 0f ? (pose.position - body.position) / deltaTime : Vector3.zero;
            body.MoveRotation(pose.rotation);
        }

        public void EndGrip(bool resetToStart)
        {
            if (resetToStart)
            {
                body.position = startPosition;
                body.rotation = startRotation;
            }
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.useGravity = true;
            body.isKinematic = false;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.None;
            gripping = false;
            owner = null;
            Physics.SyncTransforms();
        }

        void Update()
        {
            if (config != null && transform.position.y < config.killPlaneY)
            {
                if (owner != null) owner.ReleaseForObjectReset(this);
                else EndGrip(true);
            }
        }

        void OnDisable()
        {
            if (owner != null) owner.ReleaseForObjectReset(this);
        }
    }
}
