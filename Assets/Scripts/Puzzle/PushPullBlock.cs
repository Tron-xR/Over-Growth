using System.Collections;
using Game.Dialogue;
using Game.Player;
using Game.Puzzle.Logic;
using UnityEngine;

namespace Game.Puzzle
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public class PushPullBlock : Interactable
    {
        const string SnapLock = "grab.snap";
        [SerializeField] BlockConfig config;
        [SerializeField] DialogueRunner dialogueRunner;
        Rigidbody body;
        BoxCollider blockCollider;
        RigidbodyConstraints originalConstraints;
        Vector3 startPosition;
        Quaternion startRotation;
        bool originalKinematic;
        bool gripping;
        bool snapInProgress;
        bool heavyThoughtShown;
        PlayerController grippedPlayer;
        Vector3 gripNormal;
        Vector3 gripBlockTargetPosition;
        Vector3 gripOffsetLocal;
        Quaternion gripRotation;
        Vector3 debugSocket;
        Vector3 playerSweepStart, playerSweepEnd, playerSweepSize;
        Vector3 blockSweepStart, blockSweepEnd, blockSweepSize;
        bool wasBlocked;
        bool collisionIgnored;
        Coroutine snapRoutine;
        Vector3 gripVelocity;

        public bool IsGripping => gripping;
        public bool DevDebug => config != null && config.devDebug;

        public bool CanGrip(PlayerController player) => player != null && config != null && !gripping &&
            (transform.position - player.transform.position).sqrMagnitude <= config.grabRange * config.grabRange;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            blockCollider = GetComponent<BoxCollider>();
            startPosition = transform.position;
            startRotation = transform.rotation;
            prompt = "E: grip";
            if (config == null) { Debug.LogError("PushPullBlock requires a BlockConfig.", this); enabled = false; return; }

            body.mass = config.mass;
            body.linearDamping = config.drag;
            body.constraints |= RigidbodyConstraints.FreezeRotation;
            originalConstraints = body.constraints;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            blockCollider.sharedMaterial = config.SlideMaterial;
        }

        void Update()
        {
            if (transform.position.y < config.killPlaneY) ResetToStart();
        }

        public override void Interact(PlayerController player) => TryBeginGrip(player);

        public bool TryBeginGrip(PlayerController player)
        {
            if (!CanGrip(player)) return false;

            Vector3 localPlayer = transform.InverseTransformPoint(player.transform.position) - blockCollider.center;
            GripFace gripFace = PushPullLogic.ChooseGripFace(localPlayer.x, localPlayer.z);
            Vector3 localNormal = gripFace switch
            {
                GripFace.PositiveX => Vector3.right,
                GripFace.NegativeX => Vector3.left,
                GripFace.PositiveZ => Vector3.forward,
                _ => Vector3.back
            };
            gripNormal = transform.TransformDirection(localNormal).normalized;
            gripRotation = Quaternion.LookRotation(-gripNormal, Vector3.up);
            Vector3 targetPosition = body.position + gripNormal *
                (Mathf.Max(blockCollider.bounds.extents.x, blockCollider.bounds.extents.z) + player.CharacterRadius + config.socketGap);
            targetPosition.y = player.transform.position.y;
            debugSocket = targetPosition;
            Quaternion targetRotation = gripRotation;

            originalKinematic = body.isKinematic;
            body.isKinematic = true;
            body.constraints = originalConstraints | RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.None;
            body.rotation = gripRotation;
            transform.rotation = gripRotation;
            Physics.SyncTransforms();
            var controller = player.GetComponent<CharacterController>();
            Physics.IgnoreCollision(controller, blockCollider, true);
            collisionIgnored = true;
            gripBlockTargetPosition = body.position;
            gripVelocity = Vector3.zero;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            gripping = true;
            snapInProgress = true;
            grippedPlayer = player;
            player.SetGrippedBlock(this);
            player.AddLock(SnapLock);
            snapRoutine = StartCoroutine(SnapPlayer(player, targetPosition, targetRotation));
            if (DevDebug) Debug.Log($"Grip started: {name}", this);
            return true;
        }

        IEnumerator SnapPlayer(PlayerController player, Vector3 targetPosition, Quaternion targetRotation)
        {
            Vector3 start = player.transform.position;
            Quaternion startFacing = player.transform.rotation;
            float duration = config.snapDuration;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = t * t * (3f - 2f * t);
                player.MoveWhileLocked(Vector3.Lerp(start, targetPosition, eased), Quaternion.Slerp(startFacing, targetRotation, eased));
                yield return null;
            }
            player.MoveWhileLocked(targetPosition, targetRotation);
            gripBlockTargetPosition = body.position;
            gripOffsetLocal = Quaternion.Inverse(gripRotation) * (player.transform.position - body.position);
            debugSocket = player.transform.position;
            snapInProgress = false;
            snapRoutine = null;
            player.RemoveLock(SnapLock);
        }

        public bool MoveGrip(PlayerController player, Vector2 input, float deltaTime)
        {
            if (!gripping || snapInProgress || player != grippedPlayer) return false;
            bool axisLock = config.axisLockMode == AxisLockMode.GripAxisOnly;
            GripDelta movement = PushPullLogic.ProjectMovement(input.x, input.y, gripNormal.x, gripNormal.z, axisLock);
            float speed = PushPullLogic.PushSpeed(player.Loadout?.PushPullForce ?? 1f, config.mass) * config.speedScale;
            if (speed <= 0f)
            {
                ShowHeavyThoughtOnce();
                gripVelocity = PushPullLogic.ApproachGripVelocity(gripVelocity, Vector3.zero, config.gripDeceleration, deltaTime);
                return false;
            }

            Vector3 inputDirection = new Vector3(movement.X, 0f, movement.Z);
            if (inputDirection.sqrMagnitude > 1f) inputDirection.Normalize();
            Vector3 desiredVelocity = inputDirection * Mathf.Min(speed, config.maxMoveSpeed);
            float response = desiredVelocity.sqrMagnitude > gripVelocity.sqrMagnitude ? config.gripAcceleration : config.gripDeceleration;
            gripVelocity = PushPullLogic.ApproachGripVelocity(gripVelocity, desiredVelocity, response, deltaTime);
            Vector3 intendedDelta = gripVelocity * deltaTime;
            if (intendedDelta.sqrMagnitude < 0.000001f) return false;
            Quaternion targetRotation = gripRotation;
            GripDelta resolved = PushPullLogic.ResolveDeltaPerAxis(intendedDelta.x, intendedDelta.z, (x, z) =>
            {
                Vector3 playerDelta = new Vector3(x, 0f, z);
                Vector3 targetBlock = PushPullLogic.GripBlockPosition(player.transform.position + playerDelta, targetRotation, gripOffsetLocal);
                return IsPathBlocked(playerDelta, targetBlock, targetRotation, player);
            });
            Vector3 intended = new Vector3(resolved.X, 0f, resolved.Z);
            if (Mathf.Abs(resolved.X - intendedDelta.x) > 0.0001f || Mathf.Abs(resolved.Z - intendedDelta.z) > 0.0001f)
            {
                if (!wasBlocked && DevDebug) Debug.Log($"Grip blocked: {name}", this);
                wasBlocked = true;
            }
            else wasBlocked = false;
            if (intended.sqrMagnitude < 0.000001f) return false;

            Vector3 playerStart = player.transform.position;
            Vector3 actual = player.MoveForGrip(intended);
            if (actual.sqrMagnitude < 0.000001f) return false;
            Vector3 targetBlockPosition = PushPullLogic.GripBlockPosition(player.transform.position, targetRotation, gripOffsetLocal);
            if (IsPathBlocked(Vector3.zero, targetBlockPosition, targetRotation, player))
            {
                player.MoveWhileLocked(playerStart, player.transform.rotation);
                gripVelocity = Vector3.zero;
                if (!wasBlocked && DevDebug) Debug.Log($"Grip blocked: {name}", this);
                wasBlocked = true;
                return false;
            }

            gripBlockTargetPosition = targetBlockPosition;
            gripRotation = targetRotation;
            player.MoveWhileLocked(player.transform.position, gripRotation);
            body.rotation = gripRotation;
            debugSocket = player.transform.position;
            body.position = gripBlockTargetPosition;
            transform.SetPositionAndRotation(gripBlockTargetPosition, gripRotation);
            Physics.SyncTransforms();
            return true;
        }

        bool IsPathBlocked(Vector3 playerDelta, Vector3 targetBlockPosition, Quaternion targetBlockRotation, PlayerController player)
        {
            Vector3 blockDelta = targetBlockPosition - gripBlockTargetPosition;
            Bounds bounds = blockCollider.bounds;
            Vector3 localCenterOffset = Quaternion.Inverse(body.rotation) * (bounds.center - body.position);
            Vector3 targetCenter = targetBlockPosition + targetBlockRotation * localCenterOffset;
            blockSweepStart = bounds.center;
            blockSweepEnd = targetCenter;
            blockSweepSize = bounds.extents * 2f;
            float blockDistance = blockDelta.magnitude;
            if (blockDistance > 0f)
            {
                foreach (var hit in Physics.BoxCastAll(bounds.center, bounds.extents - Vector3.one * 0.01f,
                             blockDelta / blockDistance, transform.rotation, blockDistance + 0.01f, Physics.DefaultRaycastLayers,
                             QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider == null || hit.collider == blockCollider || hit.collider.transform.IsChildOf(transform) ||
                        hit.collider.transform == player.transform || hit.collider.transform.IsChildOf(player.transform)) continue;
                    if (hit.distance < blockDistance - 0.01f) return true;
                }
            }

            Vector3 centerOffset = Vector3.Scale(blockCollider.center, transform.lossyScale);
            Vector3 halfExtents = Vector3.Scale(blockCollider.size * 0.5f, transform.lossyScale) - Vector3.one * 0.01f;
            foreach (var overlap in Physics.OverlapBox(targetBlockPosition + targetBlockRotation * centerOffset,
                         halfExtents, targetBlockRotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (overlap != blockCollider && !overlap.transform.IsChildOf(transform) &&
                    overlap.transform != player.transform && !overlap.transform.IsChildOf(player.transform)) return true;

            float distance = playerDelta.magnitude;
            if (distance <= 0f) return false;
            CharacterController capsule = player.GetComponent<CharacterController>();
            Vector3 center = player.transform.TransformPoint(capsule.center) + Vector3.up * 0.02f;
            float radius = capsule.radius * Mathf.Max(player.transform.lossyScale.x, player.transform.lossyScale.z);
            float halfSegment = Mathf.Max(0f, capsule.height * player.transform.lossyScale.y * 0.5f - radius);
            Vector3 top = center + Vector3.up * halfSegment;
            Vector3 bottom = center - Vector3.up * halfSegment;
            playerSweepStart = center;
            playerSweepEnd = center + playerDelta;
            playerSweepSize = new Vector3(radius * 2f, capsule.height, radius * 2f);
            foreach (var hit in Physics.CapsuleCastAll(top, bottom, radius - 0.01f, playerDelta / distance,
                         distance + 0.01f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider == null || hit.collider.transform == player.transform || hit.collider.transform.IsChildOf(player.transform) ||
                    hit.collider == blockCollider || hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.distance < distance - 0.01f) return true;
            }
            return false;
        }

        void ShowHeavyThoughtOnce()
        {
            if (heavyThoughtShown) return;
            heavyThoughtShown = true;
            if (dialogueRunner == null || !dialogueRunner.HasLineListener)
            {
                Debug.LogWarning("PushPullBlock could not show its too-heavy thought because no DialogueRunner listener is assigned.", this);
                return;
            }
            StartCoroutine(PlayHeavyThought());
        }

        IEnumerator PlayHeavyThought()
        {
            var line = ScriptableObject.CreateInstance<DialogueLine>();
            line.id = "block.too_heavy";
            line.text = "This block is too heavy for my current parts.";
            yield return dialogueRunner.Play(new DialogueSequence(new[] { line }));
            Destroy(line);
        }

        public void ReleaseGrip()
        {
            if (!gripping) return;
            if (snapRoutine != null) StopCoroutine(snapRoutine);
            snapRoutine = null;
            if (snapInProgress && grippedPlayer != null) grippedPlayer.RemoveLock(SnapLock);
            snapInProgress = false;
            body.position = gripBlockTargetPosition;
            body.rotation = gripRotation;
            transform.SetPositionAndRotation(body.position, gripRotation);
            if (config.snapToGrid)
            {
                Vector3 position = gripBlockTargetPosition;
                position.x = Mathf.Round(position.x / config.gridSize) * config.gridSize;
                position.z = Mathf.Round(position.z / config.gridSize) * config.gridSize;
                Vector3 snapDelta = position - gripBlockTargetPosition;
                body.position = position;
                transform.position = position;
                if (grippedPlayer != null)
                    grippedPlayer.MoveWhileLocked(grippedPlayer.transform.position + snapDelta, grippedPlayer.transform.rotation);
                gripBlockTargetPosition = position;
            }
            body.constraints = originalConstraints | RigidbodyConstraints.FreezeRotation;
            body.isKinematic = originalKinematic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            if (grippedPlayer != null)
            {
                if (collisionIgnored)
                {
                    Physics.IgnoreCollision(grippedPlayer.GetComponent<CharacterController>(), blockCollider, false);
                    collisionIgnored = false;
                }
                grippedPlayer.SetGrippedBlock(null);
            }
            grippedPlayer = null;
            gripping = false;
            gripVelocity = Vector3.zero;
            if (DevDebug) Debug.Log($"Grip stopped: {name}", this);
        }

        void OnDrawGizmosSelected()
        {
            if (!DevDebug) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(debugSocket, 0.08f);
            var box = GetComponent<BoxCollider>();
            if (box != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawWireCube(box.center, box.size);
                Gizmos.matrix = Matrix4x4.identity;
            }
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(playerSweepStart, playerSweepSize);
            Gizmos.DrawWireCube(playerSweepEnd, playerSweepSize);
            Gizmos.DrawLine(playerSweepStart, playerSweepEnd);
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireCube(blockSweepStart, blockSweepSize);
            Gizmos.DrawWireCube(blockSweepEnd, blockSweepSize);
            Gizmos.DrawLine(blockSweepStart, blockSweepEnd);
        }

        void OnDisable() => ReleaseGrip();

        void ResetToStart()
        {
            ReleaseGrip();
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = startPosition;
            body.rotation = startRotation;
        }
    }
}
