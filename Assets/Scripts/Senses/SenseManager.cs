using System.Collections;
using Game.Core;
using Game.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Senses
{
    public class SenseManager : MonoBehaviour
    {
        const string IntroDoneFlag = "intro.done";
        const string SightFlag = "sense.sight";
        const string ControlLock = "sense.sight";

        [SerializeField] PlayerController player;
        [SerializeField] Volume volume;
        [SerializeField, Min(0f)] float fadeSeconds = 3f;

        DepthOfField depthOfField;
        Vignette vignette;
        ColorAdjustments colorAdjustments;
        float clearAperture, clearVignette, clearExposure;
        Coroutine fade;
        Coroutine initialization;
        bool initialized;
        bool ownsControlLock;

        void OnEnable()
        {
            GameState.OnFlagSet += OnFlagSet;
            initialization = StartCoroutine(Initialize());
        }

        void OnDisable()
        {
            GameState.OnFlagSet -= OnFlagSet;
            if (initialization != null) StopCoroutine(initialization);
            if (fade != null) StopCoroutine(fade);
            initialization = null;
            fade = null;
            initialized = false;
            if (depthOfField != null && vignette != null && colorAdjustments != null) SetSight(1f);
            ReleaseControlLock();
        }

        IEnumerator Initialize()
        {
            if (player == null || volume == null || volume.profile == null)
            {
                Debug.LogError("SenseManager requires PlayerController and a Global Volume with a profile.", this);
                enabled = false;
                yield break;
            }

            if (!CacheProfile())
            {
                enabled = false;
                yield break;
            }

            player.AddLock(ControlLock);
            ownsControlLock = true;
            yield return null; // SaveCoordinator restores flags in Start.
            initialized = true;

            if (GameState.Has(SightFlag))
            {
                SetSight(1f);
                ReleaseControlLock();
            }
            else
            {
                if (SightFadeState.CanBegin(GameState.Has(IntroDoneFlag), false)) BeginFade();
            }
            initialization = null;
        }

        void OnFlagSet(string flag)
        {
            if (!initialized) return;
            if (flag == IntroDoneFlag && SightFadeState.CanBegin(true, GameState.Has(SightFlag))) BeginFade();
            else if (flag == SightFlag)
            {
                if (fade != null) StopCoroutine(fade);
                fade = null;
                SetSight(1f);
                ReleaseControlLock();
            }
        }

        void BeginFade()
        {
            if (fade != null) return;
            if (!CacheProfile())
            {
                return;
            }

            depthOfField.aperture.Override(1.4f);
            vignette.intensity.Override(0.85f);
            colorAdjustments.postExposure.Override(-3f);
            fade = StartCoroutine(FadeIn());
        }

        bool CacheProfile()
        {
            if (depthOfField != null) return true;
            if (!volume.profile.TryGet(out depthOfField) || !volume.profile.TryGet(out vignette) || !volume.profile.TryGet(out colorAdjustments))
            {
                Debug.LogError("Sight fade requires Depth of Field, Vignette, and Color Adjustments on the Volume.", this);
                return false;
            }

            clearAperture = depthOfField.aperture.value;
            clearVignette = vignette.intensity.value;
            clearExposure = colorAdjustments.postExposure.value;
            return true;
        }

        IEnumerator FadeIn()
        {
            float elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                SetSight(SightFadeState.Progress(elapsed, fadeSeconds));
                yield return null;
            }

            GameState.Set(SightFlag);
            ReleaseControlLock();
            fade = null;
        }

        void ReleaseControlLock()
        {
            if (!ownsControlLock) return;
            player?.RemoveLock(ControlLock);
            ownsControlLock = false;
        }

        void SetSight(float progress)
        {
            if (depthOfField == null && !CacheProfile()) return;

            depthOfField.aperture.Override(Mathf.Lerp(1.4f, clearAperture, progress));
            vignette.intensity.Override(Mathf.Lerp(0.85f, clearVignette, progress));
            colorAdjustments.postExposure.Override(Mathf.Lerp(-3f, clearExposure, progress));
        }
    }
}
