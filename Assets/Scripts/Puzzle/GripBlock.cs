using System.Collections;
using Game.Dialogue;
using Game.Player;
using Game.Puzzle.Logic;
using UnityEngine;

namespace Game.Puzzle
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class GripBlock : Interactable
    {
        const string SnapLock = "grab.snap";
        [SerializeField] GripConfig config;
        [SerializeField] DialogueRunner dialogueRunner;

        Rigidbody body;
        BoxCollider box;
        PlayerController player;
        UnityPairSweep sweep;
        Vector3 startPosition;
        Vector3 gripOffset;
        Vector3 debugSocket;
        System.Numerics.Vector2 gripVelocity;
        Quaternion lockedFacing;
        Coroutine snapRoutine;
        bool gripping;
        bool snapPending;
        bool ignoredPairCollision;
        bool heavyThoughtShown;
        bool wasBlocked;
        Vector3 lastBlockHitPoint;
        Vector3 lastPlayerHitPoint;
        bool hasXHitPoint;
        bool hasZHitPoint;
        PhysicsGripBlock physicsMode;

        public bool IsGripping => gripping;
        public bool DevDebug => config != null && config.devDebug;
        internal BoxCollider Collider => box;
        internal GripConfig Config => config;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            box = GetComponent<BoxCollider>();
            physicsMode = GetComponent<PhysicsGripBlock>();
            startPosition = transform.position;
            prompt = "E: grip";
            if (config == null) { Debug.LogError("GripBlock requires a GripConfig.", this); enabled = false; return; }
            body.mass = config.mass;
            body.linearDamping = config.drag;
            body.constraints |= RigidbodyConstraints.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            box.sharedMaterial = config.SlideMaterial;
        }

        void Update()
        {
            if (transform.position.y >= config.killPlaneY) return;
            if (gripping) ReleaseForRespawn();
            ResetToStart();
        }

        public bool CanGrip(PlayerController candidate) => candidate != null && config != null && !gripping &&
            (box.bounds.ClosestPoint(candidate.transform.position) - candidate.transform.position).sqrMagnitude <= config.grabRange * config.grabRange;

        public override void Interact(PlayerController candidate) => TryBeginGrip(candidate);

        public bool TryBeginGrip(PlayerController candidate)
        {
            if (!CanGrip(candidate)) return false;
            player = candidate;
            GripFace face = GripLogic.NearestFace(ToNumerics(box.bounds.center), ToNumerics(box.bounds.extents), ToNumerics(player.transform.position));
            Vector3 target = ToUnity(GripLogic.Socket(ToNumerics(box.bounds.center), ToNumerics(box.bounds.extents), face,
                player.transform.position.y, player.CharacterRadius, config.socketGap));
            Vector3 towardBlock = box.bounds.center - target;
            towardBlock.y = 0f;
            lockedFacing = towardBlock.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(towardBlock.normalized) : player.transform.rotation;
            gripOffset = transform.position - player.transform.position;
            debugSocket = target;
            var controller = player.GetComponent<CharacterController>();
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.None;
            body.constraints |= RigidbodyConstraints.FreezeRotation;
            Physics.IgnoreCollision(controller, box, true);
            ignoredPairCollision = true;
            sweep = new UnityPairSweep(this, player, config.collisionLayers);
            gripping = true;
            snapPending = true;
            heavyThoughtShown = false;
            gripVelocity = System.Numerics.Vector2.Zero;
            player.SetGrippedBlock(this);
            player.AddLock(SnapLock);
            snapRoutine = StartCoroutine(SnapPlayer(target));
            if (DevDebug) Debug.Log($"Grip started: {name}", this);
            return true;
        }

        IEnumerator SnapPlayer(Vector3 target)
        {
            Vector3 start = player.transform.position;
            Quaternion startFacing = player.transform.rotation;
            float duration = config.snapDuration;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = t * t * (3f - 2f * t);
                player.MoveWhileLocked(Vector3.Lerp(start, target, eased), Quaternion.Slerp(startFacing, lockedFacing, eased));
                yield return null;
            }
            player.MoveWhileLocked(target, lockedFacing);
            if ((player.transform.position - target).sqrMagnitude > 0.01f || PairOverlaps())
            {
                player.RemoveLock(SnapLock);
                snapPending = false;
                snapRoutine = null;
                ReleaseGrip();
                yield break;
            }
            gripOffset = transform.position - player.transform.position;
            debugSocket = player.transform.position;
            player.RemoveLock(SnapLock);
            snapPending = false;
            snapRoutine = null;
            if (config.mode == GripMode.PhysicsDriven)
            {
                if (physicsMode == null)
                {
                    Debug.LogError($"{name} uses PhysicsDriven GripConfig but has no PhysicsGripBlock component.", this);
                    ReleaseForRespawn();
                    yield break;
                }
                physicsMode.BeginGrip(player, gripOffset, config);
            }
        }

        public bool MoveGrip(PlayerController candidate, UnityEngine.Vector2 input, float deltaTime)
        {
            if (!gripping || snapPending || candidate != player) return false;
            float speed = GripLogic.Speed(candidate.Loadout?.PushPullForce ?? 1f, config.mass,
                config.minimumForceMassRatio, config.speedScale, config.maxSpeed);
            if (speed <= 0f)
            {
                ShowHeavyThoughtOnce();
                gripVelocity = System.Numerics.Vector2.Zero;
                return false;
            }

            var inputVector = new System.Numerics.Vector2(input.x, input.y);
            var current = new System.Numerics.Vector2(gripVelocity.X, gripVelocity.Y);
            var desired = GripLogic.DesiredVelocity(inputVector, speed);
            float acceleration = GripLogic.Acceleration(candidate.Loadout?.PushPullForce ?? 1f,
                config.mass, config.accelerationScale, config.maxAcceleration);
            gripVelocity = GripLogic.Approach(current, desired, acceleration, deltaTime);
            var intended = new Vector3(gripVelocity.X * deltaTime, 0f, gripVelocity.Y * deltaTime);
            if (config.mode == GripMode.PhysicsDriven)
            {
                // Keep allowed block lag below half the socket gap so ignored pair collisions cannot become overlap.
                Vector3 allowed = physicsMode.LimitPlayerDelta(intended, Mathf.Min(config.maxLag, config.socketGap * 0.5f));
                Vector3 actualPhysics = candidate.MoveForGrip(allowed);
                debugSocket = candidate.transform.position;
                return new Vector3(actualPhysics.x, 0f, actualPhysics.z).sqrMagnitude > 0.000001f;
            }
            var playerPosition = new System.Numerics.Vector2(candidate.transform.position.x, candidate.transform.position.z);
            var blockPosition = new System.Numerics.Vector2(transform.position.x, transform.position.z);
            var intended2D = new System.Numerics.Vector2(gripVelocity.X, gripVelocity.Y) * deltaTime;
            PairDeltaResolution resolution = GripLogic.ResolvePairDelta(playerPosition, blockPosition,
                intended2D, config.sweepSkin, sweep);
            System.Numerics.Vector2 delta = resolution.Delta;
            hasXHitPoint = resolution.XHit.IsHit;
            hasZHitPoint = resolution.ZHit.IsHit;
            bool blocked = MathNeedsBlock(intended2D, delta);
            if (hasXHitPoint) lastBlockHitPoint = ToUnity(resolution.XHit.Point);
            if (hasZHitPoint) lastPlayerHitPoint = ToUnity(resolution.ZHit.Point);
            if (blocked && !wasBlocked)
            {
                if (hasXHitPoint) LogBlocked(resolution.XHit, "X");
                if (hasZHitPoint) LogBlocked(resolution.ZHit, "Z");
            }
            wasBlocked = blocked;

            Vector3 actual = candidate.MoveForGrip(new Vector3(delta.X, 0f, delta.Y));
            Vector3 targetBlockPosition = candidate.transform.position + gripOffset;
            body.position = targetBlockPosition;
            transform.position = targetBlockPosition;
            Physics.SyncTransforms();
            debugSocket = candidate.transform.position;
            return new Vector3(actual.x, 0f, actual.z).sqrMagnitude > 0.000001f;
        }

        void LogBlocked(GripSweepHit hit, string axis)
        {
            if (!DevDebug) return;
            Debug.Log($"Grip blocked by {hit.ColliderName} at {ToUnity(hit.Point)} on {axis}", this);
        }

        static bool MathNeedsBlock(System.Numerics.Vector2 intended, System.Numerics.Vector2 actual) =>
            System.Math.Abs(intended.X - actual.X) > 0.0001f || System.Math.Abs(intended.Y - actual.Y) > 0.0001f;

        void ShowHeavyThoughtOnce()
        {
            if (heavyThoughtShown) return;
            heavyThoughtShown = true;
            if (dialogueRunner == null || !dialogueRunner.HasLineListener) return;
            var line = ScriptableObject.CreateInstance<DialogueLine>();
            line.id = "block.too_heavy";
            line.text = config.tooHeavyThought;
            StartCoroutine(ShowThought(line));
        }

        IEnumerator ShowThought(DialogueLine line)
        {
            yield return dialogueRunner.Play(new DialogueSequence(new[] { line }));
            Destroy(line);
        }

        public bool ReleaseGrip() => FinishGrip(false);

        public void ReleaseForRespawn() => FinishGrip(true);

        bool FinishGrip(bool force)
        {
            if (!gripping) return true;
            if (snapRoutine != null) StopCoroutine(snapRoutine);
            snapRoutine = null;
            if (snapPending && player != null) player.RemoveLock(SnapLock);
            snapPending = false;
            if (!force && config.snapToGrid)
            {
                Vector3 original = transform.position;
                var snapped = GripLogic.SnapToGrid(new System.Numerics.Vector2(original.x, original.z), config.gridSize);
                Vector3 p = new Vector3(snapped.X, original.y, snapped.Y);
                transform.position = p;
                body.position = p;
                Physics.SyncTransforms();
                if (PairOverlaps())
                {
                    transform.position = original;
                    body.position = original;
                    Physics.SyncTransforms();
                }
            }
            for (int i = 0; !force && i < 5 && PairOverlaps(); i++)
            {
                Vector3 away = player.transform.position - transform.position;
                if (away.sqrMagnitude < 0.0001f) away = -transform.forward;
                player.MoveWhileLocked(player.transform.position + away.normalized * 0.05f, lockedFacing);
            }
            Physics.SyncTransforms();
            if (PairOverlaps() && !force) return false;
            if (physicsMode != null && config.mode == GripMode.PhysicsDriven) physicsMode.EndGrip();
            body.position = transform.position;
            body.isKinematic = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints |= RigidbodyConstraints.FreezeRotation;
            if (ignoredPairCollision && player != null)
            {
                Physics.IgnoreCollision(player.GetComponent<CharacterController>(), box, false);
                ignoredPairCollision = false;
            }
            player?.SetGrippedBlock(null);
            player = null;
            gripping = false;
            gripVelocity = System.Numerics.Vector2.Zero;
            if (DevDebug) Debug.Log($"Grip stopped: {name}", this);
            return true;
        }

        bool PairOverlaps()
        {
            if (player == null) return false;
            return player.GetComponent<CharacterController>().bounds.Intersects(box.bounds);
        }

        void OnGUI()
        {
            if (!DevDebug || !gripping) return;
            GUI.Label(new Rect(16f, 64f, 300f, 32f), "Gripping");
        }

        void OnDrawGizmosSelected()
        {
            if (config == null || !config.devDebug) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(debugSocket, 0.08f);
            var collider = GetComponent<BoxCollider>();
            if (collider == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(collider.center, collider.size);
            Gizmos.matrix = Matrix4x4.identity;
            if (hasXHitPoint) { Gizmos.color = Color.red; Gizmos.DrawSphere(lastBlockHitPoint, 0.08f); }
            if (hasZHitPoint) { Gizmos.color = Color.magenta; Gizmos.DrawSphere(lastPlayerHitPoint, 0.08f); }
        }

        void OnDisable() => ReleaseForRespawn();

        void ResetToStart()
        {
            if (gripping) return;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = startPosition;
            transform.position = startPosition;
        }

        static System.Numerics.Vector3 ToNumerics(Vector3 value) => new System.Numerics.Vector3(value.x, value.y, value.z);
        static Vector3 ToUnity(System.Numerics.Vector3 value) => new Vector3(value.X, value.Y, value.Z);
    }
}
