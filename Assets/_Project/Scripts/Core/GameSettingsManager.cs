using System;
using System.Collections.Generic;
using NightStand.Player;
using UnityEngine;

namespace NightStand.Core
{
    /// <summary>
    /// จัดการค่า Settings ทั้งหมดของเกม (Audio, Controls/Camera, Display) พร้อมบันทึกลง PlayerPrefs อัตโนมัติ
    /// </summary>
    public class GameSettingsManager : MonoBehaviour
    {
        public static GameSettingsManager Instance { get; private set; }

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

        public const float DefaultMasterVolume = 0.85f;
        public const float DefaultBgmVolume = 0.75f;
        public const float DefaultSfxVolume = 0.90f;
        public const float DefaultMouseSensitivityScale = 1.0f; // 1.0x = 0.15 base sensitivity
        public const bool DefaultInvertMouseY = false;
        public const float DefaultFieldOfView = 65f;
        public const bool DefaultCameraShakeEnabled = true;
        public const float DefaultBrightness = 1.0f;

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
        public bool IsVSyncEnabled { get; private set; } = true;

        public event Action OnSettingsChanged;

        private float baseBgmVolume = 0.38f;
        private readonly Dictionary<AudioSource, float> baseSfxVolumes = new Dictionary<AudioSource, float>();
        private readonly List<AudioSource> staleSourcesBuffer = new List<AudioSource>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            ResolveSceneReferences();
            CacheSceneAudioSources();
            LoadFromPrefs();
        }

        private void Start()
        {
            ResolveSceneReferences();
            CacheSceneAudioSources();
            ApplyAllSettings();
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

        /// <summary>
        /// ลงทะเบียน AudioSource ที่ถูก Spawn ขึ้นมาระหว่างเล่น (เช่น เสียงเครื่องยนต์รถแต่ละคัน)
        /// </summary>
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

        public void LoadFromPrefs()
        {
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVol, DefaultMasterVolume));
            BgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBgmVol, DefaultBgmVolume));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVol, DefaultSfxVolume));
            MouseSensitivityScale = Mathf.Clamp(PlayerPrefs.GetFloat(PrefMouseSens, DefaultMouseSensitivityScale), 0.2f, 3.0f);
            InvertMouseY = PlayerPrefs.GetInt(PrefInvertY, DefaultInvertMouseY ? 1 : 0) == 1;
            FieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat(PrefFov, DefaultFieldOfView), 55f, 95f);
            CameraShakeEnabled = PlayerPrefs.GetInt(PrefCamShake, DefaultCameraShakeEnabled ? 1 : 0) == 1;
            Brightness = Mathf.Clamp(PlayerPrefs.GetFloat(PrefBrightness, DefaultBrightness), 0.5f, 2.0f);
            IsFullscreen = PlayerPrefs.GetInt(PrefFullscreen, Screen.fullScreen ? 1 : 0) == 1;
            IsVSyncEnabled = PlayerPrefs.GetInt(PrefVSync, QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;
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
            IsFullscreen = true;
            IsVSyncEnabled = true;

            SaveToPrefs();
            ApplyAllSettings();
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
            QualitySettings.vSyncCount = IsVSyncEnabled ? 1 : 0;
            OnSettingsChanged?.Invoke();
        }

        public void ApplyAllSettings()
        {
            ApplyAudioSettings();
            ApplyControlSettings();
            ApplyCameraSettings();
            ApplyDisplaySettings();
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

            Screen.fullScreen = IsFullscreen;
            QualitySettings.vSyncCount = IsVSyncEnabled ? 1 : 0;
        }

        private void SaveToPrefs()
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
            PlayerPrefs.Save();
        }
    }
}
