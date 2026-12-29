using System.Collections;
using Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class BatteryHud : MonoBehaviour
    {
        [SerializeField] Battery battery;
        [SerializeField] Image fill;
        Color normalColor;
        Coroutine refillFeedback;

        void OnEnable()
        {
            if (battery == null || battery.Config == null || fill == null) { Debug.LogError("BatteryHud requires a configured Battery and fill Image.", this); enabled = false; return; }
            normalColor = fill.color;
            battery.OnChanged += UpdateBar;
            battery.OnRefilled += ShowRefillFeedback;
            UpdateBar(battery.Current, battery.Max);
        }

        void OnDisable()
        {
            if (battery != null)
            {
                battery.OnChanged -= UpdateBar;
                battery.OnRefilled -= ShowRefillFeedback;
            }
            if (refillFeedback != null) StopCoroutine(refillFeedback);
            refillFeedback = null;
        }

        void Update()
        {
            if (battery == null || battery.Config == null || fill == null || refillFeedback != null) return;
            float ratio = battery.Max > 0f ? battery.Current / battery.Max : 0f;
            if (ratio > battery.Config.lowBatteryThreshold) return;
            float pulse = Mathf.PingPong(Time.unscaledTime * battery.Config.lowBatteryPulseSpeed, 0.35f);
            fill.color = Color.Lerp(normalColor, battery.Config.lowBatteryColor, pulse);
        }

        void UpdateBar(float current, float max)
        {
            fill.fillAmount = max > 0f ? current / max : 0f;
            if (refillFeedback == null && (max <= 0f || current / max > battery.Config.lowBatteryThreshold))
                fill.color = normalColor;
        }

        void ShowRefillFeedback()
        {
            if (refillFeedback != null) StopCoroutine(refillFeedback);
            refillFeedback = StartCoroutine(RefillFeedback());
        }

        IEnumerator RefillFeedback()
        {
            fill.color = battery.Config.refillFeedbackColor;
            yield return new WaitForSecondsRealtime(battery.Config.refillFeedbackSeconds);
            refillFeedback = null;
            UpdateBar(battery.Current, battery.Max);
        }
    }
}
