using System.Collections;
using Game.Dialogue;
using UnityEngine;
using Game.Core;

namespace Game.Puzzle
{
    /// Opens on interaction when all required flags are set.
    public class PuzzleGate : MonoBehaviour
    {
        [SerializeField] string[] requiredFlags = { "item.mobility_device", "item.access_card" };
        [SerializeField] string flagOnOpen = "door.room_exit";
        [SerializeField] GameObject closedVisual;
        [SerializeField] Collider blocker;
        [SerializeField] DialogueRunner dialogueRunner;
        [SerializeField, TextArea] string lockedThought = "I need a way to move... and a way out";
        [Tooltip("Seconds the closed visual takes to sink when opened. 0 = hide at once.")]
        [SerializeField, Min(0f)] float openSeconds;
        [SerializeField, Min(0f)] float openDrop = 3f;

        const string LockedThoughtId = "thought.room_exit_need_items";
        Coroutine thoughtRoutine;
        DialogueLine thoughtLine;
        public bool IsOpen { get; private set; }

        IEnumerator Start()
        {
            yield return null; // SaveCoordinator restores the saved door flag in Start.
            if (!string.IsNullOrEmpty(flagOnOpen) && GameState.Has(flagOnOpen)) ApplyOpen(0f);
        }

        void OnDisable()
        {
            if (thoughtRoutine != null) StopCoroutine(thoughtRoutine);
            thoughtRoutine = null;
            ClearThought();
        }

        public void Interact()
        {
            if (IsOpen) return;
            if (string.IsNullOrWhiteSpace(flagOnOpen))
            {
                Debug.LogError("PuzzleGate requires a flag to persist its open state.", this);
                return;
            }

            if (!PuzzleGateLogic.RequirementsMet(requiredFlags, GameState.Has))
            {
                if (thoughtRoutine != null) return;
                if (dialogueRunner == null || !dialogueRunner.HasLineListener)
                {
                    Debug.LogError("PuzzleGate requires an active DialogueRunner listener to show its locked thought.", this);
                    return;
                }

                thoughtRoutine = StartCoroutine(ShowLockedThought());
                return;
            }

            ApplyOpen(openSeconds);
            GameState.Set(flagOnOpen);
        }

        IEnumerator ShowLockedThought()
        {
            thoughtLine = ScriptableObject.CreateInstance<DialogueLine>();
            thoughtLine.id = LockedThoughtId;
            thoughtLine.text = lockedThought;
            try
            {
                yield return dialogueRunner.Play(new DialogueSequence(new[] { thoughtLine }));
            }
            finally
            {
                ClearThought();
                thoughtRoutine = null;
            }
        }

        void ClearThought()
        {
            if (thoughtLine != null) Destroy(thoughtLine);
            thoughtLine = null;
        }

        void ApplyOpen(float seconds)
        {
            if (IsOpen) return;
            IsOpen = true;
            if (blocker) blocker.enabled = false;
            if (!closedVisual) return;
            if (seconds > 0f && isActiveAndEnabled) StartCoroutine(SinkVisual(seconds));
            else closedVisual.SetActive(false);
        }

        IEnumerator SinkVisual(float seconds)
        {
            Vector3 start = closedVisual.transform.position;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                closedVisual.transform.position = start + Vector3.down * (openDrop * Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            closedVisual.SetActive(false);
        }
    }
}
