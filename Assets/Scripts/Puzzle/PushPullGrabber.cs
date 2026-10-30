using System.Collections;
using Game.CameraRig;
using Game.Dialogue;
using Game.Player;
using Game.Puzzle.Logic;
using UnityEngine;

namespace Game.Puzzle
{
    [RequireComponent(typeof(PlayerController), typeof(PushableDetector))]
    public sealed class PushPullGrabber : MonoBehaviour
    {
        const string SnapLock = "grab.snap";
        const string GripLock = "grab.active";
        [SerializeField] PlayerController player;
        [SerializeField] PushableDetector detector;
        [SerializeField] MonoBehaviour thoughtPresenterComponent;
        [SerializeField] Animator animator;
        [SerializeField] string grabTrigger = "Grab";
        [SerializeField] string releaseTrigger = "Release";
        [SerializeField] AudioSource scrapeAudio;
        [SerializeField] FixedFollowCamera cameraRig;

        readonly PushPullStateMachine state = new PushPullStateMachine();
        IPushable pushable;
        UnityPushPullSweep sweep;
        Coroutine snapRoutine;
        Vector3 snapStartPosition;
        Quaternion snapStartRotation;
        Vector3 relativePlayerPosition;
        Quaternion relativePlayerRotation;
        Vector3 contactPoint;
        float moveSpeed;
        PushableFace gripFace;
        Vector3 gripAxis;
        float currentLag;
        float maximumLag;
        bool consumesInteract;
        bool heavyThoughtShown;
        bool wasBlocked;
        bool moving;
        GUIStyle debugStyle;

        public bool IsActive => state.State != PushPullState.Idle;
        public bool IsMoving => moving;
        public bool ConsumesInteract => consumesInteract;
        public PushPullState State => state.State;
        public string Prompt => state.State switch
        {
            PushPullState.Snapping => "E: grip",
            PushPullState.Gripping => "E: release",
            _ => detector != null && detector.Nearest != null ? "E: grip" : null
        };

        IThoughtPresenter ThoughtPresenter => thoughtPresenterComponent as IThoughtPresenter;

        void Awake()
        {
            if (player == null) player = GetComponent<PlayerController>();
            if (detector == null) detector = GetComponent<PushableDetector>();
            debugStyle = new GUIStyle { alignment = TextAnchor.UpperLeft, fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
        }

        public void HandleInteractStarted()
        {
            if (state.State != PushPullState.Idle)
            {
                consumesInteract = true;
                Release(false);
                return;
            }

            IPushable candidate = detector != null ? detector.Refresh() : null;
            if (candidate == null) return;
            consumesInteract = true;
            pushable = candidate;
            PushableConfig config = pushable.Config;
            float force = player.Loadout?.PushPullForce ?? 1f;
            if (PushPullLogic.Speed(force, config.mass, config.minimumForceMassRatio, config.moveSpeed, config.speedMultiplier) <= 0f)
            {
                ShowTooHeavy(config);
                pushable = null;
                return;
            }

            BeginSnap();
        }

        public void HandleInteractCanceled()
        {
            consumesInteract = false;
        }

        public void ReleaseForRespawn() => Release(true);
        public void ReleaseForSave() => Release(false);

        public void ReleaseForObjectReset(Pushable item)
        {
            if (pushable != null && pushable.Component == item) Release(true);
            else item.EndGrip(true);
        }

        void BeginSnap()
        {
            if (pushable == null || !state.BeginSnap()) return;
            var cc = player.CharacterController;
            sweep = new UnityPushPullSweep(pushable, transform, cc, pushable.Config.collisionLayers);
            snapStartPosition = transform.position;
            snapStartRotation = transform.rotation;
            player.AddLock(SnapLock);

            BoxCollider box = pushable.Collider;
            Vector3 localPlayer = pushable.Transform.InverseTransformPoint(transform.position) - box.center;
            PushableFace face = PushPullLogic.NearestFace(ToNumerics(localPlayer), ToNumerics(box.size * 0.5f));
            gripFace = face;
            Vector3 half = Vector3.Scale(box.size * 0.5f, Abs(pushable.Transform.lossyScale));
            Vector3 center = box.transform.TransformPoint(box.center);
            Vector3 target = ToUnity(PushPullLogic.SocketPosition(ToNumerics(center), ToNumerics(pushable.Transform.rotation),
                ToNumerics(half), face, transform.position.y, player.CharacterRadius, pushable.Config.gripDistance));
            Vector3 inward = -(pushable.Transform.rotation * ToUnity(PushPullLogic.FaceNormal(face)));
            gripAxis = inward;
            inward.y = 0f;
            Quaternion targetRotation = inward.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(inward.normalized) : transform.rotation;
            if (!sweep.SnapPathClear(target))
            {
                state.FinishSnap(false);
                player.RemoveLock(SnapLock);
                pushable = null;
                return;
            }

            snapRoutine = StartCoroutine(SnapToSocket(target, targetRotation, pushable.Config.snapDuration));
        }

        IEnumerator SnapToSocket(Vector3 target, Quaternion targetRotation, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                player.MoveWhileLocked(Vector3.Lerp(snapStartPosition, target, eased), Quaternion.Slerp(snapStartRotation, targetRotation, eased));
                yield return null;
            }
            player.MoveWhileLocked(target, targetRotation);
            pushable.BeginGrip(this);
            pushable.Component.ShowGripFace(gripFace);
            player.CharacterController.enabled = false;
            PairPose pose = CurrentPose();
            relativePlayerPosition = ToUnity(PushPullLogic.RelativePosition(pose.playerPosition, pose.objectPosition, pose.objectRotation));
            relativePlayerRotation = ToUnity(PushPullLogic.RelativeRotation(pose.playerRotation, pose.objectRotation));
            contactPoint = pushable.Collider.ClosestPoint(transform.position);
            player.AddLock(GripLock);
            player.RemoveLock(SnapLock);
            state.FinishSnap(true);
            snapRoutine = null;
            heavyThoughtShown = false;
            wasBlocked = false;
            currentLag = 0f;
            maximumLag = 0f;
            if (animator != null && !string.IsNullOrEmpty(grabTrigger)) animator.SetTrigger(grabTrigger);
            PlayScrape(pushable.Config, false, 0f);
        }

