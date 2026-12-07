using System.Collections;
using NightStand.Core;
using NightStand.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NightStand.UI
{
    /// <summary>
    /// หน้าจอเริ่มเกม (Title Screen) แบบ Live 3D Background ส่องด่านตรวจยามค่ำคืน
    /// รองรับปุ่ม Start Night Shift (ตัดจอดำเข้าสู่ตัวผู้เล่นเวลา 17:30 น.), How to Play Manual, Settings และ Quit Game
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class MainMenuUI : MonoBehaviour
    {
        public static MainMenuUI Instance { get; private set; }

        [Header("UI Panels")]
        [SerializeField] private GameObject titleScreenRoot;
        [SerializeField] private GameObject leftMenuColumn;
        [SerializeField] private GameObject manualPanelRoot;
        [SerializeField] private GameObject[] gameplayHudObjects;

        [Header("Buttons")]
        [SerializeField] private Button startShiftButton;
        [SerializeField] private Button howToPlayButton;
        [SerializeField] private Button closeManualButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [Header("Cameras & Scene Dependencies")]
        [SerializeField] private Camera titleCamera;
        [SerializeField] private Camera playerMainCamera;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private TimeWaveManager timeWaveManager;
        [SerializeField] private AIPartnerManager aiPartnerManager;
        [SerializeField] private SettingsMenuUI settingsMenuUI;

        [Header("Audio")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField] private AudioClip startShiftClip;

        public bool IsTitleActive { get; private set; }

        private Vector3 titleCamBasePos;
        private Quaternion titleCamBaseRot;
        private bool isTransitioningToShift;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            IsTitleActive = !TimeWaveManager.SkipTitleScreenOnce;

            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
            if (timeWaveManager == null) timeWaveManager = FindFirstObjectByType<TimeWaveManager>();
            if (aiPartnerManager == null) aiPartnerManager = FindFirstObjectByType<AIPartnerManager>();
            if (settingsMenuUI == null) settingsMenuUI = FindFirstObjectByType<SettingsMenuUI>();

            if (playerMainCamera == null && playerController != null && playerController.PlayerCamera != null)
            {
                playerMainCamera = playerController.PlayerCamera.GetComponent<Camera>();
            }

            if (titleCamera != null)
            {
                titleCamBasePos = titleCamera.transform.position;
                titleCamBaseRot = titleCamera.transform.rotation;
            }

            if (startShiftButton != null) startShiftButton.onClick.AddListener(OnStartShiftClicked);
            if (howToPlayButton != null) howToPlayButton.onClick.AddListener(ToggleManualPanel);
            if (closeManualButton != null) closeManualButton.onClick.AddListener(CloseManualPanel);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (quitButton != null)
            {
                quitButton.onClick.AddListener(OnQuitClicked);
                if (GameSettingsManager.IsWebGL)
                {
                    quitButton.gameObject.SetActive(false);
                }
            }

            ConfigureResponsiveCanvasLayout();
        }

        private void ConfigureResponsiveCanvasLayout()
        {
            CanvasScaler scaler = GetComponentInParent<CanvasScaler>();
            if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
            {
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }

            if (leftMenuColumn != null)
            {
                RectTransform colRT = leftMenuColumn.GetComponent<RectTransform>();
                if (colRT != null)
                {
                    colRT.anchorMin = new Vector2(0f, 0f);
                    colRT.anchorMax = new Vector2(0f, 1f);
                    colRT.pivot = new Vector2(0f, 0.5f);
                    colRT.anchoredPosition = Vector2.zero;
                    colRT.sizeDelta = new Vector2(570f, 0f);

                    Transform accent = colRT.Find("SidebarRightAccent");
                    if (accent != null)
                    {
                        RectTransform accRT = accent.GetComponent<RectTransform>();
                        if (accRT != null)
                        {
                            accRT.anchorMin = new Vector2(1f, 0f);
                            accRT.anchorMax = new Vector2(1f, 1f);
                            accRT.pivot = new Vector2(0.5f, 0.5f);
                            accRT.anchoredPosition = new Vector2(-2f, 0f);
                            accRT.sizeDelta = new Vector2(4f, 0f);
                        }
                    }
                }
            }
        }

        private void Start()
        {
            if (manualPanelRoot != null)
            {
                manualPanelRoot.SetActive(false);
            }

            if (TimeWaveManager.SkipTitleScreenOnce)
            {
                TimeWaveManager.SkipTitleScreenOnce = false;
                EnterGameplayImmediate();
            }
            else
            {
                EnterTitleScreenState();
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
            if (!IsTitleActive || isTransitioningToShift)
            {
                return;
            }

            // บังคับปลดล็อกและแสดงเคอร์เซอร์เมาส์ตลอดเวลาที่อยู่หน้าเริ่มเกม (กันลำดับ Start() หรือการคลิกโฟกัสหน้าต่าง Game View ซ่อนเมาส์)
            if (playerController != null && playerController.IsGameplayInputEnabled)
            {
                playerController.SetGameplayInputEnabled(false);
            }
            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            // ซ่อนเมนูซ้ายชั่วคราวเมื่อหน้าต่าง Settings เปิดอยู่ เพื่อไม่ให้ซ้อนทับกัน
            bool settingsOpen = settingsMenuUI != null && settingsMenuUI.IsOpen;
            if (leftMenuColumn != null && leftMenuColumn.activeSelf == settingsOpen)
            {
                leftMenuColumn.SetActive(!settingsOpen);
            }

            // กด ESC เพื่อปิดคู่มือ How to Play หากเปิดอยู่
            if (!settingsOpen && manualPanelRoot != null && manualPanelRoot.activeSelf &&
                Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseManualPanel();
            }

            // เคลื่อนกล้อง Title แบบช้าๆ นุ่มนวลสร้างบรรยากาศเหมือนกล้องภาพยนตร์สด
            if (titleCamera != null)
            {
                float t = Time.unscaledTime;
                Vector3 swayOffset = new Vector3(Mathf.Sin(t * 0.28f) * 0.38f, Mathf.Sin(t * 0.42f) * 0.10f, 0f);
                Quaternion swayRot = Quaternion.Euler(Mathf.Sin(t * 0.35f) * 1.1f, Mathf.Cos(t * 0.24f) * 2.2f, 0f);
                titleCamera.transform.position = titleCamBasePos + swayOffset;
                titleCamera.transform.rotation = titleCamBaseRot * swayRot;
            }
        }

        private void EnterTitleScreenState()
        {
            IsTitleActive = true;
            Time.timeScale = 1f;

            if (titleScreenRoot != null) titleScreenRoot.SetActive(true);
            if (leftMenuColumn != null) leftMenuColumn.SetActive(true);
            if (manualPanelRoot != null) manualPanelRoot.SetActive(false);

            SetGameplayHudVisible(false);
            FindFirstObjectByType<AIPartnerUI>()?.HideBannerImmediate();

            if (playerMainCamera != null) playerMainCamera.enabled = false;
            if (titleCamera != null)
            {
                titleCamera.gameObject.SetActive(true);
                titleCamera.enabled = true;
            }

            if (timeWaveManager != null)
            {
                timeWaveManager.PauseTime();
            }

            if (playerController != null)
            {
                playerController.SetGameplayInputEnabled(false);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && IsTitleActive && !isTransitioningToShift)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void EnterGameplayImmediate()
        {
            IsTitleActive = false;
            if (titleScreenRoot != null) titleScreenRoot.SetActive(false);
            if (titleCamera != null)
            {
                titleCamera.enabled = false;
                titleCamera.gameObject.SetActive(false);
            }
            if (playerMainCamera != null) playerMainCamera.enabled = true;

            SetGameplayHudVisible(true);

            if (timeWaveManager != null)
            {
                timeWaveManager.EnterPreShiftState();
            }

            if (aiPartnerManager != null)
            {
                aiPartnerManager.NotifyEnteredPreShiftFromMenu();
            }

            if (playerController != null)
            {
                playerController.SetGameplayInputEnabled(true);
            }
        }

        private void OnStartShiftClicked()
        {
            if (isTransitioningToShift)
            {
                return;
            }

            GameSettingsManager.Instance?.EnsureBgmPlayingAfterUserGesture();
            PlayClip(startShiftClip != null ? startShiftClip : buttonClickClip);
            StartCoroutine(TransitionToShiftRoutine());
        }

        private IEnumerator TransitionToShiftRoutine()
        {
            isTransitioningToShift = true;
            if (manualPanelRoot != null) manualPanelRoot.SetActive(false);

            if (ScreenFaderUI.Instance != null)
            {
                yield return ScreenFaderUI.Instance.FadeOut(0.45f);
            }

            IsTitleActive = false;
            if (titleScreenRoot != null) titleScreenRoot.SetActive(false);

            if (titleCamera != null)
            {
                titleCamera.enabled = false;
                titleCamera.gameObject.SetActive(false);
            }

            if (playerMainCamera != null)
            {
                playerMainCamera.enabled = true;
            }

            SetGameplayHudVisible(true);

            if (timeWaveManager != null)
            {
                timeWaveManager.EnterPreShiftState();
            }

            if (aiPartnerManager != null)
            {
                aiPartnerManager.NotifyEnteredPreShiftFromMenu();
            }

            if (playerController != null)
            {
                playerController.SetGameplayInputEnabled(true);
            }

            if (ScreenFaderUI.Instance != null)
            {
                yield return ScreenFaderUI.Instance.FadeIn(0.55f);
            }

            isTransitioningToShift = false;
        }

        private void ToggleManualPanel()
        {
            PlayClip(buttonClickClip);
            if (manualPanelRoot != null)
            {
                manualPanelRoot.SetActive(!manualPanelRoot.activeSelf);
            }
        }

        private void CloseManualPanel()
        {
            PlayClip(buttonClickClip);
            if (manualPanelRoot != null)
            {
                manualPanelRoot.SetActive(false);
            }
        }

        private void OnSettingsClicked()
        {
            PlayClip(buttonClickClip);
            if (manualPanelRoot != null)
            {
                manualPanelRoot.SetActive(false);
            }

            if (settingsMenuUI != null)
            {
                settingsMenuUI.OpenSettings();
            }
        }

        private void OnQuitClicked()
        {
            PlayClip(buttonClickClip);
            if (GameSettingsManager.Instance != null)
            {
                GameSettingsManager.Instance.SafeSavePrefs();
            }
            else
            {
                PlayerPrefs.Save();
            }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#elif !UNITY_WEBGL
            Application.Quit();
#endif
        }

        private void SetGameplayHudVisible(bool visible)
        {
            if (gameplayHudObjects == null)
            {
                return;
            }

            for (int i = 0; i < gameplayHudObjects.Length; i++)
            {
                if (gameplayHudObjects[i] != null)
                {
                    gameplayHudObjects[i].SetActive(visible);
                }
            }
        }

        private void PlayClip(AudioClip clip)
        {
            if (uiAudioSource != null && clip != null)
            {
                uiAudioSource.PlayOneShot(clip, 0.7f);
            }
        }
    }
}
