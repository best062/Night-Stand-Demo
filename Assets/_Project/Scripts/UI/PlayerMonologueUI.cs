using System.Collections;
using NightStand.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightStand.UI
{
    /// <summary>
    /// ระบบคำพูดพึมพำของตัวผู้เล่น (First-Person Guard Monologue Subtitle)
    /// แสดงประโยคที่ผู้เล่นพูดเมื่อกดตรวจป้ายทะเบียน สีรถ เบาะหลัง ท้ายรถ เอกสาร หรือวัตถุต่างๆ ในฉาก
    /// ใช้ Canvas แยกอิสระเพื่อไม่รบกวนประสิทธิภาพของ MainHUD_Canvas
    /// </summary>
    public class PlayerMonologueUI : MonoBehaviour
    {
        public static PlayerMonologueUI Instance { get; private set; }

        [Header("Optional Pre-built UI References")]
        [SerializeField] private CanvasGroup monologueCanvasGroup;
        [SerializeField] private RectTransform bannerRect;
        [SerializeField] private TMP_Text monologueText;
        [SerializeField] private AudioSource speechTickSource;
        [SerializeField] private AudioClip speechTickClip;

        private Coroutine displayCoroutine;

        /// <summary>
        /// เรียกให้ตัวผู้เล่นพูดประโยคสังเกตการณ์ขึ้นบนหน้าจอ (สร้าง UI อัตโนมัติหากยังไม่มีในฉาก)
        /// </summary>
        public static void Speak(string message, float duration = 4.2f)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsTitleActive)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
            {
                return;
            }

            EnsureInstance();
            if (Instance != null)
            {
                Instance.ShowMonologueInternal(message.Trim(), duration);
            }
        }

        private static void EnsureInstance()
        {
            if (Instance != null)
            {
                return;
            }

            Instance = FindFirstObjectByType<PlayerMonologueUI>();
            if (Instance != null)
            {
                return;
            }

            GameObject host = new GameObject("Runtime_PlayerMonologueUI");
            Instance = host.AddComponent<PlayerMonologueUI>();
            Instance.BuildRuntimeOverlay();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (monologueText == null || monologueCanvasGroup == null)
            {
                BuildRuntimeOverlay();
            }
            else
            {
                monologueCanvasGroup.alpha = 0f;
                monologueCanvasGroup.blocksRaycasts = false;
                monologueCanvasGroup.interactable = false;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (monologueCanvasGroup == null || monologueCanvasGroup.alpha <= 0.001f)
            {
                return;
            }

            if ((MainMenuUI.Instance != null && MainMenuUI.Instance.IsTitleActive) ||
                (GameManager.Instance != null && GameManager.Instance.IsGameOver))
            {
                HideImmediate();
                return;
            }

            // ขยับตำแหน่งขึ้นด้านบนชั่วคราวหากหน้าต่าง Dialogue เปิดอยู่ เพื่อไม่ให้ทับปุ่มตัวเลือกคำถาม
            if (bannerRect != null)
            {
                bool dlgOpen = DialogueUI.Instance != null && DialogueUI.Instance.IsOpen;
                Vector2 desiredPos = dlgOpen ? new Vector2(0f, 448f) : new Vector2(0f, 148f);
                bannerRect.anchoredPosition = Vector2.Lerp(bannerRect.anchoredPosition, desiredPos, 16f * Time.unscaledDeltaTime);
            }
        }

        public void HideImmediate()
        {
            if (displayCoroutine != null)
            {
                StopCoroutine(displayCoroutine);
                displayCoroutine = null;
            }

            if (monologueCanvasGroup != null)
            {
                monologueCanvasGroup.alpha = 0f;
            }
        }

        private void ShowMonologueInternal(string line, float duration)
        {
            if (monologueText == null || monologueCanvasGroup == null)
            {
                return;
            }

            monologueText.text = $"<color=#FFD166>You:</color>  <i>\"{line}\"</i>";

            if (speechTickSource != null && speechTickClip != null)
            {
                speechTickSource.pitch = Random.Range(0.94f, 1.06f);
                speechTickSource.PlayOneShot(speechTickClip, 0.28f);
            }

            if (displayCoroutine != null)
            {
                StopCoroutine(displayCoroutine);
            }

            displayCoroutine = StartCoroutine(DisplayRoutine(Mathf.Max(1.8f, duration)));
        }

        private IEnumerator DisplayRoutine(float holdSeconds)
        {
            const float fadeIn = 0.12f;
            const float fadeOut = 0.35f;

            float t = 0f;
            float startAlpha = monologueCanvasGroup.alpha;
            while (t < fadeIn)
            {
                t += Time.unscaledDeltaTime;
                monologueCanvasGroup.alpha = Mathf.Lerp(startAlpha, 1f, Mathf.Clamp01(t / fadeIn));
                yield return null;
            }

            monologueCanvasGroup.alpha = 1f;

            float hold = 0f;
            while (hold < holdSeconds)
            {
                hold += Time.unscaledDeltaTime;
                yield return null;
            }

            t = 0f;
            while (t < fadeOut)
            {
                t += Time.unscaledDeltaTime;
                monologueCanvasGroup.alpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01(t / fadeOut));
                yield return null;
            }

            monologueCanvasGroup.alpha = 0f;
            displayCoroutine = null;
        }

        private void BuildRuntimeOverlay()
        {
            Canvas ownCanvas = GetComponent<Canvas>();
            if (ownCanvas == null)
            {
                ownCanvas = gameObject.AddComponent<Canvas>();
                ownCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                ownCanvas.sortingOrder = 910;

                CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }

            GameObject barObj = new GameObject("MonologueSubtitleBox");
            barObj.transform.SetParent(transform, false);
            Image bg = barObj.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.045f, 0.075f, 0.86f);
            bg.raycastTarget = false;

            bannerRect = bg.rectTransform;
            bannerRect.anchorMin = new Vector2(0.5f, 0f);
            bannerRect.anchorMax = new Vector2(0.5f, 0f);
            bannerRect.pivot = new Vector2(0.5f, 0f);
            bannerRect.anchoredPosition = new Vector2(0f, 148f);
            bannerRect.sizeDelta = new Vector2(880f, 54f);

            GameObject leftTrim = new GameObject("AccentBar");
            leftTrim.transform.SetParent(barObj.transform, false);
            Image trimImg = leftTrim.AddComponent<Image>();
            trimImg.color = new Color(1f, 0.82f, 0.30f, 0.95f);
            trimImg.raycastTarget = false;
            RectTransform trimRT = trimImg.rectTransform;
            trimRT.anchorMin = new Vector2(0f, 0f);
            trimRT.anchorMax = new Vector2(0f, 1f);
            trimRT.pivot = new Vector2(0f, 0.5f);
            trimRT.anchoredPosition = Vector2.zero;
            trimRT.sizeDelta = new Vector2(4f, 0f);

            monologueCanvasGroup = barObj.AddComponent<CanvasGroup>();
            monologueCanvasGroup.alpha = 0f;
            monologueCanvasGroup.blocksRaycasts = false;
            monologueCanvasGroup.interactable = false;

            GameObject txtObj = new GameObject("SubtitleText");
            txtObj.transform.SetParent(barObj.transform, false);
            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = string.Empty;
            tmp.fontSize = 18.5f;
            tmp.color = new Color(0.95f, 0.96f, 0.98f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 14f;
            tmp.fontSizeMax = 19f;
            tmp.raycastTarget = false;

            RectTransform txtRT = tmp.rectTransform;
            txtRT.anchorMin = Vector2.zero;
            txtRT.anchorMax = Vector2.one;
            txtRT.offsetMin = new Vector2(18f, 6f);
            txtRT.offsetMax = new Vector2(-18f, -6f);

            monologueText = tmp;

            if (speechTickSource == null)
            {
                speechTickSource = gameObject.AddComponent<AudioSource>();
                speechTickSource.playOnAwake = false;
                speechTickSource.spatialBlend = 0f;
                speechTickSource.volume = 0.25f;
                GameSettingsManager.Instance?.RegisterSfxSource(speechTickSource);
            }
        }
    }
}
