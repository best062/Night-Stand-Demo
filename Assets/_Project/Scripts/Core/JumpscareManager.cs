using System.Collections;
using NightStand.Player;
using UnityEngine;
using UnityEngine.UI;

namespace NightStand.Core
{
    /// <summary>
    /// จัดการ Light Horror / Jumpscare Trigger (เสียงตกใจ + กล้องสั่น + Flash UI ชั่วคราว)
    /// </summary>
    public class JumpscareManager : MonoBehaviour
    {
        public static JumpscareManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private CameraShake cameraShake;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private CanvasGroup horrorFlashCanvasGroup;

        [Header("Default Jumpscare Settings (Subtle Atmospheric Tension)")]
        [SerializeField] private AudioClip defaultScareClip;
        [SerializeField] private float defaultShakeDuration = 0.24f;
        [SerializeField] private float defaultShakeIntensity = 0.035f;
        [SerializeField] private float flashFadeDuration = 0.26f;
        [SerializeField, Range(0.05f, 0.6f)] private float maxFlashAlpha = 0.16f;
        [SerializeField, Range(0.1f, 1f)] private float scareVolumeScale = 0.52f;

        private Coroutine flashCoroutine;
        private Image flashImage;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (cameraShake == null)
            {
                cameraShake = FindFirstObjectByType<CameraShake>();
            }

            if (horrorFlashCanvasGroup != null)
            {
                flashImage = horrorFlashCanvasGroup.GetComponent<Image>();
                horrorFlashCanvasGroup.alpha = 0f;
                horrorFlashCanvasGroup.blocksRaycasts = false;
                if (flashImage != null) flashImage.enabled = false;
            }
        }

        public void TriggerJumpscare(AudioClip customClip = null, float? shakeDuration = null, float? shakeIntensity = null)
        {
            AudioClip clipToPlay = customClip != null ? customClip : defaultScareClip;
            if (audioSource != null && clipToPlay != null)
            {
                audioSource.PlayOneShot(clipToPlay, scareVolumeScale);
            }

            if (cameraShake != null)
            {
                cameraShake.Shake(
                    shakeDuration ?? defaultShakeDuration,
                    shakeIntensity ?? defaultShakeIntensity
                );
            }

            if (horrorFlashCanvasGroup != null)
            {
                if (flashCoroutine != null)
                {
                    StopCoroutine(flashCoroutine);
                }

                flashCoroutine = StartCoroutine(FlashVignetteRoutine());
            }
        }

        private IEnumerator FlashVignetteRoutine()
        {
            if (flashImage != null) flashImage.enabled = true;
            horrorFlashCanvasGroup.alpha = maxFlashAlpha;
            float elapsed = 0f;

            while (elapsed < flashFadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                horrorFlashCanvasGroup.alpha = Mathf.Lerp(maxFlashAlpha, 0f, Mathf.Clamp01(elapsed / flashFadeDuration));
                yield return null;
            }

            horrorFlashCanvasGroup.alpha = 0f;
            if (flashImage != null) flashImage.enabled = false;
            flashCoroutine = null;
        }
    }
}
