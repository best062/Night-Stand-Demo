using System;
using NightStand.Core;
using NightStand.Equipment;
using NightStand.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NightStand.UI
{
    /// <summary>
    /// หน้าต่าง Pause & Settings Menu (กด ESC หรือ P เพื่อเปิด/ปิด)
    /// รองรับการปรับเสียง (Master / BGM / SFX), ความไวเมาส์, Invert Y, FOV, Camera Shake, ความสว่างฉาก, Fullscreen และ VSync
    /// </summary>
    public class SettingsMenuUI : MonoBehaviour
    {
        public static SettingsMenuUI Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Transform settingsRowsContainer;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button resetDefaultsButton;
        [SerializeField] private Button restartShiftButton;
        [SerializeField] private Button quitGameButton;

        [Header("Dependencies (Auto-find if empty)")]
        [SerializeField] private GameSettingsManager settingsManager;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private ItemInspectorController itemInspector;
        [SerializeField] private AdminPanelUI adminPanelUI;

        [Header("Optional UI Audio")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip uiClickClip;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        private Slider masterSlider;
        private TMP_Text masterValueText;

        private Slider bgmSlider;
        private TMP_Text bgmValueText;

        private Slider sfxSlider;
        private TMP_Text sfxValueText;

        private Slider sensitivitySlider;
        private TMP_Text sensitivityValueText;

        private Slider fovSlider;
        private TMP_Text fovValueText;

        private Slider brightnessSlider;
        private TMP_Text brightnessValueText;

        private TMP_Text invertYBtnText;
        private Image invertYBtnBg;

        private TMP_Text camShakeBtnText;
        private Image camShakeBtnBg;

        private TMP_Text fullscreenBtnText;
        private Image fullscreenBtnBg;

        private TMP_Text vsyncBtnText;
        private Image vsyncBtnBg;

        private bool isUpdatingControls;
        private bool wasOtherModalOpenLastFrame;

        private static readonly Color ActiveToggleColor = new Color(0.16f, 0.52f, 0.34f, 1f);
        private static readonly Color InactiveToggleColor = new Color(0.22f, 0.25f, 0.31f, 1f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            if (settingsManager == null) settingsManager = FindFirstObjectByType<GameSettingsManager>();
            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
            if (itemInspector == null) itemInspector = FindFirstObjectByType<ItemInspectorController>();
            if (adminPanelUI == null) adminPanelUI = FindFirstObjectByType<AdminPanelUI>();

            if (resumeButton != null) resumeButton.onClick.AddListener(CloseSettings);
            if (resetDefaultsButton != null) resetDefaultsButton.onClick.AddListener(OnResetDefaultsClicked);
            if (restartShiftButton != null) restartShiftButton.onClick.AddListener(OnRestartShiftClicked);
            if (quitGameButton != null) quitGameButton.onClick.AddListener(OnQuitGameClicked);

            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void Start()
        {
            if (settingsManager == null)
            {
                settingsManager = GameSettingsManager.Instance ?? FindFirstObjectByType<GameSettingsManager>();
            }

            BuildSettingsRows();
            RefreshUIFromSettings();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameEnded += HandleGameEnded;
            }
        }

        private void OnDisable()
        {
            if (Time.timeScale == 0f)
            {
                Time.timeScale = 1f;
            }
        }

        private void OnDestroy()
        {
            if (Time.timeScale == 0f)
            {
                Time.timeScale = 1f;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameEnded -= HandleGameEnded;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (Keyboard.current == null)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
            {
                return;
            }

            bool pressedEsc = Keyboard.current.escapeKey.wasPressedThisFrame;
            bool pressedP = Keyboard.current.pKey.wasPressedThisFrame;

            if (IsOpen)
            {
                if (pressedEsc || pressedP)
                {
                    CloseSettings();
                }
                return;
            }

            bool otherModalOpenNow = IsAnyOtherModalOpen();
            if ((pressedEsc && !otherModalOpenNow && !wasOtherModalOpenLastFrame) ||
                (pressedP && !otherModalOpenNow))
            {
                OpenSettings();
            }
        }

        private void LateUpdate()
        {
            wasOtherModalOpenLastFrame = IsAnyOtherModalOpen();
        }

        public void OpenSettings()
        {
            if (panelRoot == null || (GameManager.Instance != null && GameManager.Instance.IsGameOver))
            {
                return;
            }

            bool onTitleScreen = MainMenuUI.Instance != null && MainMenuUI.Instance.IsTitleActive;
            if (resumeButton != null)
            {
                TMP_Text btnLbl = resumeButton.GetComponentInChildren<TMP_Text>();
                if (btnLbl != null)
                {
                    btnLbl.text = onTitleScreen ? "Back to Title" : "Resume Shift";
                }
            }
            if (restartShiftButton != null)
            {
                restartShiftButton.interactable = !onTitleScreen;
            }

            RefreshUIFromSettings();
            panelRoot.SetActive(true);
            Time.timeScale = onTitleScreen ? 1f : 0f;

            if (playerController != null)
            {
                playerController.SetGameplayInputEnabled(false);
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            PlayClickSound();
        }

        public void CloseSettings()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }

            Time.timeScale = 1f;
            PlayerPrefs.Save();

            bool onTitleScreen = MainMenuUI.Instance != null && MainMenuUI.Instance.IsTitleActive;
            if (onTitleScreen)
            {
                if (playerController != null)
                {
                    playerController.SetGameplayInputEnabled(false);
                }
                else
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }
            else if (!IsAnyOtherModalOpen())
            {
                if (playerController != null)
                {
                    playerController.SetGameplayInputEnabled(true);
                }
                else
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }

            PlayClickSound();
        }

        private bool IsAnyOtherModalOpen()
        {
            if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsTitleActive) return true;
            if (DocumentViewerUI.Instance != null && DocumentViewerUI.Instance.IsOpen) return true;
            if (DialogueUI.Instance != null && DialogueUI.Instance.IsOpen) return true;
            if (SafeKeypadUI.Instance != null && SafeKeypadUI.Instance.IsOpen) return true;
            if (itemInspector != null && itemInspector.Is360Inspecting) return true;
            if (adminPanelUI != null && adminPanelUI.IsOpen) return true;
            return false;
        }

        private void HandleGameEnded(Data.GameEndResult result)
        {
            if (IsOpen)
            {
                if (panelRoot != null) panelRoot.SetActive(false);
                Time.timeScale = 1f;
            }
        }

        private void OnResetDefaultsClicked()
        {
            if (settingsManager != null)
            {
                settingsManager.ResetToDefaults();
                RefreshUIFromSettings();
            }
            PlayClickSound();
        }

        private void OnRestartShiftClicked()
        {
            Time.timeScale = 1f;
            TimeWaveManager.SkipTitleScreenOnce = true;
            PlayerPrefs.Save();
            Scene active = SceneManager.GetActiveScene();
            SceneManager.LoadScene(active.buildIndex);
        }

        private void OnQuitGameClicked()
        {
            Time.timeScale = 1f;
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void PlayClickSound()
        {
            if (uiAudioSource != null && uiClickClip != null)
            {
                uiAudioSource.PlayOneShot(uiClickClip, 0.55f);
            }
        }

        public void RefreshUIFromSettings()
        {
            if (settingsManager == null)
            {
                return;
            }

            isUpdatingControls = true;

            if (masterSlider != null) masterSlider.value = settingsManager.MasterVolume;
            if (masterValueText != null) masterValueText.text = $"{Mathf.RoundToInt(settingsManager.MasterVolume * 100f)}%";

            if (bgmSlider != null) bgmSlider.value = settingsManager.BgmVolume;
            if (bgmValueText != null) bgmValueText.text = $"{Mathf.RoundToInt(settingsManager.BgmVolume * 100f)}%";

            if (sfxSlider != null) sfxSlider.value = settingsManager.SfxVolume;
            if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(settingsManager.SfxVolume * 100f)}%";

            if (sensitivitySlider != null) sensitivitySlider.value = settingsManager.MouseSensitivityScale;
            if (sensitivityValueText != null) sensitivityValueText.text = $"{Mathf.RoundToInt(settingsManager.MouseSensitivityScale * 100f)}%";

            if (fovSlider != null) fovSlider.value = settingsManager.FieldOfView;
            if (fovValueText != null) fovValueText.text = $"{Mathf.RoundToInt(settingsManager.FieldOfView)} deg";

            if (brightnessSlider != null) brightnessSlider.value = settingsManager.Brightness;
            if (brightnessValueText != null) brightnessValueText.text = $"{Mathf.RoundToInt(settingsManager.Brightness * 100f)}%";

            UpdateToggleVisual(invertYBtnText, invertYBtnBg, settingsManager.InvertMouseY, "INVERTED", "NORMAL");
            UpdateToggleVisual(camShakeBtnText, camShakeBtnBg, settingsManager.CameraShakeEnabled, "ON", "OFF");
            UpdateToggleVisual(fullscreenBtnText, fullscreenBtnBg, settingsManager.IsFullscreen, "FULLSCREEN", "WINDOWED");
            UpdateToggleVisual(vsyncBtnText, vsyncBtnBg, settingsManager.IsVSyncEnabled, "ON", "OFF");

            isUpdatingControls = false;
        }

        private static void UpdateToggleVisual(TMP_Text txt, Image bg, bool active, string onLabel, string offLabel)
        {
            if (txt != null) txt.text = active ? onLabel : offLabel;
            if (bg != null) bg.color = active ? ActiveToggleColor : InactiveToggleColor;
        }

        // =====================================================================
        // Procedural Clean UI Row Builder
        // =====================================================================
        private void BuildSettingsRows()
        {
            if (settingsRowsContainer == null)
            {
                return;
            }

            foreach (Transform child in settingsRowsContainer)
            {
                Destroy(child.gameObject);
            }

            // --- AUDIO SECTION ---
            CreateSectionHeader("AUDIO SETTINGS");
            CreateSliderRow("Master Volume", 0f, 1f, out masterSlider, out masterValueText, val =>
            {
                if (isUpdatingControls || settingsManager == null) return;
                settingsManager.SetMasterVolume(val);
                masterValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            });

            CreateSliderRow("Night Ambience / BGM", 0f, 1f, out bgmSlider, out bgmValueText, val =>
            {
                if (isUpdatingControls || settingsManager == null) return;
                settingsManager.SetBgmVolume(val);
                bgmValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            });

            CreateSliderRow("Sound Effects (SFX)", 0f, 1f, out sfxSlider, out sfxValueText, val =>
            {
                if (isUpdatingControls || settingsManager == null) return;
                settingsManager.SetSfxVolume(val);
                sfxValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            });

            // --- CONTROLS & CAMERA SECTION ---
            CreateSectionHeader("CONTROLS & CAMERA");
            CreateSliderRow("Mouse Sensitivity", 0.2f, 3.0f, out sensitivitySlider, out sensitivityValueText, val =>
            {
                if (isUpdatingControls || settingsManager == null) return;
                settingsManager.SetMouseSensitivityScale(val);
                sensitivityValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            });

            CreateSliderRow("Field of View (FOV)", 55f, 95f, out fovSlider, out fovValueText, val =>
            {
                if (isUpdatingControls || settingsManager == null) return;
                settingsManager.SetFieldOfView(val);
                fovValueText.text = $"{Mathf.RoundToInt(val)} deg";
            });

            CreateDualToggleRow(
                "Mouse Y-Axis", out invertYBtnText, out invertYBtnBg, () =>
                {
                    if (settingsManager == null) return;
                    settingsManager.SetInvertMouseY(!settingsManager.InvertMouseY);
                    RefreshUIFromSettings();
                    PlayClickSound();
                },
                "Camera Shake", out camShakeBtnText, out camShakeBtnBg, () =>
                {
                    if (settingsManager == null) return;
                    settingsManager.SetCameraShakeEnabled(!settingsManager.CameraShakeEnabled);
                    RefreshUIFromSettings();
                    PlayClickSound();
                }
            );

            // --- DISPLAY SECTION ---
            CreateSectionHeader("DISPLAY & GRAPHICS");
            CreateSliderRow("Night Scene Brightness", 0.5f, 2.0f, out brightnessSlider, out brightnessValueText, val =>
            {
                if (isUpdatingControls || settingsManager == null) return;
                settingsManager.SetBrightness(val);
                brightnessValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            });

            CreateDualToggleRow(
                "Window Mode", out fullscreenBtnText, out fullscreenBtnBg, () =>
                {
                    if (settingsManager == null) return;
                    settingsManager.SetFullscreen(!settingsManager.IsFullscreen);
                    RefreshUIFromSettings();
                    PlayClickSound();
                },
                "VSync", out vsyncBtnText, out vsyncBtnBg, () =>
                {
                    if (settingsManager == null) return;
                    settingsManager.SetVSync(!settingsManager.IsVSyncEnabled);
                    RefreshUIFromSettings();
                    PlayClickSound();
                }
            );
        }

        private void CreateSectionHeader(string title)
        {
            GameObject row = new GameObject($"Header_{title}");
            row.transform.SetParent(settingsRowsContainer, false);
            RectTransform rt = row.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(760f, 28f);

            TextMeshProUGUI tmp = row.AddComponent<TextMeshProUGUI>();
            tmp.text = title;
            tmp.fontSize = 16f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = new Color(0.95f, 0.78f, 0.25f, 1f);
            tmp.alignment = TextAlignmentOptions.BottomLeft;
        }

        private void CreateSliderRow(
            string labelText,
            float min,
            float max,
            out Slider slider,
            out TMP_Text valueLabel,
            Action<float> onValueChanged)
        {
            GameObject row = new GameObject($"Row_{labelText}");
            row.transform.SetParent(settingsRowsContainer, false);
            Image rowBg = row.AddComponent<Image>();
            rowBg.color = new Color(0.11f, 0.13f, 0.17f, 0.9f);
            RectTransform rowRT = rowBg.rectTransform;
            rowRT.sizeDelta = new Vector2(760f, 38f);

            // Left Label
            GameObject lblObj = new GameObject("Label");
            lblObj.transform.SetParent(row.transform, false);
            TextMeshProUGUI lbl = lblObj.AddComponent<TextMeshProUGUI>();
            lbl.text = labelText;
            lbl.fontSize = 18f;
            lbl.color = new Color(0.92f, 0.94f, 0.97f, 1f);
            lbl.alignment = TextAlignmentOptions.MidlineLeft;
            RectTransform lblRT = lbl.rectTransform;
            lblRT.anchorMin = new Vector2(0f, 0f);
            lblRT.anchorMax = new Vector2(0f, 1f);
            lblRT.pivot = new Vector2(0f, 0.5f);
            lblRT.anchoredPosition = new Vector2(16f, 0f);
            lblRT.sizeDelta = new Vector2(260f, 0f);

            // Slider Root
            GameObject sliderObj = new GameObject("Slider");
            sliderObj.transform.SetParent(row.transform, false);
            RectTransform slRT = sliderObj.AddComponent<RectTransform>();
            slRT.anchorMin = new Vector2(0f, 0.5f);
            slRT.anchorMax = new Vector2(0f, 0.5f);
            slRT.pivot = new Vector2(0f, 0.5f);
            slRT.anchoredPosition = new Vector2(290f, 0f);
            slRT.sizeDelta = new Vector2(355f, 22f);

            // Track Background
            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(sliderObj.transform, false);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.05f, 0.06f, 0.08f, 1f);
            RectTransform bgRT = bgImg.rectTransform;
            bgRT.anchorMin = new Vector2(0f, 0.25f);
            bgRT.anchorMax = new Vector2(1f, 0.75f);
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;

            // Fill Area
            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform faRT = fillArea.AddComponent<RectTransform>();
            faRT.anchorMin = new Vector2(0f, 0.25f);
            faRT.anchorMax = new Vector2(1f, 0.75f);
            faRT.offsetMin = new Vector2(4f, 0f);
            faRT.offsetMax = new Vector2(-4f, 0f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillArea.transform, false);
            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.color = new Color(0.28f, 0.72f, 0.95f, 1f);
            RectTransform fillRT = fillImg.rectTransform;
            fillRT.anchorMin = Vector2.zero;
            fillRT.anchorMax = Vector2.one;
            fillRT.offsetMin = Vector2.zero;
            fillRT.offsetMax = Vector2.zero;

            // Handle Slide Area
            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderObj.transform, false);
            RectTransform haRT = handleArea.AddComponent<RectTransform>();
            haRT.anchorMin = Vector2.zero;
            haRT.anchorMax = Vector2.one;
            haRT.offsetMin = new Vector2(8f, 0f);
            haRT.offsetMax = new Vector2(-8f, 0f);

            GameObject handleObj = new GameObject("Handle");
            handleObj.transform.SetParent(handleArea.transform, false);
            Image handleImg = handleObj.AddComponent<Image>();
            handleImg.color = Color.white;
            RectTransform handleRT = handleImg.rectTransform;
            handleRT.sizeDelta = new Vector2(16f, 22f);

            slider = sliderObj.AddComponent<Slider>();
            slider.fillRect = fillRT;
            slider.handleRect = handleRT;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = false;
            slider.onValueChanged.AddListener(v => onValueChanged?.Invoke(v));

            // Right Value Readout
            GameObject valObj = new GameObject("ValueText");
            valObj.transform.SetParent(row.transform, false);
            TextMeshProUGUI valTmp = valObj.AddComponent<TextMeshProUGUI>();
            valTmp.text = "100%";
            valTmp.fontSize = 17f;
            valTmp.fontStyle = FontStyles.Bold;
            valTmp.color = new Color(0.55f, 0.9f, 1f, 1f);
            valTmp.alignment = TextAlignmentOptions.MidlineRight;
            RectTransform valRT = valTmp.rectTransform;
            valRT.anchorMin = new Vector2(1f, 0f);
            valRT.anchorMax = new Vector2(1f, 1f);
            valRT.pivot = new Vector2(1f, 0.5f);
            valRT.anchoredPosition = new Vector2(-16f, 0f);
            valRT.sizeDelta = new Vector2(95f, 0f);
            valueLabel = valTmp;
        }

        private void CreateDualToggleRow(
            string leftTitle, out TMP_Text leftStateText, out Image leftBtnBg, Action onLeftClick,
            string rightTitle, out TMP_Text rightStateText, out Image rightBtnBg, Action onRightClick)
        {
            GameObject row = new GameObject($"DualToggle_{leftTitle}_{rightTitle}");
            row.transform.SetParent(settingsRowsContainer, false);
            RectTransform rowRT = row.AddComponent<RectTransform>();
            rowRT.sizeDelta = new Vector2(760f, 38f);

            CreateSingleToggleHalf(row.transform, new Vector2(0f, 0f), leftTitle, out leftStateText, out leftBtnBg, onLeftClick);
            CreateSingleToggleHalf(row.transform, new Vector2(390f, 0f), rightTitle, out rightStateText, out rightBtnBg, onRightClick);
        }

        private static void CreateSingleToggleHalf(
            Transform parent,
            Vector2 pos,
            string title,
            out TMP_Text stateText,
            out Image btnBg,
            Action onClick)
        {
            GameObject box = new GameObject($"ToggleBox_{title}");
            box.transform.SetParent(parent, false);
            Image bg = box.AddComponent<Image>();
            bg.color = new Color(0.11f, 0.13f, 0.17f, 0.9f);
            RectTransform rt = bg.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(370f, 0f);

            GameObject lblObj = new GameObject("Label");
            lblObj.transform.SetParent(box.transform, false);
            TextMeshProUGUI lbl = lblObj.AddComponent<TextMeshProUGUI>();
            lbl.text = title;
            lbl.fontSize = 17f;
            lbl.color = new Color(0.92f, 0.94f, 0.97f, 1f);
            lbl.alignment = TextAlignmentOptions.MidlineLeft;
            RectTransform lblRT = lbl.rectTransform;
            lblRT.anchorMin = new Vector2(0f, 0f);
            lblRT.anchorMax = new Vector2(0f, 1f);
            lblRT.pivot = new Vector2(0f, 0.5f);
            lblRT.anchoredPosition = new Vector2(14f, 0f);
            lblRT.sizeDelta = new Vector2(195f, 0f);

            GameObject btnObj = new GameObject("ToggleBtn");
            btnObj.transform.SetParent(box.transform, false);
            btnBg = btnObj.AddComponent<Image>();
            btnBg.color = InactiveToggleColor;
            RectTransform btnRT = btnBg.rectTransform;
            btnRT.anchorMin = new Vector2(1f, 0.5f);
            btnRT.anchorMax = new Vector2(1f, 0.5f);
            btnRT.pivot = new Vector2(1f, 0.5f);
            btnRT.anchoredPosition = new Vector2(-10f, 0f);
            btnRT.sizeDelta = new Vector2(145f, 28f);

            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            GameObject stObj = new GameObject("StateLabel");
            stObj.transform.SetParent(btnObj.transform, false);
            TextMeshProUGUI stTmp = stObj.AddComponent<TextMeshProUGUI>();
            stTmp.text = "ON";
            stTmp.fontSize = 15f;
            stTmp.fontStyle = FontStyles.Bold;
            stTmp.color = Color.white;
            stTmp.alignment = TextAlignmentOptions.Center;
            RectTransform stRT = stTmp.rectTransform;
            stRT.anchorMin = Vector2.zero;
            stRT.anchorMax = Vector2.one;
            stRT.offsetMin = Vector2.zero;
            stRT.offsetMax = Vector2.zero;
            stateText = stTmp;
        }
    }
}