        void FixedUpdate()
        {
            if (state.State != PushPullState.Gripping || pushable == null) return;
            PushableConfig config = pushable.Config;
            float dt = Time.fixedDeltaTime;
            float force = player.Loadout?.PushPullForce ?? 1f;
            float speedLimit = PushPullLogic.Speed(force, config.mass, config.minimumForceMassRatio, config.moveSpeed, config.speedMultiplier);
            float turnRate = PushPullLogic.TurnRate(force, config.mass, config.minimumForceMassRatio,
                config.turnRateDegreesPerSecond, config.turnRateMultiplier);
            if (speedLimit <= 0f)
            {
                if (!heavyThoughtShown) ShowTooHeavy(config);
                heavyThoughtShown = true;
            }

            Vector2 input = player.MoveInput;
            float axisInput = input.y;
            if (config.axisMode == PushableAxisMode.AxisLocked)
            {
                Vector3 projected = ToUnity(PushPullLogic.ProjectAxisLockedInput(new System.Numerics.Vector3(input.x, 0f, input.y),
                    ToNumerics(gripAxis), config.allowWorldX, config.allowWorldZ));
                axisInput = Vector3.Dot(projected, gripAxis);
            }
            float targetSpeed = Mathf.Abs(axisInput) < 0.1f || speedLimit <= 0f ? 0f : Mathf.Sign(axisInput) * speedLimit * Mathf.Abs(axisInput);
            moveSpeed = PushPullLogic.Approach(moveSpeed, targetSpeed, config.acceleration, config.deceleration, dt);
            PairPose pose = CurrentPose();
            Vector3 requested = (config.axisMode == PushableAxisMode.AxisLocked ? gripAxis : transform.forward) * moveSpeed * dt;
            PairPose translated = PushPullLogic.ResolveTranslation(pose, ToNumerics(requested), config.collisionSkin, sweep, out float applied);
            Vector3 appliedDelta = ToUnity(translated.playerPosition - pose.playerPosition);
            if (config.mode == PushableMode.PhysicsDriven)
            {
                Vector3 expectedPlayer = ToUnity(pose.objectPosition) + ToUnity(pose.objectRotation) * relativePlayerPosition;
                Vector3 error = transform.position - expectedPlayer;
                System.Numerics.Vector3 gated = PushPullLogic.ClampDeltaByLag(ToNumerics(error), ToNumerics(appliedDelta), config.maxLag);
                translated = PushPullLogic.Translate(pose, gated);
                appliedDelta = ToUnity(gated);
            }
            bool blocked = applied < 0.999f;
            if (config.gapEdgeBehavior == GapEdgeBehavior.Stop && !sweep.HasGroundSupport(translated))
            {
                translated = pose;
                appliedDelta = Vector3.zero;
                blocked = true;
            }

            PairPose result = translated;
            bool rotatedPair = false;
            float turn = config.axisMode == PushableAxisMode.AxisLocked || Mathf.Abs(input.x) < 0.1f ? 0f : input.x * turnRate * dt;
            if (Mathf.Abs(turn) > 0.001f)
            {
                Vector3 pivot = config.pivot switch
                {
                    RotationPivot.Player => ToUnity(translated.playerPosition),
                    RotationPivot.ObjectCenter => ToUnity(translated.objectPosition),
                    _ => contactPoint + appliedDelta
                };
                if (PushPullLogic.TryRotate(translated, ToNumerics(pivot), turn, config.maxTurnStepDegrees, sweep, out PairPose rotated))
                {
                    result = rotated;
                    Quaternion turnRotation = Quaternion.AngleAxis(turn, Vector3.up);
                    contactPoint = pivot + turnRotation * (contactPoint + appliedDelta - pivot);
                    rotatedPair = true;
                }
                else blocked = true;
            }

            if (!rotatedPair) contactPoint += appliedDelta;

            Vector3 objectPosition = ToUnity(result.objectPosition);
            Quaternion objectRotation = ToUnity(result.objectRotation);
            Vector3 playerPosition = objectPosition + objectRotation * relativePlayerPosition;
            Quaternion playerRotation = objectRotation * relativePlayerRotation;
            PairPose finalPose = new PairPose(ToNumerics(playerPosition), ToNumerics(playerRotation), result.objectPosition, result.objectRotation);
            if (config.gapEdgeBehavior == GapEdgeBehavior.FallAndRelease && !sweep.HasGroundSupport(finalPose))
            {
                pushable.MoveTo(new Pose(objectPosition, objectRotation), dt);
                transform.SetPositionAndRotation(playerPosition, playerRotation);
                Release(false);
                return;
            }

            pushable.MoveTo(new Pose(objectPosition, objectRotation), dt);
            transform.SetPositionAndRotation(playerPosition, playerRotation);
            if (config.mode == PushableMode.Kinematic) Physics.SyncTransforms();
            currentLag = Vector3.Distance(transform.position, pushable.Transform.position + pushable.Transform.rotation * relativePlayerPosition);
            maximumLag = Mathf.Max(maximumLag, currentLag);
            if (config.devDebug) Debug.Log($"Pushable lag: {currentLag:F4} m (max {maximumLag:F4} m)", pushable.Component);
            moving = Mathf.Abs(moveSpeed) > 0.02f && (appliedDelta.sqrMagnitude > 0f || Mathf.Abs(turn) > 0.001f);
            if (blocked && !wasBlocked && cameraRig != null) cameraRig.Shake(config.blockedShake);
            wasBlocked = blocked;
        }

