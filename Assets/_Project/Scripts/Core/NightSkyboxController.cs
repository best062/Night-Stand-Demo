using UnityEngine;

namespace NightStand.Core
{
    /// <summary>
    /// ปรับสี Skybox (Procedural), แสง Moonlight, Ambient Light และ Fog ให้มืดสนิทกดดันและเปลี่ยนไปตามเวลาในเกม (17:30 -> 06:00 น.)
    /// </summary>
    public class NightSkyboxController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TimeWaveManager timeWaveManager;
        [SerializeField] private Light directionalLight;
        [SerializeField] private Material proceduralSkyboxMaterial;

        [Header("Dusk (17:30 - 18:30 - Dark Twilight)")]
        [SerializeField] private Color duskSkyTint = new Color(0.14f, 0.07f, 0.11f);
        [SerializeField] private Color duskAmbient = new Color(0.042f, 0.032f, 0.052f);
        [SerializeField] private Color duskFog = new Color(0.025f, 0.018f, 0.032f);
        [SerializeField] private float duskExposure = 0.22f;

        [Header("Evening (20:00 - Wave 1 Dark Night)")]
        [SerializeField] private Color eveningSkyTint = new Color(0.02f, 0.025f, 0.055f);
        [SerializeField] private Color eveningAmbient = new Color(0.016f, 0.018f, 0.03f);
        [SerializeField] private Color eveningFog = new Color(0.008f, 0.01f, 0.018f);
        [SerializeField] private float eveningExposure = 0.08f;

        [Header("Deep Midnight (00:00 - 04:30 Wave 2-3 Pitch Black)")]
        [SerializeField] private Color midnightSkyTint = new Color(0.005f, 0.006f, 0.015f);
        [SerializeField] private Color midnightAmbient = new Color(0.006f, 0.007f, 0.012f);
        [SerializeField] private Color midnightFog = new Color(0.003f, 0.004f, 0.008f);
        [SerializeField] private float midnightExposure = 0.03f;

        [Header("Pre-Dawn (05:30 - 06:00 Faint Horizon)")]
        [SerializeField] private Color dawnSkyTint = new Color(0.09f, 0.10f, 0.17f);
        [SerializeField] private Color dawnAmbient = new Color(0.035f, 0.04f, 0.06f);
        [SerializeField] private Color dawnFog = new Color(0.02f, 0.025f, 0.04f);
        [SerializeField] private float dawnExposure = 0.16f;

        private Material runtimeSkyboxInstance;
        private float brightnessMultiplier = 1.0f;

        public void SetBrightnessMultiplier(float multiplier)
        {
            brightnessMultiplier = Mathf.Clamp(multiplier, 0.5f, 2.0f);
            ApplyEnvironmentForCurrentTime();
        }

        private void Awake()
        {
            if (timeWaveManager == null)
            {
                timeWaveManager = FindFirstObjectByType<TimeWaveManager>();
            }

            if (directionalLight == null)
            {
                directionalLight = RenderSettings.sun;
            }

            SetupRuntimeSkybox();
        }

        private void Start()
        {
            ApplyEnvironmentForCurrentTime();
        }

        private void Update()
        {
            ApplyEnvironmentForCurrentTime();
        }

