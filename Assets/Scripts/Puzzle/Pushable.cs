using UnityEngine;
using Game.Puzzle.Logic;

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
        Renderer[] renderers;
        MaterialPropertyBlock propertyBlock;
        readonly GameObject[] faceStrips = new GameObject[4];
        GameObject gripMarker;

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
            renderers = GetComponentsInChildren<Renderer>();
            propertyBlock = new MaterialPropertyBlock();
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
            if (config.showGripFeedback) BuildGripFeedback();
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
            body.interpolation = config.mode == PushableMode.Kinematic ? RigidbodyInterpolation.None : RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.isKinematic = config.mode == PushableMode.Kinematic;
        }

        public void MoveTo(Pose pose, float deltaTime)
        {
            if (!gripping) return;
            if (config.mode == PushableMode.Kinematic)
            {
                body.position = pose.position;
                body.rotation = pose.rotation;
            }
            else
            {
                body.linearVelocity = deltaTime > 0f ? (pose.position - body.position) / deltaTime : Vector3.zero;
                body.MoveRotation(pose.rotation);
            }
        }

        public void SetPoseForRelease(Pose pose)
        {
            body.position = pose.position;
            body.rotation = pose.rotation;
        }

        public void SetNearestHighlight(bool active)
        {
            if (config == null || !config.showGripFeedback) return;
            foreach (Renderer item in renderers)
            {
                if (item == null || item.transform.IsChildOf(transform) && item.gameObject == gripMarker) continue;
                item.GetPropertyBlock(propertyBlock);
                Color baseColor = item.sharedMaterial != null && item.sharedMaterial.HasProperty("_BaseColor")
                    ? item.sharedMaterial.GetColor("_BaseColor") : Color.white;
                propertyBlock.SetColor("_BaseColor", active ? Color.Lerp(baseColor, new Color(1f, 0.62f, 0.18f), 0.5f) : baseColor);
                item.SetPropertyBlock(propertyBlock);
            }
        }

        public void ShowGripFace(PushableFace face)
        {
            if (config == null || !config.showGripFeedback || gripMarker == null || faceStrips[0] == null) return;
            for (int i = 0; i < faceStrips.Length; i++) faceStrips[i].SetActive(i == (int)face);
            gripMarker.transform.localPosition = box.center + ToUnity(PushPullLogic.FaceCenter(face, ToNumerics(box.size * 0.5f))) +
                ToUnity(PushPullLogic.FaceNormal(face)) * 0.04f;
            gripMarker.SetActive(true);
        }

        public void ClearGripFeedback()
        {
            if (gripMarker == null) return;
            gripMarker.SetActive(false);
            foreach (GameObject strip in faceStrips) strip.SetActive(false);
        }

        void BuildGripFeedback()
        {
            if (config.feedbackMaterial == null) return;
            Vector3 half = box.size * 0.5f;
            for (int i = 0; i < faceStrips.Length; i++)
            {
                PushableFace face = (PushableFace)i;
                Vector3 normal = ToUnity(PushPullLogic.FaceNormal(face));
                Vector3 center = box.center + ToUnity(PushPullLogic.FaceCenter(face, ToNumerics(half)));
                GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = "Grip Face Cue";
                strip.transform.SetParent(transform, false);
                strip.transform.localPosition = center + normal * 0.012f;
                strip.transform.localRotation = Quaternion.identity;
                strip.transform.localScale = face == PushableFace.PositiveX || face == PushableFace.NegativeX
                    ? new Vector3(0.025f, box.size.y * 0.8f, box.size.z * 0.8f)
                    : new Vector3(box.size.x * 0.8f, box.size.y * 0.8f, 0.025f);
                strip.GetComponent<Collider>().enabled = false;
                Destroy(strip.GetComponent<Collider>());
                strip.GetComponent<Renderer>().sharedMaterial = config.feedbackMaterial;
                faceStrips[i] = strip;
                strip.SetActive(false);
            }
            gripMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            gripMarker.name = "Grip Point Cue";
            gripMarker.transform.SetParent(transform, false);
            gripMarker.transform.localScale = Vector3.one * 0.09f;
            gripMarker.GetComponent<Collider>().enabled = false;
            gripMarker.GetComponent<Renderer>().sharedMaterial = config.feedbackMaterial;
            Destroy(gripMarker.GetComponent<Collider>());
            gripMarker.SetActive(false);
        }

        static System.Numerics.Vector3 ToNumerics(Vector3 value) => new System.Numerics.Vector3(value.x, value.y, value.z);
        static Vector3 ToUnity(System.Numerics.Vector3 value) => new Vector3(value.X, value.Y, value.Z);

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
