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
    /// หน้าต่าง Pause & Settings Menu (กด ESC หรือ P เพื่อเปิด/ปิด) แบ่งเป็น 2 แท็บหลัก:
    /// 1. DISPLAY & PERFORMANCE (FPS Cap, Live FPS Counter, Presets, Render Scale, Shadows, Anti-Aliasing, Post-FX, Particles, VSync, Fullscreen, Brightness)
    /// 2. AUDIO & CONTROLS (Master / BGM / SFX Volume, Mouse Sensitivity, FOV, Invert Y, Camera Shake)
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

        // Tab State (0 = Display & Performance, 1 = Audio & Controls)
        private int activeTabIndex = 0;
        private Image tabPerfBg;
        private TMP_Text tabPerfText;
        private Image tabAudioBg;
        private TMP_Text tabAudioText;

        // Audio & Controls Widgets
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

        private TMP_Text invertYBtnText;
        private Image invertYBtnBg;

        private TMP_Text camShakeBtnText;
        private Image camShakeBtnBg;

        // Display & Deep Performance Widgets
        private Slider renderScaleSlider;
        private TMP_Text renderScaleValueText;

        private Slider brightnessSlider;
        private TMP_Text brightnessValueText;

        private TMP_Text presetBtnText;
        private Image presetBtnBg;
        private int nextPresetCycle = 1;

        private TMP_Text showFpsBtnText;
        private Image showFpsBtnBg;

        private TMP_Text fpsLimitBtnText;
        private Image fpsLimitBtnBg;

        private TMP_Text vsyncBtnText;
        private Image vsyncBtnBg;

        private TMP_Text shadowBtnText;
        private Image shadowBtnBg;

        private TMP_Text aaBtnText;
        private Image aaBtnBg;

        private TMP_Text postFxBtnText;
        private Image postFxBtnBg;

        private TMP_Text particleFxBtnText;
        private Image particleFxBtnBg;

        private TMP_Text fullscreenBtnText;
        private Image fullscreenBtnBg;

        private bool isUpdatingControls;
        private bool wasOtherModalOpenLastFrame;
        private bool wasPointerLockedLastFrame;

        private static readonly Color ActiveToggleColor = new Color(0.16f, 0.52f, 0.34f, 1f);
        private static readonly Color CycleButtonColor = new Color(0.17f, 0.36f, 0.54f, 1f);
        private static readonly Color InactiveToggleColor = new Color(0.22f, 0.25f, 0.31f, 1f);
        private static readonly Color ActiveTabColor = new Color(0.18f, 0.44f, 0.64f, 1f);
        private static readonly Color InactiveTabColor = new Color(0.10f, 0.12f, 0.16f, 0.95f);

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

            if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsTitleActive)
            {
                return;
            }

            bool otherModalOpenNow = IsAnyOtherModalOpen();
            if ((pressedEsc && !otherModalOpenNow && !wasOtherModalOpenLastFrame) ||
                (pressedP && !otherModalOpenNow))
            {
                OpenSettings();
                wasPointerLockedLastFrame = false;
                return;
            }

            // บน WebGL การกด ESC ครั้งแรกถูก Browser ใช้ปลดล็อก Pointer Lock ก่อนที่จะส่งคีย์มาถึง Unity
            // จึงตรวจจับจังหวะที่ Pointer ถูกปลดล็อกกะทันหันระหว่างเล่นเกมเพื่อเปิดหน้า Pause ให้ทันทีใน 1 ครั้งที่กด
            bool isLockedNow = Cursor.lockState == CursorLockMode.Locked;
            if (GameSettingsManager.IsWebGL &&
                !otherModalOpenNow &&
                !wasOtherModalOpenLastFrame &&
                playerController != null &&
                playerController.IsGameplayInputEnabled &&
                wasPointerLockedLastFrame &&
                !isLockedNow &&
                Time.unscaledTime - playerController.LastCursorLockRequestTime > 0.45f)
            {
                OpenSettings();
                wasPointerLockedLastFrame = false;
                return;
            }

            wasPointerLockedLastFrame = isLockedNow;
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
            if (quitGameButton != null)
            {
                if (GameSettingsManager.IsWebGL)
                {
                    quitGameButton.gameObject.SetActive(!onTitleScreen);
                    TMP_Text quitLbl = quitGameButton.GetComponentInChildren<TMP_Text>();
                    if (quitLbl != null) quitLbl.text = "Main Menu";
                }
                else
                {
                    quitGameButton.gameObject.SetActive(true);
                }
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
            if (!IsOpen)
            {
                return;
            }

            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }

            Time.timeScale = 1f;
            if (settingsManager != null) settingsManager.SafeSavePrefs();
            else PlayerPrefs.Save();

            bool onTitleScreen = MainMenuUI.Instance != null && MainMenuUI.Instance.IsTitleActive;
            if (onTitleScreen)
            {
                if (playerController != null)
                {
                    playerController.SetGameplayInputEnabled(false);
                }
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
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

        private void SwitchTab(int tabIndex)
        {
            if (activeTabIndex == tabIndex)
            {
                return;
            }

            activeTabIndex = tabIndex;
            PlayClickSound();
            BuildSettingsRows();
            RefreshUIFromSettings();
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
            if (settingsManager != null) settingsManager.SafeSavePrefs();
            Scene active = SceneManager.GetActiveScene();
            SceneManager.LoadScene(active.buildIndex);
        }

        private void OnQuitGameClicked()
        {
            Time.timeScale = 1f;
            if (settingsManager != null) settingsManager.SafeSavePrefs();

            if (GameSettingsManager.IsWebGL)
            {
                TimeWaveManager.SkipTitleScreenOnce = false;
                Scene active = SceneManager.GetActiveScene();
                SceneManager.LoadScene(active.buildIndex);
                return;
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#elif !UNITY_WEBGL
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

            if (tabPerfBg != null) tabPerfBg.color = activeTabIndex == 0 ? ActiveTabColor : InactiveTabColor;
            if (tabPerfText != null) tabPerfText.color = activeTabIndex == 0 ? Color.white : new Color(0.68f, 0.75f, 0.85f);
            if (tabAudioBg != null) tabAudioBg.color = activeTabIndex == 1 ? ActiveTabColor : InactiveTabColor;
            if (tabAudioText != null) tabAudioText.color = activeTabIndex == 1 ? Color.white : new Color(0.68f, 0.75f, 0.85f);

            // Audio & Controls Tab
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

            UpdateToggleVisual(invertYBtnText, invertYBtnBg, settingsManager.InvertMouseY, "INVERTED", "NORMAL");
            UpdateToggleVisual(camShakeBtnText, camShakeBtnBg, settingsManager.CameraShakeEnabled, "ON", "OFF");

            // Display & Performance Tab
            if (renderScaleSlider != null) renderScaleSlider.value = settingsManager.RenderScale;
            if (renderScaleValueText != null) renderScaleValueText.text = $"{Mathf.RoundToInt(settingsManager.RenderScale * 100f)}%";

            if (brightnessSlider != null) brightnessSlider.value = settingsManager.Brightness;
            if (brightnessValueText != null) brightnessValueText.text = $"{Mathf.RoundToInt(settingsManager.Brightness * 100f)}%";

            UpdateCycleVisual(presetBtnText, presetBtnBg, settingsManager.GetEstimatedPresetLabel());
            UpdateToggleVisual(showFpsBtnText, showFpsBtnBg, settingsManager.ShowFpsCounter, "SHOWING", "HIDDEN");

            string fpsStateLabel = GameSettingsManager.IsWebGL
                ? "BROWSER SYNC"
                : (settingsManager.IsVSyncEnabled ? "VSYNC SYNCED" : settingsManager.CurrentFpsLimitLabel);
            UpdateCycleVisual(fpsLimitBtnText, fpsLimitBtnBg, fpsStateLabel);

            if (GameSettingsManager.IsWebGL)
            {
                UpdateToggleVisual(vsyncBtnText, vsyncBtnBg, true, "WEBGL AUTO", "OFF");
            }
            else
            {
                UpdateToggleVisual(vsyncBtnText, vsyncBtnBg, settingsManager.IsVSyncEnabled, "ON", "OFF");
            }

            UpdateCycleVisual(shadowBtnText, shadowBtnBg, settingsManager.CurrentShadowLabel);
            UpdateCycleVisual(aaBtnText, aaBtnBg, settingsManager.CurrentAntiAliasingLabel);

            UpdateToggleVisual(postFxBtnText, postFxBtnBg, settingsManager.PostProcessingEnabled, "ON", "OFF");
            UpdateToggleVisual(particleFxBtnText, particleFxBtnBg, settingsManager.ParticleFxEnabled, "ON", "OFF");
            bool isFull = GameSettingsManager.IsWebGL ? Screen.fullScreen : settingsManager.IsFullscreen;
            UpdateToggleVisual(
                fullscreenBtnText,
                fullscreenBtnBg,
                isFull,
                "FULLSCREEN",
                GameSettingsManager.IsWebGL ? "EMBEDDED" : "WINDOWED"
            );

            isUpdatingControls = false;
        }

        private static void UpdateToggleVisual(TMP_Text txt, Image bg, bool active, string onLabel, string offLabel)
        {
            if (txt != null) txt.text = active ? onLabel : offLabel;
            if (bg != null) bg.color = active ? ActiveToggleColor : InactiveToggleColor;
        }

        private static void UpdateCycleVisual(TMP_Text txt, Image bg, string label)
        {
            if (txt != null) txt.text = label;
            if (bg != null) bg.color = CycleButtonColor;
        }

        // =====================================================================
        // Procedural Tabbed Settings Row Builder
        // =====================================================================
        private void BuildSettingsRows()
        {
            if (settingsRowsContainer == null)
            {
                return;
            }

            VerticalLayoutGroup vlg = settingsRowsContainer.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.spacing = 6f;
            }

            foreach (Transform child in settingsRowsContainer)
            {
                Destroy(child.gameObject);
            }

            // Clear cached widget refs from previous tab
            masterSlider = bgmSlider = sfxSlider = sensitivitySlider = fovSlider = renderScaleSlider = brightnessSlider = null;
            masterValueText = bgmValueText = sfxValueText = sensitivityValueText = fovValueText = renderScaleValueText = brightnessValueText = null;
            invertYBtnText = camShakeBtnText = presetBtnText = showFpsBtnText = fpsLimitBtnText = vsyncBtnText = shadowBtnText = aaBtnText = postFxBtnText = particleFxBtnText = fullscreenBtnText = null;
            invertYBtnBg = camShakeBtnBg = presetBtnBg = showFpsBtnBg = fpsLimitBtnBg = vsyncBtnBg = shadowBtnBg = aaBtnBg = postFxBtnBg = particleFxBtnBg = fullscreenBtnBg = null;

            CreateCategoryTabBar();

            if (activeTabIndex == 0)
            {
                BuildPerformanceAndDisplayTab();
            }
            else
            {
                BuildAudioAndControlsTab();
            }
        }

        private void CreateCategoryTabBar()
        {
            GameObject tabRow = new GameObject("SettingsCategoryTabs");
            tabRow.transform.SetParent(settingsRowsContainer, false);
            RectTransform rt = tabRow.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(760f, 38f);

            CreateTabButton(tabRow.transform, new Vector2(0f, 0f), "DISPLAY & PERFORMANCE (FPS)", out tabPerfText, out tabPerfBg, () => SwitchTab(0));
            CreateTabButton(tabRow.transform, new Vector2(386f, 0f), "AUDIO & CONTROLS", out tabAudioText, out tabAudioBg, () => SwitchTab(1));
        }

        private static void CreateTabButton(
            Transform parent,
            Vector2 pos,
            string label,
            out TMP_Text txtOut,
            out Image bgOut,
            Action onClick)
        {
            GameObject btnObj = new GameObject($"Tab_{label}");
            btnObj.transform.SetParent(parent, false);
            bgOut = btnObj.AddComponent<Image>();
            bgOut.color = InactiveTabColor;
            RectTransform rt = bgOut.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(374f, 0f);

            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            GameObject lblObj = new GameObject("TabLabel");
            lblObj.transform.SetParent(btnObj.transform, false);
            TextMeshProUGUI tmp = lblObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 15.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            RectTransform lblRT = tmp.rectTransform;
            lblRT.anchorMin = Vector2.zero;
            lblRT.anchorMax = Vector2.one;
            lblRT.offsetMin = Vector2.zero;
            lblRT.offsetMax = Vector2.zero;
            txtOut = tmp;
        }

        private void BuildPerformanceAndDisplayTab()
        {
            CreateSectionHeader("FRAME RATE & GRAPHICS PERFORMANCE");

            CreateDualToggleRow(
                "Graphics Preset", out presetBtnText, out presetBtnBg, () =>
                {
                    if (settingsManager == null) return;
                    settingsManager.ApplyPerformancePreset(nextPresetCycle);
                    nextPresetCycle = (nextPresetCycle + 1) % 3;
                    RefreshUIFromSettings();
                    PlayClickSound();
                },
                "Live FPS Counter", out showFpsBtnText, out showFpsBtnBg, () =>
                {
                    if (settingsManager == null) return;
                    settingsManager.SetShowFpsCounter(!settingsManager.ShowFpsCounter);
                    RefreshUIFromSettings();
                    PlayClickSound();
                },
                rowHeight: 35f
            );

            CreateDualToggleRow(
                "Max FPS Limit", out fpsLimitBtnText, out fpsLimitBtnBg, () =>
                {
                    if (settingsManager == null) return;
                    if (!GameSettingsManager.IsWebGL)
                    {
                        settingsManager.CycleFpsLimit();
                    }
                    RefreshUIFromSettings();
                    PlayClickSound();
                },
                "VSync", out vsyncBtnText, out vsyncBtnBg, () =>
                {
                    if (settingsManager == null) return;
                    if (!GameSettingsManager.IsWebGL)
                    {
                        settingsManager.SetVSync(!settingsManager.IsVSyncEnabled);
                    }
                    RefreshUIFromSettings();
                    PlayClickSound();
                },
                rowHeight: 35f
            );

            CreateSliderRow("3D Render Scale", 0.5f, 1.0f, out renderScaleSlider, out renderScaleValueText, val =>
            {
                if (isUpdatingControls || settingsManager == null) return;
                settingsManager.SetRenderScale(val);
                renderScaleValueText.text = $"{Mathf.RoundToInt(settingsManager.RenderScale * 100f)}%";
            }, rowHeight: 35f);

            CreateDualToggleRow(
                "Shadow Quality", out shadowBtnText, out shadowBtnBg, () =>
                {
                    if (settingsManager == null) return;
                    settingsManager.CycleShadowQuality();
                    RefreshUIFromSettings();
                    PlayClickSound();
                },
                "Anti-Aliasing", out aaBtnText, out aaBtnBg, () =>
                {
                    if (settingsManager == null) return;
                    settingsManager.CycleAntiAliasing();
                    RefreshUIFromSettings();
                    PlayClickSound();
                },
                rowHeight: 35f
            );

            CreateDualToggleRow(
                "Post-Processing", out postFxBtnText, out postFxBtnBg, () =>
                {
                    if (settingsManager == null) return;
                    settingsManager.SetPostProcessingEnabled(!settingsManager.PostProcessingEnabled);
                    RefreshUIFromSettings();
                    PlayClickSound();
                },
                "Particles & Lamp FX", out particleFxBtnText, out particleFxBtnBg, () =>
                {
                    if (settingsManager == null) return;
                    settingsManager.SetParticleFxEnabled(!settingsManager.ParticleFxEnabled);
                    RefreshUIFromSettings();
                    PlayClickSound();
                },
                rowHeight: 35f
            );

            CreateSectionHeader("DISPLAY & SCENE BRIGHTNESS");

            CreateSliderRow("Night Brightness", 0.5f, 2.0f, out brightnessSlider, out brightnessValueText, val =>
            {
                if (isUpdatingControls || settingsManager == null) return;
                settingsManager.SetBrightness(val);
                brightnessValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            }, rowHeight: 35f);

            CreateSingleFullRowToggle("Window Mode", out fullscreenBtnText, out fullscreenBtnBg, () =>
            {
                if (settingsManager == null) return;
                bool targetFullscreen = GameSettingsManager.IsWebGL ? !Screen.fullScreen : !settingsManager.IsFullscreen;
                settingsManager.SetFullscreen(targetFullscreen);
                RefreshUIFromSettings();
                PlayClickSound();
            }, rowHeight: 35f);
        }

        private void BuildAudioAndControlsTab()
        {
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
        }

        private void CreateSectionHeader(string title)
        {
            GameObject row = new GameObject($"Header_{title}");
            row.transform.SetParent(settingsRowsContainer, false);
            RectTransform rt = row.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(760f, 24f);

            TextMeshProUGUI tmp = row.AddComponent<TextMeshProUGUI>();
            tmp.text = title;
            tmp.fontSize = 15f;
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
            Action<float> onValueChanged,
            float rowHeight = 38f)
        {
            GameObject row = new GameObject($"Row_{labelText}");
            row.transform.SetParent(settingsRowsContainer, false);
            Image rowBg = row.AddComponent<Image>();
            rowBg.color = new Color(0.11f, 0.13f, 0.17f, 0.9f);
            RectTransform rowRT = rowBg.rectTransform;
            rowRT.sizeDelta = new Vector2(760f, rowHeight);

            GameObject lblObj = new GameObject("Label");
            lblObj.transform.SetParent(row.transform, false);
            TextMeshProUGUI lbl = lblObj.AddComponent<TextMeshProUGUI>();
            lbl.text = labelText;
            lbl.fontSize = 17f;
            lbl.color = new Color(0.92f, 0.94f, 0.97f, 1f);
            lbl.alignment = TextAlignmentOptions.MidlineLeft;
            RectTransform lblRT = lbl.rectTransform;
            lblRT.anchorMin = new Vector2(0f, 0f);
            lblRT.anchorMax = new Vector2(0f, 1f);
            lblRT.pivot = new Vector2(0f, 0.5f);
            lblRT.anchoredPosition = new Vector2(16f, 0f);
            lblRT.sizeDelta = new Vector2(260f, 0f);

            GameObject sliderObj = new GameObject("Slider");
            sliderObj.transform.SetParent(row.transform, false);
            RectTransform slRT = sliderObj.AddComponent<RectTransform>();
            slRT.anchorMin = new Vector2(0f, 0.5f);
            slRT.anchorMax = new Vector2(0f, 0.5f);
            slRT.pivot = new Vector2(0f, 0.5f);
            slRT.anchoredPosition = new Vector2(290f, 0f);
            slRT.sizeDelta = new Vector2(355f, 20f);

            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(sliderObj.transform, false);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.05f, 0.06f, 0.08f, 1f);
            RectTransform bgRT = bgImg.rectTransform;
            bgRT.anchorMin = new Vector2(0f, 0.25f);
            bgRT.anchorMax = new Vector2(1f, 0.75f);
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;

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
            handleRT.sizeDelta = new Vector2(16f, 20f);

            slider = sliderObj.AddComponent<Slider>();
            slider.fillRect = fillRT;
            slider.handleRect = handleRT;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = false;
            slider.onValueChanged.AddListener(v => onValueChanged?.Invoke(v));

            GameObject valObj = new GameObject("ValueText");
            valObj.transform.SetParent(row.transform, false);
            TextMeshProUGUI valTmp = valObj.AddComponent<TextMeshProUGUI>();
            valTmp.text = "100%";
            valTmp.fontSize = 16.5f;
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
            string rightTitle, out TMP_Text rightStateText, out Image rightBtnBg, Action onRightClick,
            float rowHeight = 38f)
        {
            GameObject row = new GameObject($"DualToggle_{leftTitle}_{rightTitle}");
            row.transform.SetParent(settingsRowsContainer, false);
            RectTransform rowRT = row.AddComponent<RectTransform>();
            rowRT.sizeDelta = new Vector2(760f, rowHeight);

            CreateSingleToggleHalf(row.transform, new Vector2(0f, 0f), 374f, leftTitle, out leftStateText, out leftBtnBg, onLeftClick);
            CreateSingleToggleHalf(row.transform, new Vector2(386f, 0f), 374f, rightTitle, out rightStateText, out rightBtnBg, onRightClick);
        }

        private void CreateSingleFullRowToggle(
            string title,
            out TMP_Text stateText,
            out Image btnBg,
            Action onClick,
            float rowHeight = 35f)
        {
            GameObject row = new GameObject($"SingleToggle_{title}");
            row.transform.SetParent(settingsRowsContainer, false);
            RectTransform rowRT = row.AddComponent<RectTransform>();
            rowRT.sizeDelta = new Vector2(760f, rowHeight);

            CreateSingleToggleHalf(row.transform, Vector2.zero, 760f, title, out stateText, out btnBg, onClick);
        }

        private static void CreateSingleToggleHalf(
            Transform parent,
            Vector2 pos,
            float width,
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
            rt.sizeDelta = new Vector2(width, 0f);

            GameObject lblObj = new GameObject("Label");
            lblObj.transform.SetParent(box.transform, false);
            TextMeshProUGUI lbl = lblObj.AddComponent<TextMeshProUGUI>();
            lbl.text = title;
            lbl.fontSize = 16f;
            lbl.color = new Color(0.92f, 0.94f, 0.97f, 1f);
            lbl.alignment = TextAlignmentOptions.MidlineLeft;
            RectTransform lblRT = lbl.rectTransform;
            lblRT.anchorMin = new Vector2(0f, 0f);
            lblRT.anchorMax = new Vector2(0f, 1f);
            lblRT.pivot = new Vector2(0f, 0.5f);
            lblRT.anchoredPosition = new Vector2(14f, 0f);
            lblRT.sizeDelta = new Vector2(width - 175f, 0f);

            GameObject btnObj = new GameObject("ToggleBtn");
            btnObj.transform.SetParent(box.transform, false);
            btnBg = btnObj.AddComponent<Image>();
            btnBg.color = InactiveToggleColor;
            RectTransform btnRT = btnBg.rectTransform;
            btnRT.anchorMin = new Vector2(1f, 0.5f);
            btnRT.anchorMax = new Vector2(1f, 0.5f);
            btnRT.pivot = new Vector2(1f, 0.5f);
            btnRT.anchoredPosition = new Vector2(-10f, 0f);
            btnRT.sizeDelta = new Vector2(150f, 26f);

            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            GameObject stObj = new GameObject("StateLabel");
            stObj.transform.SetParent(btnObj.transform, false);
            TextMeshProUGUI stTmp = stObj.AddComponent<TextMeshProUGUI>();
            stTmp.text = "ON";
            stTmp.fontSize = 14f;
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