        void Update()
        {
            if (state.State != PushPullState.Gripping || pushable == null) return;
            PushableConfig config = pushable.Config;
            player.SpendPushBattery(config.batteryCostPerSecond * Time.deltaTime);
            PlayScrape(config, moving, Mathf.Abs(moveSpeed));
        }

        void Release(bool resetObject)
        {
            bool wasGripping = state.State == PushPullState.Gripping;
            if (state.State == PushPullState.Idle || !state.BeginRelease()) return;
            if (snapRoutine != null)
            {
                StopCoroutine(snapRoutine);
                snapRoutine = null;
            }
            if (pushable != null && pushable.IsGripping)
            {
                if (!resetObject) SnapToGridOnRelease();
                if (resetObject)
                    transform.SetPositionAndRotation(snapStartPosition, snapStartRotation);
                else EnsurePlayerClearOfBlock();
                pushable.Component.ClearGripFeedback();
                pushable.EndGrip(resetObject);
            }
            else if (!wasGripping)
                transform.SetPositionAndRotation(snapStartPosition, snapStartRotation);

            if (player.CharacterController != null && !player.CharacterController.enabled)
            {
                player.CharacterController.enabled = true;
                Physics.SyncTransforms();
                player.CharacterController.Move(Vector3.zero);
            }
            player.RemoveLock(SnapLock);
            player.RemoveLock(GripLock);
            player.SetCarrySpeedMultiplier(1f);
            if (animator != null && !string.IsNullOrEmpty(releaseTrigger)) animator.SetTrigger(releaseTrigger);
            PlayScrape(null, false, 0f);
            pushable = null;
            sweep = null;
            moveSpeed = 0f;
            moving = false;
            currentLag = 0f;
            state.FinishRelease();
        }

