using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Game.Parts;
using Game.Player.Logic;
using System.Collections.Generic;

namespace Game.Player
{
    [RequireComponent(typeof(CharacterController), typeof(Battery))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] PlayerStats stats;
        [SerializeField] InputActionReference move, run, dash;
        [Tooltip("Movement is relative to this view's yaw. Empty = world axes.")]
        [SerializeField] Transform view;

        CharacterController cc;
        Battery battery;
        readonly ControlLockSet controlLocks = new ControlLockSet();
        float dashReadyAt;
        bool dashing;
        float verticalVelocity;
        HorizontalSpeed horizontalSpeed;
        Coroutine dashRoutine;
        float carrySpeedMultiplier = 1f;
        Game.Puzzle.PushPullGrabber pushPullGrabber;

        public PartInventory Inventory { get; private set; }
        public PartLoadout Loadout => Inventory?.Loadout;
        public Vector3 CarryHoldLocalPosition => stats.carryHoldLocalPosition;
        public float ThrowImpulse => stats.throwImpulse;
        public float ThrowLift => stats.throwLift;
        public CharacterController CharacterController => cc != null ? cc : GetComponent<CharacterController>();
        public float CharacterRadius => CharacterController.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
        /// Move input as world X/Z.
        public Vector2 MoveInput
        {
            get
            {
                if (move == null || move.action == null) return Vector2.zero;
                Vector2 raw = move.action.ReadValue<Vector2>();
                if (view == null) return raw;
                HorizontalSpeed world = MovementResponse.RotateInput(raw.x, raw.y, view.eulerAngles.y);
                return new Vector2(world.X, world.Y);
            }
        }
        public bool IsDashing => dashing;
        public bool IsGrabbing => pushPullGrabber != null && pushPullGrabber.IsActive;
        public bool ControlEnabled => !controlLocks.IsLocked;
        public bool IsGrounded => cc != null && cc.isGrounded;

        public void AddLock(string reason)
        {
            if (!controlLocks.Add(reason)) return;
            horizontalSpeed = new HorizontalSpeed(0f, 0f);
            if (dashRoutine == null) return;
            StopCoroutine(dashRoutine);
            dashRoutine = null;
            dashing = false;
        }
        public void RemoveLock(string reason) => controlLocks.Remove(reason);
        public void SetCarrySpeedMultiplier(float multiplier) => carrySpeedMultiplier = Mathf.Clamp(multiplier, 0.1f, 1f);

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            battery = GetComponent<Battery>();
            pushPullGrabber = GetComponent<Game.Puzzle.PushPullGrabber>();
            if (stats == null) { Debug.LogError("PlayerStats is required.", this); enabled = false; return; }
            Inventory = new PartInventory(stats.totalSlots);
            battery.Loadout = Loadout;
        }

        void OnEnable()
        {
            if (move == null || run == null || dash == null || move.action == null || run.action == null || dash.action == null) { Debug.LogError("Move, Run, and Dash actions are required.", this); enabled = false; return; }
            move.action.Enable(); run.action.Enable(); dash.action.Enable();
            dash.action.performed += OnDash;
        }

        void OnDisable()
        {
            if (dashRoutine != null) StopCoroutine(dashRoutine);
            dashRoutine = null;
            dashing = false;
            horizontalSpeed = new HorizontalSpeed(0f, 0f);
            if (dash != null) dash.action.performed -= OnDash;
            if (move != null && move.action != null) move.action.Disable();
            if (run != null && run.action != null) run.action.Disable();
            if (dash != null && dash.action != null) dash.action.Disable();
        }

        public void RestoreParts(IEnumerable<PartData> ownedParts, IEnumerable<PartData> equippedParts)
        {
            Inventory.Restore(ownedParts, equippedParts);
        }

        void Update()
        {
            if (IsGrabbing)
            {
                battery.Tick(pushPullGrabber.IsMoving, false, Time.deltaTime);
                return;
            }
            if (!ControlEnabled)
            {
                horizontalSpeed = new HorizontalSpeed(0f, 0f);
                return;
            }
            if (dashing) return;

            Vector2 in2 = MoveInput;
            float speed = (run.action.IsPressed() ? stats.runSpeed : stats.walkSpeed) * Loadout.SpeedMultiplier * carrySpeedMultiplier;
            HorizontalSpeed targetSpeed = MovementResponse.NormalizeInput(in2.x, in2.y, stats.inputDeadzone, speed);
            horizontalSpeed = MovementResponse.Approach(horizontalSpeed, targetSpeed, stats.acceleration, stats.deceleration, Time.deltaTime);
            bool moving = horizontalSpeed.X * horizontalSpeed.X + horizontalSpeed.Y * horizontalSpeed.Y > 0.0001f;
            bool running = run.action.IsPressed();

            if (moving)
            {
                Vector3 dir = new Vector3(horizontalSpeed.X, 0f, horizontalSpeed.Y).normalized;
                cc.Move(new Vector3(horizontalSpeed.X, 0f, horizontalSpeed.Y) * Time.deltaTime);
                Quaternion target = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, stats.turnSpeed * Time.deltaTime);
            }
            ApplyGravity();
            battery.Tick(moving, running, Time.deltaTime);
        }

        void ApplyGravity()
        {
            if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -1f;
            else verticalVelocity += Physics.gravity.y * Time.deltaTime;
            cc.Move(Vector3.up * verticalVelocity * Time.deltaTime);
        }

        void OnDash(InputAction.CallbackContext _)
        {
            if (!ControlEnabled || dashing || IsGrabbing || Time.time < dashReadyAt || battery.Current < stats.dashBatteryCost * Loadout.PowerDrainMultiplier) return;
            horizontalSpeed = new HorizontalSpeed(0f, 0f);
            dashRoutine = StartCoroutine(DashRoutine());
        }

        public void ReleaseGripForRespawn()
        {
            pushPullGrabber?.ReleaseForRespawn();
        }
        public void SpendPushBattery(float amount) => battery.Spend(amount * (Loadout?.PowerDrainMultiplier ?? 1f));

        public void MoveWhileLocked(Vector3 position, Quaternion rotation)
        {
            if (cc == null || !cc.enabled) return;
            cc.Move(position - transform.position);
            transform.rotation = rotation;
        }

        IEnumerator DashRoutine()
        {
            dashing = true;
            dashReadyAt = Time.time + stats.dashCooldown;
            battery.Spend(stats.dashBatteryCost * Loadout.PowerDrainMultiplier);
            Vector2 input = MoveInput;
            Vector3 dir = input.sqrMagnitude > stats.inputDeadzone * stats.inputDeadzone
                ? new Vector3(input.x, 0f, input.y).normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(dir);
            for (float t = 0; t < stats.dashTime; t += Time.deltaTime)
            {
                cc.Move(dir * stats.dashSpeed * Loadout.SpeedMultiplier * carrySpeedMultiplier * Time.deltaTime);
                yield return null;
            }
            dashing = false;
            dashRoutine = null;
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            if (dashRoutine != null) StopCoroutine(dashRoutine);
            dashRoutine = null;
            dashing = false;
            horizontalSpeed = new HorizontalSpeed(0f, 0f);
            verticalVelocity = 0f;
            cc.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            cc.enabled = true;
            cc.Move(Vector3.zero);
        }
    }
}
