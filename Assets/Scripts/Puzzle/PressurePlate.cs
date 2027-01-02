using System.Collections;
using Game.Core;
using UnityEngine;
using UnityEngine.Events;

namespace Game.Puzzle
{
    /// Latches a GameState flag the first time a pushable block rests on it.
    [RequireComponent(typeof(Collider))]
    public class PressurePlate : MonoBehaviour
    {
        [SerializeField] string flag;
        [SerializeField] Transform plate;
        [SerializeField, Min(0f)] float pressDepth = 0.05f;
        [SerializeField] GameObject pressedGlow;
        [SerializeField] UnityEvent onPressed;

        public bool IsPressed { get; private set; }

        IEnumerator Start()
        {
            yield return null; // SaveCoordinator restores flags in Start.
            if (string.IsNullOrWhiteSpace(flag)) Debug.LogError("PressurePlate requires a GameState flag.", this);
            else if (GameState.Has(flag)) ShowPressed();
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.isTrigger) return; // A block's interaction radius reaches far beyond the block.
            if (IsPressed || string.IsNullOrWhiteSpace(flag) || other.GetComponentInParent<Pushable>() == null) return;
            ShowPressed();
            GameState.Set(flag);
            onPressed?.Invoke();
        }

        void ShowPressed()
        {
            if (IsPressed) return;
            IsPressed = true;
            if (plate != null) plate.position += Vector3.down * pressDepth;
            if (pressedGlow != null) pressedGlow.SetActive(true);
        }
    }
}