        void SnapToGridOnRelease()
        {
            if (pushable == null || !pushable.Config.snapToGrid || pushable.Config.gridSize <= 0f) return;
            Pose current = pushable.WorldPose;
            Vector3 target = ToUnity(PushPullLogic.SnapToGrid(ToNumerics(current.position), pushable.Config.gridSize));
            Vector3 delta = target - current.position;
            PairPose pair = CurrentPose();
            PairPose snapped = PushPullLogic.ResolveTranslation(pair, ToNumerics(delta), pushable.Config.collisionSkin, sweep, out float fraction);
            if (fraction < 0.999f) return;
            Vector3 playerDelta = ToUnity(snapped.playerPosition - pair.playerPosition);
            pushable.SetPoseForRelease(new Pose(target, current.rotation));
            transform.position += playerDelta;
            Physics.SyncTransforms();
        }

        void EnsurePlayerClearOfBlock()
        {
            if (sweep == null || sweep.PlayerCapsuleClear(transform.position, transform.rotation, out _)) return;
            Vector3 back = -transform.forward * 0.05f;
            Vector3 candidate = transform.position;
            for (int i = 0; i < 16; i++)
            {
                candidate += back;
                if (!sweep.PlayerCapsuleClear(candidate, transform.rotation, out _)) continue;
                transform.position = candidate;
                return;
            }
            transform.SetPositionAndRotation(snapStartPosition, snapStartRotation);
        }

        PairPose CurrentPose()
        {
            Pose objectPose = pushable.WorldPose;
            return new PairPose(ToNumerics(transform.position), ToNumerics(transform.rotation),
                ToNumerics(objectPose.position), ToNumerics(objectPose.rotation));
        }

        void ShowTooHeavy(PushableConfig config)
        {
            if (ThoughtPresenter != null) ThoughtPresenter.ShowThought(config.tooHeavyThought);
        }

        void PlayScrape(PushableConfig config, bool shouldPlay, float speed)
        {
            if (scrapeAudio == null) return;
            if (!shouldPlay || config == null)
            {
                if (scrapeAudio.isPlaying) scrapeAudio.Stop();
                return;
            }
            AudioClip clip = config.mass >= 2f ? config.heavyScrapeLoop : config.scrapeLoop;
            if (clip == null) clip = config.scrapeLoop != null ? config.scrapeLoop : config.heavyScrapeLoop;
            if (clip == null) return;
            if (scrapeAudio.clip != clip)
            {
                scrapeAudio.clip = clip;
                scrapeAudio.loop = true;
                scrapeAudio.Play();
            }
            else if (!scrapeAudio.isPlaying) scrapeAudio.Play();
            scrapeAudio.volume = Mathf.Clamp01(speed / Mathf.Max(0.01f, config.moveSpeed * config.speedMultiplier));
        }

        void OnDisable() => Release(false);

        void OnGUI()
        {
            if (state.State != PushPullState.Gripping || pushable == null || !pushable.Config.devDebug) return;
            GUI.Label(new Rect(16f, 64f, 420f, 34f), $"Gripping | lag {currentLag:F3} m | max {maximumLag:F3} m", debugStyle);
        }

        static Vector3 Abs(Vector3 value) => new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
        static System.Numerics.Vector3 ToNumerics(Vector3 value) => new System.Numerics.Vector3(value.x, value.y, value.z);
        static System.Numerics.Quaternion ToNumerics(Quaternion value) => new System.Numerics.Quaternion(value.x, value.y, value.z, value.w);
        static Vector3 ToUnity(System.Numerics.Vector3 value) => new Vector3(value.X, value.Y, value.Z);
        static Quaternion ToUnity(System.Numerics.Quaternion value) => new Quaternion(value.X, value.Y, value.Z, value.W);
    }
}
