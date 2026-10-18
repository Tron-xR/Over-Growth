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
        CarryableItem heldItem;
        GripBlock grippedBlock;
        GUIStyle promptStyle;

        void Awake()
        {
            player = GetComponent<PlayerController>();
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
            interact.action.performed += OnInteract;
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
                interact.action.performed -= OnInteract;
                interact.action.Disable();
            }
            nearby.Clear();
            if (grippedBlock != null) grippedBlock.ReleaseGrip();
            grippedBlock = null;
            if (throwAction != null && throwAction.action != null)
            {
                throwAction.action.performed -= OnThrow;
                throwAction.action.Disable();
            }
        }

        void Update()
        {
            if (state.State == ObjectInteractionState.Gripping && (grippedBlock == null || !grippedBlock.IsGripping))
                state.Release(ObjectInteractionState.Gripping);
        }

        void OnGUI()
        {
            string prompt = state.State switch
            {
                ObjectInteractionState.Carrying => "E: drop    F: throw",
                ObjectInteractionState.Gripping => "E: release",
                _ => FindClosest()?.prompt
            };
            if (!string.IsNullOrEmpty(prompt))
                GUI.Label(new Rect(Screen.width * 0.2f, Screen.height - 90f, Screen.width * 0.6f, 48f), prompt, promptStyle);
            if (DevDebugEnabled) GUI.Label(new Rect(16f, 16f, 260f, 48f), state.State.ToString(), promptStyle);
        }

        bool DevDebugEnabled
        {
            get
            {
                if (grippedBlock != null && grippedBlock.DevDebug) return true;
                foreach (var target in nearby)
                    if (target is GripBlock block && block.DevDebug) return true;
                return false;
            }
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

        void OnInteract(InputAction.CallbackContext _)
        {
            if (!player.ControlEnabled) return;
            if (state.State == ObjectInteractionState.Carrying) { ReleaseHeldItem(false); return; }
            if (state.State == ObjectInteractionState.Gripping)
            {
                if (grippedBlock != null && !grippedBlock.ReleaseGrip()) return;
                state.Release(ObjectInteractionState.Gripping);
                grippedBlock = null;
                return;
            }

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
            if (closest is GripBlock block)
            {
                if (block.TryBeginGrip(player) && state.TryStart(ObjectInteractionState.Gripping)) grippedBlock = block;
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
                if (target is GripBlock block && !block.CanGrip(player)) continue;
                float distance = DistanceToCandidateBounds(target);
                int priority = target is GripBlock ? 0 : target is CarryableItem ? 1 : 2;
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