        private void SetupRuntimeSkybox()
        {
            if (proceduralSkyboxMaterial != null)
            {
                runtimeSkyboxInstance = new Material(proceduralSkyboxMaterial);
            }
            else
            {
                Shader procShader = Shader.Find("Skybox/Procedural");
                if (procShader != null)
                {
                    runtimeSkyboxInstance = new Material(procShader);
                }
            }

            if (runtimeSkyboxInstance != null)
            {
                if (runtimeSkyboxInstance.HasProperty("_SunSize"))
                {
                    runtimeSkyboxInstance.SetFloat("_SunSize", 0.0f);
                }
                if (runtimeSkyboxInstance.HasProperty("_GroundColor"))
                {
                    runtimeSkyboxInstance.SetColor("_GroundColor", new Color(0.003f, 0.003f, 0.005f));
                }

                RenderSettings.skybox = runtimeSkyboxInstance;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.028f;
        }

        private void ApplyEnvironmentForCurrentTime()
        {
            if (timeWaveManager == null)
            {
                return;
            }

            int hour = timeWaveManager.CurrentHour;
            int minute = timeWaveManager.CurrentMinute;
            float totalMinutesFrom1730 = hour >= 17
                ? ((hour - 17) * 60f + minute - 30f)
                : ((hour + 7) * 60f + minute - 30f);

            float t = Mathf.Clamp01(totalMinutesFrom1730 / 750f);

            Color skyTint;
            Color ambient;
            Color fog;
            float exposure;
            float atmosphere;
            float lightIntensity;

            if (t < 0.16f) // 17:30 -> ~19:30 (Dark Dusk to Night)
            {
                float k = t / 0.16f;
                skyTint = Color.Lerp(duskSkyTint, eveningSkyTint, k);
                ambient = Color.Lerp(duskAmbient, eveningAmbient, k);
                fog = Color.Lerp(duskFog, eveningFog, k);
                exposure = Mathf.Lerp(duskExposure, eveningExposure, k);
                atmosphere = Mathf.Lerp(0.85f, 0.45f, k);
                lightIntensity = Mathf.Lerp(0.12f, 0.04f, k);
            }
            else if (t < 0.85f) // ~19:30 -> ~04:15 (Night to Pitch Black Midnight)
            {
                float k = (t - 0.16f) / 0.69f;
                skyTint = Color.Lerp(eveningSkyTint, midnightSkyTint, k);
                ambient = Color.Lerp(eveningAmbient, midnightAmbient, k);
                fog = Color.Lerp(eveningFog, midnightFog, k);
                exposure = Mathf.Lerp(eveningExposure, midnightExposure, k);
                atmosphere = Mathf.Lerp(0.45f, 0.25f, k);
                lightIntensity = Mathf.Lerp(0.04f, 0.01f, k);
            }
            else // ~04:15 -> 06:00 (Midnight to Faint Pre-Dawn)
            {
                float k = (t - 0.85f) / 0.15f;
                skyTint = Color.Lerp(midnightSkyTint, dawnSkyTint, k);
                ambient = Color.Lerp(midnightAmbient, dawnAmbient, k);
                fog = Color.Lerp(midnightFog, dawnFog, k);
                exposure = Mathf.Lerp(midnightExposure, dawnExposure, k);
                atmosphere = Mathf.Lerp(0.25f, 0.65f, k);
                lightIntensity = Mathf.Lerp(0.01f, 0.08f, k);
            }

            float bMult = brightnessMultiplier;
            float extraLift = bMult > 1f ? (bMult - 1f) * 0.045f : 0f;
            Color liftColor = new Color(extraLift * 0.85f, extraLift * 0.9f, extraLift);

            if (runtimeSkyboxInstance != null)
            {
                if (runtimeSkyboxInstance.HasProperty("_SkyTint")) runtimeSkyboxInstance.SetColor("_SkyTint", skyTint * bMult);
                if (runtimeSkyboxInstance.HasProperty("_Exposure")) runtimeSkyboxInstance.SetFloat("_Exposure", exposure * bMult);
                if (runtimeSkyboxInstance.HasProperty("_AtmosphereThickness")) runtimeSkyboxInstance.SetFloat("_AtmosphereThickness", atmosphere);
            }

            RenderSettings.ambientLight = (ambient * bMult) + liftColor;
            RenderSettings.fogColor = fog * Mathf.Lerp(1f, bMult, 0.5f);

            if (directionalLight != null)
            {
                directionalLight.intensity = lightIntensity * bMult;
                float pitch = Mathf.Lerp(12f, 60f, Mathf.Sin(t * Mathf.PI));
                directionalLight.transform.rotation = Quaternion.Euler(pitch, -35f + t * 50f, 0f);
            }
        }
    }
}
