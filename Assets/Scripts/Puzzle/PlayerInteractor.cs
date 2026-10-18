using System.Collections.Generic;
using Game.Player;
using Game.Puzzle.Logic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Puzzle
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] InputActionReference interact;
        [SerializeField] InputActionReference throwAction;

        readonly HashSet<Interactable> nearby = new HashSet<Interactable>();
        readonly List<Collider> candidateColliders = new List<Collider>();
        readonly ObjectInteractionStateMachine state = new ObjectInteractionStateMachine();
        PlayerController player;
        PushPullGrabber pushPullGrabber;
        CarryableItem heldItem;
        GUIStyle promptStyle;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            pushPullGrabber = GetComponent<PushPullGrabber>();
            promptStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontSize = 28, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
        }

        void OnEnable()
        {
            if (interact == null || interact.action == null)
            {
                Debug.LogError("PlayerInteractor requires the Interact input action.", this);
                enabled = false;
                return;
            }
            interact.action.started += OnInteractStarted;
            interact.action.performed += OnInteract;
            interact.action.canceled += OnInteractCanceled;
            interact.action.Enable();
            if (throwAction != null && throwAction.action != null)
            {
                throwAction.action.performed += OnThrow;
                throwAction.action.Enable();
            }
        }

        void OnDisable()
        {
            if (interact != null && interact.action != null)
            {
                interact.action.started -= OnInteractStarted;
                interact.action.performed -= OnInteract;
                interact.action.canceled -= OnInteractCanceled;
                interact.action.Disable();
            }
            nearby.Clear();
            pushPullGrabber?.ReleaseForSave();
            pushPullGrabber?.HandleInteractCanceled();
            if (throwAction != null && throwAction.action != null)
            {
                throwAction.action.performed -= OnThrow;
                throwAction.action.Disable();
            }
        }

        void OnGUI()
        {
            string prompt = state.State == ObjectInteractionState.Carrying ? "E: drop    F: throw" :
                pushPullGrabber != null && pushPullGrabber.Prompt != null ? pushPullGrabber.Prompt : FindClosest()?.prompt;
            if (!string.IsNullOrEmpty(prompt))
                GUI.Label(new Rect(Screen.width * 0.2f, Screen.height - 90f, Screen.width * 0.6f, 48f), prompt, promptStyle);
            if (pushPullGrabber != null && pushPullGrabber.State != PushPullState.Idle)
                GUI.Label(new Rect(16f, 16f, 300f, 48f), pushPullGrabber.State.ToString(), promptStyle);
        }

        void OnTriggerEnter(Collider other)
        {
            var target = other.GetComponentInParent<Interactable>();
            if (target != null) nearby.Add(target);
        }

        void OnTriggerExit(Collider other)
        {
            var target = other.GetComponentInParent<Interactable>();
            if (target != null) nearby.Remove(target);
        }

        void OnInteractStarted(InputAction.CallbackContext _)
        {
            if (state.State == ObjectInteractionState.Carrying) return;
            if (!player.ControlEnabled && pushPullGrabber?.IsActive != true) return;
            pushPullGrabber?.HandleInteractStarted();
        }

        void OnInteractCanceled(InputAction.CallbackContext _) => pushPullGrabber?.HandleInteractCanceled();

        void OnInteract(InputAction.CallbackContext _)
        {
            if (pushPullGrabber != null && pushPullGrabber.ConsumesInteract) return;
            if (!player.ControlEnabled) return;
            if (state.State == ObjectInteractionState.Carrying) { ReleaseHeldItem(false); return; }

            Interactable closest = FindClosest();
            if (closest is CarryableItem item)
            {
                if (item.PickUp(player) && state.TryStart(ObjectInteractionState.Carrying))
                {
                    heldItem = item;
                    player.SetCarrySpeedMultiplier(item.CarrySpeedMultiplier);
                    nearby.Remove(item);
                }
                return;
            }
            closest?.Interact(player);
        }

        void OnThrow(InputAction.CallbackContext _)
        {
            if (player.ControlEnabled && state.State == ObjectInteractionState.Carrying) ReleaseHeldItem(true);
        }

        void ReleaseHeldItem(bool throwIt)
        {
            if (heldItem == null || !heldItem.Release(player, throwIt)) return;
            heldItem = null;
            player.SetCarrySpeedMultiplier(1f);
            state.Release(ObjectInteractionState.Carrying);
        }

        Interactable FindClosest()
        {
            Interactable closest = null;
            float closestDistance = float.PositiveInfinity;
            int closestPriority = int.MaxValue;
            int closestInstanceId = int.MaxValue;
            foreach (var target in nearby)
            {
                if (target == null) continue;
                if (target is CarryableItem carryable && !carryable.CanPickUp(player)) continue;
                float distance = DistanceToCandidateBounds(target);
                int priority = target is CarryableItem ? 1 : 2;
                int instanceId = target.GetInstanceID();
                if (!InteractionSelectionLogic.IsBetterCandidate(distance, priority, instanceId,
                        closestDistance, closestPriority, closestInstanceId)) continue;
                closest = target;
                closestDistance = distance;
                closestPriority = priority;
                closestInstanceId = instanceId;
            }
            return closest;
        }

        float DistanceToCandidateBounds(Interactable target)
        {
            target.GetComponentsInChildren<Collider>(candidateColliders);
            float nearest = float.PositiveInfinity;
            Vector3 playerPosition = transform.position;
            foreach (var candidate in candidateColliders)
            {
                if (candidate == null || !candidate.enabled || candidate.isTrigger) continue;
                Vector3 point = candidate.bounds.ClosestPoint(playerPosition);
                nearest = Mathf.Min(nearest, (point - playerPosition).sqrMagnitude);
            }
            return float.IsPositiveInfinity(nearest) ?
                (target.transform.position - playerPosition).sqrMagnitude : nearest;
        }
    }
}
