using System;
using System.Collections.Generic;
using NightStand.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace NightStand.Core
{
    /// <summary>
    /// จัดการค่า Settings ทั้งหมดของเกม (Audio, Controls/Camera, Display & Deep Performance) พร้อมบันทึกลง PlayerPrefs อัตโนมัติ
    /// และมีตัวแสดงผล Live FPS / Frame-Time บน Canvas แยกอิสระเพื่อไม่รบกวน MainHUD_Canvas
    /// </summary>
    public class GameSettingsManager : MonoBehaviour
    {
        public static GameSettingsManager Instance { get; private set; }
        public static bool IsWebGL => Application.platform == RuntimePlatform.WebGLPlayer;

        private const string PrefMasterVol = "NS_Set_MasterVol";
        private const string PrefBgmVol = "NS_Set_BgmVol";
        private const string PrefSfxVol = "NS_Set_SfxVol";
        private const string PrefMouseSens = "NS_Set_MouseSensScale";
        private const string PrefInvertY = "NS_Set_InvertY";
        private const string PrefFov = "NS_Set_FOV";
        private const string PrefCamShake = "NS_Set_CamShake";
        private const string PrefBrightness = "NS_Set_Brightness";
        private const string PrefFullscreen = "NS_Set_Fullscreen";
        private const string PrefVSync = "NS_Set_VSync";

        // Deep Performance Pref Keys
        private const string PrefFpsLimitIdx = "NS_Set_FpsLimitIdx";
        private const string PrefShowFps = "NS_Set_ShowFps";
        private const string PrefRenderScale = "NS_Set_RenderScale";
        private const string PrefShadowQual = "NS_Set_ShadowQual";
        private const string PrefAntiAlias = "NS_Set_AntiAlias";
        private const string PrefPostProcess = "NS_Set_PostProcess";
        private const string PrefParticleFx = "NS_Set_ParticleFx";
        private const string PrefWebGLOptVersion = "NS_Set_WebGLOptV2";

        public const float DefaultMasterVolume = 0.85f;
        public const float DefaultBgmVolume = 0.75f;
        public const float DefaultSfxVolume = 0.90f;
        public const float DefaultMouseSensitivityScale = 1.0f;
        public const bool DefaultInvertMouseY = false;
        public const float DefaultFieldOfView = 65f;
        public const bool DefaultCameraShakeEnabled = true;
        public const float DefaultBrightness = 1.0f;

        public const int DefaultFpsLimitIndex = 2; // 0=30, 1=60, 2=120, 3=144, 4=Unlimited
        public const bool DefaultShowFpsCounter = false;
        public const float DefaultRenderScale = 1.0f;
        public const int DefaultShadowQuality = 2; // 0=Off, 1=Low, 2=Med, 3=High
        public const int DefaultAntiAliasing = 1;  // 0=Off, 1=FXAA, 2=SMAA
        public const bool DefaultPostProcessing = true;
        public const bool DefaultParticleFx = true;

        private static readonly int[] FpsLimitValues = { 30, 60, 120, 144, -1 };
        private static readonly string[] FpsLimitLabels = { "30 FPS", "60 FPS", "120 FPS", "144 FPS", "UNLIMITED" };
        private static readonly string[] ShadowQualityLabels = { "OFF", "LOW", "MEDIUM", "HIGH" };
        private static readonly string[] AntiAliasingLabels = { "OFF", "FXAA", "SMAA" };

        [Header("Scene References (Auto-detected if empty)")]
        [SerializeField] private AudioSource bgmAudioSource;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private NightSkyboxController nightSkyboxController;

        public float MasterVolume { get; private set; } = DefaultMasterVolume;
        public float BgmVolume { get; private set; } = DefaultBgmVolume;
        public float SfxVolume { get; private set; } = DefaultSfxVolume;
        public float MouseSensitivityScale { get; private set; } = DefaultMouseSensitivityScale;
        public bool InvertMouseY { get; private set; } = DefaultInvertMouseY;
        public float FieldOfView { get; private set; } = DefaultFieldOfView;
        public bool CameraShakeEnabled { get; private set; } = DefaultCameraShakeEnabled;
        public float Brightness { get; private set; } = DefaultBrightness;
        public bool IsFullscreen { get; private set; } = true;
        public bool IsVSyncEnabled { get; private set; } = false;

        // Performance Properties
        public int FpsLimitIndex { get; private set; } = DefaultFpsLimitIndex;
        public bool ShowFpsCounter { get; private set; } = DefaultShowFpsCounter;
        public float RenderScale { get; private set; } = DefaultRenderScale;
        public int ShadowQuality { get; private set; } = DefaultShadowQuality;
        public int AntiAliasing { get; private set; } = DefaultAntiAliasing;
        public bool PostProcessingEnabled { get; private set; } = DefaultPostProcessing;
        public bool ParticleFxEnabled { get; private set; } = DefaultParticleFx;

        public string CurrentFpsLimitLabel => FpsLimitLabels[Mathf.Clamp(FpsLimitIndex, 0, FpsLimitLabels.Length - 1)];
        public string CurrentShadowLabel => ShadowQualityLabels[Mathf.Clamp(ShadowQuality, 0, ShadowQualityLabels.Length - 1)];
        public string CurrentAntiAliasingLabel => AntiAliasingLabels[Mathf.Clamp(AntiAliasing, 0, AntiAliasingLabels.Length - 1)];

        public event Action OnSettingsChanged;

        private float baseBgmVolume = 0.38f;
        private readonly Dictionary<AudioSource, float> baseSfxVolumes = new Dictionary<AudioSource, float>();
        private readonly List<AudioSource> staleSourcesBuffer = new List<AudioSource>();

        private Volume globalPostVolume;
        private GameObject atmosphereParticlesRoot;
        private StreetLampFlicker[] cachedLampFlickers;
        private Light[] cachedShadowLights;
        private bool bgmAutoplayUnlocked;
        private bool isSoftwareWebGLGpu;

        // Lightweight Isolated FPS Counter Overlay
        private GameObject fpsCanvasObj;
        private TMP_Text fpsReadoutText;
        private int fpsFrameAccum;
        private float fpsTimeAccum;
        private const float FpsRefreshInterval = 0.25f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (IsWebGL)
            {
                string gpuName = SystemInfo.graphicsDeviceName ?? string.Empty;
                isSoftwareWebGLGpu =
                    gpuName.IndexOf("SwiftShader", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    gpuName.IndexOf("Software", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    gpuName.IndexOf("Microsoft Basic", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            ResolveSceneReferences();
            CacheSceneAudioSources();
            LoadFromPrefs();
            EnsureFpsCounterOverlay();
        }

        private void Start()
        {
            ResolveSceneReferences();
            CacheSceneAudioSources();
            if (IsWebGL)
            {
                OptimizeSceneForWebGL();
            }
            ApplyAllSettings();
        }

        private void Update()
        {
            if (IsWebGL && !bgmAutoplayUnlocked)
            {
                bool mouseClicked = Mouse.current != null &&
                                    (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame);
                bool keyPressed = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
                if (mouseClicked || keyPressed)
                {
                    EnsureBgmPlayingAfterUserGesture();
                }
            }

            if (!ShowFpsCounter || fpsReadoutText == null)
            {
                return;
            }

            fpsFrameAccum++;
            fpsTimeAccum += Time.unscaledDeltaTime;

            if (fpsTimeAccum >= FpsRefreshInterval)
            {
                float fps = fpsFrameAccum / fpsTimeAccum;
                float ms = (fpsTimeAccum / Mathf.Max(1, fpsFrameAccum)) * 1000f;
                int roundedFps = Mathf.RoundToInt(fps);

                fpsReadoutText.color = roundedFps >= 55
                    ? new Color(0.42f, 0.96f, 0.55f, 0.95f)
                    : (roundedFps >= 30 ? new Color(1f, 0.84f, 0.32f, 0.95f) : new Color(1f, 0.38f, 0.36f, 0.95f));

                if (IsWebGL && isSoftwareWebGLGpu)
                {
                    fpsReadoutText.SetText("FPS: {0} ({1:1} ms) [SW GPU]", roundedFps, ms);
                }
                else
                {
                    fpsReadoutText.SetText("FPS: {0}  ({1:1} ms)", roundedFps, ms);
                }
                fpsFrameAccum = 0;
                fpsTimeAccum = 0f;
            }
        }

        private void ResolveSceneReferences()
        {
            if (playerController == null)
            {
                playerController = FindFirstObjectByType<FirstPersonController>();
            }

            if (mainCamera == null)
            {
                if (playerController != null && playerController.PlayerCamera != null)
                {
                    mainCamera = playerController.PlayerCamera.GetComponent<Camera>();
                }
                if (mainCamera == null)
                {
                    mainCamera = Camera.main;
                }
            }

            if (nightSkyboxController == null)
            {
                nightSkyboxController = FindFirstObjectByType<NightSkyboxController>();
            }

            if (bgmAudioSource == null)
            {
                GameObject bgmObj = GameObject.Find("NightAmbience_BGM");
                if (bgmObj != null)
                {
                    bgmAudioSource = bgmObj.GetComponent<AudioSource>();
                }
            }

            if (globalPostVolume == null)
            {
                globalPostVolume = FindFirstObjectByType<Volume>();
            }

            if (atmosphereParticlesRoot == null)
            {
                atmosphereParticlesRoot = GameObject.Find("Atmosphere_Particles");
            }

            if (cachedLampFlickers == null || cachedLampFlickers.Length == 0)
            {
                cachedLampFlickers = FindObjectsByType<StreetLampFlicker>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            }

            if (cachedShadowLights == null || cachedShadowLights.Length == 0)
            {
                Light[] allLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                List<Light> shadowCasters = new List<Light>();
                for (int i = 0; i < allLights.Length; i++)
                {
                    if (allLights[i] != null && allLights[i].shadows != LightShadows.None)
                    {
                        shadowCasters.Add(allLights[i]);
                    }
                }
                cachedShadowLights = shadowCasters.ToArray();
            }
        }

        private void EnsureFpsCounterOverlay()
        {
            if (fpsCanvasObj != null)
            {
                return;
            }

            fpsCanvasObj = new GameObject("Runtime_FPSOverlayCanvas");
            fpsCanvasObj.transform.SetParent(transform, false);
            Canvas canvas = fpsCanvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 950;

            CanvasScaler scaler = fpsCanvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            GameObject bgObj = new GameObject("FPS_Backdrop");
            bgObj.transform.SetParent(fpsCanvasObj.transform, false);
            Image bg = bgObj.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.045f, 0.07f, 0.78f);
            bg.raycastTarget = false;
            RectTransform bgRT = bg.rectTransform;
            bgRT.anchorMin = new Vector2(1f, 1f);
            bgRT.anchorMax = new Vector2(1f, 1f);
            bgRT.pivot = new Vector2(1f, 1f);
            bgRT.anchoredPosition = new Vector2(-18f, -118f);
            bgRT.sizeDelta = new Vector2((IsWebGL && isSoftwareWebGLGpu) ? 270f : 210f, 32f);

            GameObject txtObj = new GameObject("FPS_Text");
            txtObj.transform.SetParent(bgObj.transform, false);
            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = "FPS: --";
            tmp.fontSize = 15.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            RectTransform txtRT = tmp.rectTransform;
            txtRT.anchorMin = Vector2.zero;
            txtRT.anchorMax = Vector2.one;
            txtRT.offsetMin = Vector2.zero;
            txtRT.offsetMax = Vector2.zero;

            fpsReadoutText = tmp;
            fpsCanvasObj.SetActive(ShowFpsCounter);
        }

        private void CacheSceneAudioSources()
        {
            if (bgmAudioSource != null)
            {
                baseBgmVolume = bgmAudioSource.volume > 0.001f ? bgmAudioSource.volume : 0.38f;
            }

            AudioSource[] allSources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (AudioSource src in allSources)
            {
                if (src == null || src == bgmAudioSource)
                {
                    continue;
                }

                if (!baseSfxVolumes.ContainsKey(src))
                {
                    baseSfxVolumes[src] = src.volume;
                }
            }
        }

        public void RegisterSfxSource(AudioSource source)
        {
            if (source == null || source == bgmAudioSource)
            {
                return;
            }

            if (!baseSfxVolumes.ContainsKey(source))
            {
                baseSfxVolumes[source] = source.volume;
            }

            source.volume = baseSfxVolumes[source] * SfxVolume;
        }

        public void EnsureBgmPlayingAfterUserGesture()
        {
            if (bgmAudioSource == null)
            {
                GameObject bgmObj = GameObject.Find("NightAmbience_BGM");
                if (bgmObj != null)
                {
                    bgmAudioSource = bgmObj.GetComponent<AudioSource>();
                }
            }

            if (bgmAudioSource != null && bgmAudioSource.clip != null && !bgmAudioSource.isPlaying)
            {
                bgmAudioSource.Play();
            }

            bgmAutoplayUnlocked = true;
        }

        public void SafeSavePrefs()
        {
            try
            {
                PlayerPrefs.Save();
            }
            catch (Exception)
            {
                // Ignore blocked storage in incognito or restricted browser iframes.
            }
        }

        public void LoadFromPrefs()
        {
            float defaultRenderScale = IsWebGL ? 1.0f : DefaultRenderScale;
            int defaultShadow = IsWebGL ? 0 : DefaultShadowQuality;
            int defaultAA = IsWebGL ? 0 : DefaultAntiAliasing;
            bool defaultPostFx = IsWebGL ? false : DefaultPostProcessing;

            try
            {
                MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVol, DefaultMasterVolume));
                BgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBgmVol, DefaultBgmVolume));
                SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVol, DefaultSfxVolume));
                MouseSensitivityScale = Mathf.Clamp(PlayerPrefs.GetFloat(PrefMouseSens, DefaultMouseSensitivityScale), 0.2f, 3.0f);
                InvertMouseY = PlayerPrefs.GetInt(PrefInvertY, DefaultInvertMouseY ? 1 : 0) == 1;
                FieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat(PrefFov, DefaultFieldOfView), 55f, 95f);
                CameraShakeEnabled = PlayerPrefs.GetInt(PrefCamShake, DefaultCameraShakeEnabled ? 1 : 0) == 1;
                Brightness = Mathf.Clamp(PlayerPrefs.GetFloat(PrefBrightness, DefaultBrightness), 0.5f, 2.0f);
                IsFullscreen = IsWebGL
                    ? Screen.fullScreen
                    : PlayerPrefs.GetInt(PrefFullscreen, Screen.fullScreen ? 1 : 0) == 1;
                IsVSyncEnabled = PlayerPrefs.GetInt(PrefVSync, 0) == 1;

                FpsLimitIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefFpsLimitIdx, DefaultFpsLimitIndex), 0, FpsLimitValues.Length - 1);
                ShowFpsCounter = PlayerPrefs.GetInt(PrefShowFps, DefaultShowFpsCounter ? 1 : 0) == 1;

                if (IsWebGL && !PlayerPrefs.HasKey(PrefWebGLOptVersion))
                {
                    RenderScale = 1.0f;
                    ShadowQuality = 0;
                    AntiAliasing = 0;
                    PostProcessingEnabled = false;
                    ParticleFxEnabled = true;

                    PlayerPrefs.SetFloat(PrefRenderScale, RenderScale);
                    PlayerPrefs.SetInt(PrefShadowQual, ShadowQuality);
                    PlayerPrefs.SetInt(PrefAntiAlias, AntiAliasing);
                    PlayerPrefs.SetInt(PrefPostProcess, 0);
                    PlayerPrefs.SetInt(PrefParticleFx, 1);
                    PlayerPrefs.SetInt(PrefWebGLOptVersion, 1);
                    SafeSavePrefs();
                }
                else
                {
                    RenderScale = Mathf.Clamp(PlayerPrefs.GetFloat(PrefRenderScale, defaultRenderScale), 0.5f, 1.0f);
                    ShadowQuality = Mathf.Clamp(PlayerPrefs.GetInt(PrefShadowQual, defaultShadow), 0, 3);
                    AntiAliasing = Mathf.Clamp(PlayerPrefs.GetInt(PrefAntiAlias, defaultAA), 0, 2);
                    PostProcessingEnabled = PlayerPrefs.GetInt(PrefPostProcess, defaultPostFx ? 1 : 0) == 1;
                    ParticleFxEnabled = PlayerPrefs.GetInt(PrefParticleFx, DefaultParticleFx ? 1 : 0) == 1;
                }
            }
            catch (Exception)
            {
                MasterVolume = DefaultMasterVolume;
                BgmVolume = DefaultBgmVolume;
                SfxVolume = DefaultSfxVolume;
                MouseSensitivityScale = DefaultMouseSensitivityScale;
                InvertMouseY = DefaultInvertMouseY;
                FieldOfView = DefaultFieldOfView;
                CameraShakeEnabled = DefaultCameraShakeEnabled;
                Brightness = DefaultBrightness;
                IsFullscreen = IsWebGL ? Screen.fullScreen : true;
                IsVSyncEnabled = false;
                FpsLimitIndex = DefaultFpsLimitIndex;
                ShowFpsCounter = DefaultShowFpsCounter;
                RenderScale = defaultRenderScale;
                ShadowQuality = defaultShadow;
                AntiAliasing = defaultAA;
                PostProcessingEnabled = defaultPostFx;
                ParticleFxEnabled = DefaultParticleFx;
            }
        }

        public void ResetToDefaults()
        {
            MasterVolume = DefaultMasterVolume;
            BgmVolume = DefaultBgmVolume;
            SfxVolume = DefaultSfxVolume;
            MouseSensitivityScale = DefaultMouseSensitivityScale;
            InvertMouseY = DefaultInvertMouseY;
            FieldOfView = DefaultFieldOfView;
            CameraShakeEnabled = DefaultCameraShakeEnabled;
            Brightness = DefaultBrightness;
            IsFullscreen = IsWebGL ? Screen.fullScreen : true;
            IsVSyncEnabled = false;

            FpsLimitIndex = DefaultFpsLimitIndex;
            ShowFpsCounter = DefaultShowFpsCounter;
            RenderScale = IsWebGL ? 1.0f : DefaultRenderScale;
            ShadowQuality = IsWebGL ? 0 : DefaultShadowQuality;
            AntiAliasing = IsWebGL ? 0 : DefaultAntiAliasing;
            PostProcessingEnabled = IsWebGL ? false : DefaultPostProcessing;
            ParticleFxEnabled = DefaultParticleFx;

            SaveToPrefs();
            ApplyAllSettings();
        }

        /// <summary>
        /// ปรับชุด Preset ประสิทธิภาพรวดเร็ว (0 = Low/Max FPS, 1 = Balanced, 2 = High/Ultra)
        /// </summary>
        public void ApplyPerformancePreset(int presetLevel)
        {
            switch (Mathf.Clamp(presetLevel, 0, 2))
            {
                case 0: // LOW (Max Smooth FPS) - On WebGL keep RenderScale 1.0 for direct zero-blit swapchain path
                    RenderScale = IsWebGL ? 1.0f : 0.70f;
                    ShadowQuality = 0;
                    AntiAliasing = 0;
                    PostProcessingEnabled = false;
                    ParticleFxEnabled = false;
                    IsVSyncEnabled = false;
                    FpsLimitIndex = 2; // 120 FPS
                    break;
                case 1: // BALANCED
                    RenderScale = 0.85f;
                    ShadowQuality = 1;
                    AntiAliasing = 1; // FXAA
                    PostProcessingEnabled = true;
                    ParticleFxEnabled = true;
                    break;
                default: // HIGH / ULTRA
                    RenderScale = 1.0f;
                    ShadowQuality = 3;
                    AntiAliasing = 2; // SMAA
                    PostProcessingEnabled = true;
                    ParticleFxEnabled = true;
                    break;
            }

            SaveToPrefs();
            ApplyAllSettings();
        }

        public string GetEstimatedPresetLabel()
        {
            if (!PostProcessingEnabled && ShadowQuality == 0 && (IsWebGL ? AntiAliasing == 0 : RenderScale <= 0.76f)) return "LOW (MAX FPS)";
            if (RenderScale >= 0.98f && ShadowQuality >= 3 && AntiAliasing >= 2 && PostProcessingEnabled) return "HIGH / ULTRA";
            if (Mathf.Approximately(RenderScale, 0.85f) && ShadowQuality == 1 && AntiAliasing == 1) return "BALANCED";
            return "CUSTOM";
        }

        public void SetMasterVolume(float value)
        {
            MasterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefMasterVol, MasterVolume);
            ApplyAudioSettings();
            OnSettingsChanged?.Invoke();
        }

        public void SetBgmVolume(float value)
        {
            BgmVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefBgmVol, BgmVolume);
            ApplyAudioSettings();
            OnSettingsChanged?.Invoke();
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefSfxVol, SfxVolume);
            ApplyAudioSettings();
            OnSettingsChanged?.Invoke();
        }

        public void SetMouseSensitivityScale(float scale)
        {
            MouseSensitivityScale = Mathf.Clamp(scale, 0.2f, 3.0f);
            PlayerPrefs.SetFloat(PrefMouseSens, MouseSensitivityScale);
            ApplyControlSettings();
            OnSettingsChanged?.Invoke();
        }

        public void SetInvertMouseY(bool invert)
        {
            InvertMouseY = invert;
            PlayerPrefs.SetInt(PrefInvertY, InvertMouseY ? 1 : 0);
            ApplyControlSettings();
            OnSettingsChanged?.Invoke();
        }

        public void SetFieldOfView(float fov)
        {
            FieldOfView = Mathf.Clamp(fov, 55f, 95f);
            PlayerPrefs.SetFloat(PrefFov, FieldOfView);
            ApplyCameraSettings();
            OnSettingsChanged?.Invoke();
        }

        public void SetCameraShakeEnabled(bool enabled)
        {
            CameraShakeEnabled = enabled;
            PlayerPrefs.SetInt(PrefCamShake, CameraShakeEnabled ? 1 : 0);
            OnSettingsChanged?.Invoke();
        }

        public void SetBrightness(float brightness)
        {
            Brightness = Mathf.Clamp(brightness, 0.5f, 2.0f);
            PlayerPrefs.SetFloat(PrefBrightness, Brightness);
            ApplyDisplaySettings();
            OnSettingsChanged?.Invoke();
        }

        public void SetFullscreen(bool fullscreen)
        {
            IsFullscreen = fullscreen;
            PlayerPrefs.SetInt(PrefFullscreen, IsFullscreen ? 1 : 0);
            Screen.fullScreen = IsFullscreen;
            OnSettingsChanged?.Invoke();
        }

        public void SetVSync(bool vsync)
        {
            IsVSyncEnabled = vsync;
            PlayerPrefs.SetInt(PrefVSync, IsVSyncEnabled ? 1 : 0);
            ApplyPerformanceSettings();
            OnSettingsChanged?.Invoke();
        }

        public void CycleFpsLimit()
        {
            FpsLimitIndex = (FpsLimitIndex + 1) % FpsLimitValues.Length;
            PlayerPrefs.SetInt(PrefFpsLimitIdx, FpsLimitIndex);

            // ปิด VSync อัตโนมัติเมื่อผู้เล่นตั้งเพดาน FPS เอง เพื่อให้ Application.targetFrameRate ทำงานทันที
            if (FpsLimitValues[FpsLimitIndex] > 0 && IsVSyncEnabled)
            {
                IsVSyncEnabled = false;
                PlayerPrefs.SetInt(PrefVSync, 0);
            }

            ApplyPerformanceSettings();
            OnSettingsChanged?.Invoke();
        }

        public void SetShowFpsCounter(bool show)
        {
            ShowFpsCounter = show;
            PlayerPrefs.SetInt(PrefShowFps, ShowFpsCounter ? 1 : 0);
            EnsureFpsCounterOverlay();
            if (fpsCanvasObj != null)
            {
                fpsCanvasObj.SetActive(ShowFpsCounter);
            }
            fpsFrameAccum = 0;
            fpsTimeAccum = 0f;
            OnSettingsChanged?.Invoke();
        }

        public void SetRenderScale(float scale)
        {
            RenderScale = Mathf.Clamp(Mathf.Round(scale * 20f) / 20f, 0.5f, 1.0f);
            PlayerPrefs.SetFloat(PrefRenderScale, RenderScale);
            ApplyPerformanceSettings();
            OnSettingsChanged?.Invoke();
        }

        public void CycleShadowQuality()
        {
            ShadowQuality = (ShadowQuality + 1) % 4;
            PlayerPrefs.SetInt(PrefShadowQual, ShadowQuality);
            ApplyPerformanceSettings();
            OnSettingsChanged?.Invoke();
        }

        public void CycleAntiAliasing()
        {
            AntiAliasing = (AntiAliasing + 1) % 3;
            PlayerPrefs.SetInt(PrefAntiAlias, AntiAliasing);
            ApplyPerformanceSettings();
            OnSettingsChanged?.Invoke();
        }

        public void SetPostProcessingEnabled(bool enabled)
        {
            PostProcessingEnabled = enabled;
            PlayerPrefs.SetInt(PrefPostProcess, PostProcessingEnabled ? 1 : 0);
            ApplyPerformanceSettings();
            OnSettingsChanged?.Invoke();
        }

        public void SetParticleFxEnabled(bool enabled)
        {
            ParticleFxEnabled = enabled;
            PlayerPrefs.SetInt(PrefParticleFx, ParticleFxEnabled ? 1 : 0);
            ApplyPerformanceSettings();
            OnSettingsChanged?.Invoke();
        }

        public void ApplyAllSettings()
        {
            ApplyAudioSettings();
            ApplyControlSettings();
            ApplyCameraSettings();
            ApplyDisplaySettings();
            ApplyPerformanceSettings();
            OnSettingsChanged?.Invoke();
        }

        private void ApplyAudioSettings()
        {
            AudioListener.volume = MasterVolume;

            if (bgmAudioSource != null)
            {
                bgmAudioSource.volume = baseBgmVolume * BgmVolume;
            }

            staleSourcesBuffer.Clear();
            foreach (KeyValuePair<AudioSource, float> kvp in baseSfxVolumes)
            {
                if (kvp.Key == null)
                {
                    staleSourcesBuffer.Add(kvp.Key);
                    continue;
                }

                kvp.Key.volume = kvp.Value * SfxVolume;
            }

            for (int i = 0; i < staleSourcesBuffer.Count; i++)
            {
                baseSfxVolumes.Remove(staleSourcesBuffer[i]);
            }
        }

        private void ApplyControlSettings()
        {
            if (playerController != null)
            {
                playerController.SetSensitivityMultiplier(MouseSensitivityScale, InvertMouseY);
            }
        }

        private void ApplyCameraSettings()
        {
            if (mainCamera != null)
            {
                mainCamera.fieldOfView = FieldOfView;
            }
        }

        private void ApplyDisplaySettings()
        {
            if (nightSkyboxController != null)
            {
                nightSkyboxController.SetBrightnessMultiplier(Brightness);
            }

            if (!IsWebGL)
            {
                Screen.fullScreen = IsFullscreen;
            }
        }

        private void ApplyPerformanceSettings()
        {
            // 1. VSync & Target FPS Cap (WebGL uses browser requestAnimationFrame pacing)
            if (IsWebGL)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
            }
            else
            {
                QualitySettings.vSyncCount = IsVSyncEnabled ? 1 : 0;
                int targetFps = FpsLimitValues[Mathf.Clamp(FpsLimitIndex, 0, FpsLimitValues.Length - 1)];
                Application.targetFrameRate = IsVSyncEnabled ? -1 : targetFps;
            }

            // 2. Live FPS Counter Overlay
            EnsureFpsCounterOverlay();
            if (fpsCanvasObj != null)
            {
                fpsCanvasObj.SetActive(ShowFpsCounter);
            }

            // 3. URP Render Scale & Shadow Distance
            // On WebGL, keep URP renderScale at user setting (default 1.0) so URP renders directly to the WebGL swapchain
            // without an extra offscreen RenderTexture + FinalBlit pass; canvas resolution is already scaled via index.html DPR 0.75.
            UniversalRenderPipelineAsset urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset
                                               ?? GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.renderScale = RenderScale;
                if (IsWebGL)
                {
                    urp.supportsHDR = false;
                    urp.shadowDistance = 0f;
                }
                else
                {
                    urp.shadowDistance = ShadowQuality switch
                    {
                        0 => 0f,
                        1 => 15f,
                        2 => 28f,
                        _ => 50f
                    };
                }
            }

            // 4. Realtime Shadow Mode on Shadow-Casting Scene Lights
            if (cachedShadowLights != null)
            {
                LightShadows mode = ShadowQuality switch
                {
                    0 => LightShadows.None,
                    1 => LightShadows.Hard,
                    _ => LightShadows.Soft
                };
                for (int i = 0; i < cachedShadowLights.Length; i++)
                {
                    if (cachedShadowLights[i] != null)
                    {
                        cachedShadowLights[i].shadows = mode;
                    }
                }
            }

            // 5. Camera Anti-Aliasing & Post-Processing
            AntialiasingMode aaMode = AntiAliasing switch
            {
                0 => AntialiasingMode.None,
                1 => AntialiasingMode.FastApproximateAntialiasing,
                _ => AntialiasingMode.SubpixelMorphologicalAntiAliasing
            };

            Camera[] allCams = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allCams.Length; i++)
            {
                UniversalAdditionalCameraData camData = allCams[i].GetComponent<UniversalAdditionalCameraData>();
                if (camData != null)
                {
                    camData.antialiasing = aaMode;
                    camData.renderPostProcessing = PostProcessingEnabled;
                }
            }

            if (globalPostVolume != null)
            {
                globalPostVolume.enabled = PostProcessingEnabled;
            }

            // 6. Atmospheric Particles & Lamp Flicker Overhead
            if (atmosphereParticlesRoot != null)
            {
                atmosphereParticlesRoot.SetActive(ParticleFxEnabled);
            }

            if (cachedLampFlickers != null)
            {
                for (int i = 0; i < cachedLampFlickers.Length; i++)
                {
                    if (cachedLampFlickers[i] != null)
                    {
                        cachedLampFlickers[i].enabled = ParticleFxEnabled;
                    }
                }
            }
        }

        private void OptimizeSceneForWebGL()
        {
            // 1. รวม Static Batches ของโครงสร้างฉากที่ไม่เคลื่อนที่ ลด Draw Calls จากหลักร้อยลงเหลือไม่กี่ชุด
            string[] staticEnvRoots =
            {
                "MainRoad_Asphalt",
                "RoadCurbs_And_Props",
                "VillageEntrance_ArchAndFence",
                "VillageInterior_Houses",
                "NightTrees_Group"
            };
            for (int i = 0; i < staticEnvRoots.Length; i++)
            {
                GameObject rootObj = GameObject.Find(staticEnvRoots[i]);
                if (rootObj != null)
                {
                    StaticBatchingUtility.Combine(rootObj);
                }
            }

            // 2. ปิด Cast/Receive Shadows บน MeshRenderer ทั้งฉากใน WebGL
            MeshRenderer[] allRenderers = FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                if (allRenderers[i] != null)
                {
                    allRenderers[i].shadowCastingMode = ShadowCastingMode.Off;
                    allRenderers[i].receiveShadows = false;
                }
            }

            // 3. ปิด Real-time SpotLight + Volumetric Shaft ของเสาไฟระยะไกล (z < -26 หรือ z > 20) แต่ยังเปิดหลอดไฟให้เห็นวิวครบ
            GameObject lampsRoot = GameObject.Find("StreetLamps_Group");
            if (lampsRoot != null)
            {
                Transform lampsTr = lampsRoot.transform;
                for (int i = 0; i < lampsTr.childCount; i++)
                {
                    Transform lamp = lampsTr.GetChild(i);
                    bool isDistant = lamp.position.z < -26f || lamp.position.z > 20f;
                    Light[] lampLights = lamp.GetComponentsInChildren<Light>(true);
                    for (int l = 0; l < lampLights.Length; l++)
                    {
                        if (lampLights[l] == null) continue;
                        if (isDistant)
                        {
                            lampLights[l].enabled = false;
                        }
                        else
                        {
                            lampLights[l].shadows = LightShadows.None;
                            lampLights[l].range *= 0.82f;
                        }
                    }

                    if (isDistant)
                    {
                        Transform shaft = lamp.Find("Lamp_SpotLight/LampVolumetricShaft");
                        if (shaft != null)
                        {
                            shaft.gameObject.SetActive(false);
                        }
                    }
                }
            }
        }

        private void SaveToPrefs()
        {
            try
            {
                PlayerPrefs.SetFloat(PrefMasterVol, MasterVolume);
                PlayerPrefs.SetFloat(PrefBgmVol, BgmVolume);
                PlayerPrefs.SetFloat(PrefSfxVol, SfxVolume);
                PlayerPrefs.SetFloat(PrefMouseSens, MouseSensitivityScale);
                PlayerPrefs.SetInt(PrefInvertY, InvertMouseY ? 1 : 0);
                PlayerPrefs.SetFloat(PrefFov, FieldOfView);
                PlayerPrefs.SetInt(PrefCamShake, CameraShakeEnabled ? 1 : 0);
                PlayerPrefs.SetFloat(PrefBrightness, Brightness);
                PlayerPrefs.SetInt(PrefFullscreen, IsFullscreen ? 1 : 0);
                PlayerPrefs.SetInt(PrefVSync, IsVSyncEnabled ? 1 : 0);

                PlayerPrefs.SetInt(PrefFpsLimitIdx, FpsLimitIndex);
                PlayerPrefs.SetInt(PrefShowFps, ShowFpsCounter ? 1 : 0);
                PlayerPrefs.SetFloat(PrefRenderScale, RenderScale);
                PlayerPrefs.SetInt(PrefShadowQual, ShadowQuality);
                PlayerPrefs.SetInt(PrefAntiAlias, AntiAliasing);
                PlayerPrefs.SetInt(PrefPostProcess, PostProcessingEnabled ? 1 : 0);
                PlayerPrefs.SetInt(PrefParticleFx, ParticleFxEnabled ? 1 : 0);
                PlayerPrefs.Save();
            }
            catch (Exception)
            {
                // Ignore blocked storage in incognito or restricted browser iframes.
            }
        }
    }
}
