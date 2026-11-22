using NightStand.Core;
using UnityEngine;

namespace NightStand.Core
{
    /// <summary>
    /// ปรับสี Skybox (Procedural), แสง Moonlight, Ambient Light และ Fog ให้เปลี่ยนไปตามเวลาในเกม (17:30 -> 06:00 น.)
    /// </summary>
    public class NightSkyboxController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TimeWaveManager timeWaveManager;
        [SerializeField] private Light directionalLight;
        [SerializeField] private Material proceduralSkyboxMaterial;

        [Header("Dusk (17:30 - 18:30)")]
        [SerializeField] private Color duskSkyTint = new Color(0.32f, 0.18f, 0.24f);
        [SerializeField] private Color duskAmbient = new Color(0.14f, 0.10f, 0.15f);
        [SerializeField] private Color duskFog = new Color(0.12f, 0.08f, 0.12f);
        [SerializeField] private float duskExposure = 0.55f;

        [Header("Evening (20:00 - Wave 1)")]
        [SerializeField] private Color eveningSkyTint = new Color(0.06f, 0.08f, 0.16f);
        [SerializeField] private Color eveningAmbient = new Color(0.06f, 0.07f, 0.11f);
        [SerializeField] private Color eveningFog = new Color(0.03f, 0.04f, 0.07f);
        [SerializeField] private float eveningExposure = 0.26f;

        [Header("Deep Midnight (00:00 - 04:00 Wave 2-3)")]
        [SerializeField] private Color midnightSkyTint = new Color(0.015f, 0.018f, 0.04f);
        [SerializeField] private Color midnightAmbient = new Color(0.025f, 0.03f, 0.05f);
        [SerializeField] private Color midnightFog = new Color(0.01f, 0.012f, 0.02f);
        [SerializeField] private float midnightExposure = 0.12f;

        [Header("Pre-Dawn (05:30 - 06:00)")]
        [SerializeField] private Color dawnSkyTint = new Color(0.24f, 0.26f, 0.38f);
        [SerializeField] private Color dawnAmbient = new Color(0.12f, 0.13f, 0.18f);
        [SerializeField] private Color dawnFog = new Color(0.10f, 0.11f, 0.16f);
        [SerializeField] private float dawnExposure = 0.45f;

        private Material runtimeSkyboxInstance;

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
                    runtimeSkyboxInstance.SetFloat("_SunSize", 0.02f);
                }
                if (runtimeSkyboxInstance.HasProperty("_GroundColor"))
                {
                    runtimeSkyboxInstance.SetColor("_GroundColor", new Color(0.02f, 0.02f, 0.03f));
                }

                RenderSettings.skybox = runtimeSkyboxInstance;
            }
        }

        private void ApplyEnvironmentForCurrentTime()
        {
            if (timeWaveManager == null)
            {
                return;
            }

            // แปลงเวลา 17:30 -> 06:00 (รวม 12.5 ชั่วโมง = 750 นาที) เป็นค่า 0.0 -> 1.0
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

            if (t < 0.22f) // 17:30 -> ~20:15 (Dusk to Evening)
            {
                float k = t / 0.22f;
                skyTint = Color.Lerp(duskSkyTint, eveningSkyTint, k);
                ambient = Color.Lerp(duskAmbient, eveningAmbient, k);
                fog = Color.Lerp(duskFog, eveningFog, k);
                exposure = Mathf.Lerp(duskExposure, eveningExposure, k);
                atmosphere = Mathf.Lerp(1.15f, 0.7f, k);
                lightIntensity = Mathf.Lerp(0.45f, 0.22f, k);
            }
            else if (t < 0.80f) // ~20:15 -> ~03:30 (Evening to Deep Midnight)
            {
                float k = (t - 0.22f) / 0.58f;
                skyTint = Color.Lerp(eveningSkyTint, midnightSkyTint, k);
                ambient = Color.Lerp(eveningAmbient, midnightAmbient, k);
                fog = Color.Lerp(eveningFog, midnightFog, k);
                exposure = Mathf.Lerp(eveningExposure, midnightExposure, k);
                atmosphere = Mathf.Lerp(0.7f, 0.35f, k);
                lightIntensity = Mathf.Lerp(0.22f, 0.12f, k);
            }
            else // ~03:30 -> 06:00 (Midnight to Pre-Dawn)
            {
                float k = (t - 0.80f) / 0.20f;
                skyTint = Color.Lerp(midnightSkyTint, dawnSkyTint, k);
                ambient = Color.Lerp(midnightAmbient, dawnAmbient, k);
                fog = Color.Lerp(midnightFog, dawnFog, k);
                exposure = Mathf.Lerp(midnightExposure, dawnExposure, k);
                atmosphere = Mathf.Lerp(0.35f, 0.95f, k);
                lightIntensity = Mathf.Lerp(0.12f, 0.4f, k);
            }

            if (runtimeSkyboxInstance != null)
            {
                if (runtimeSkyboxInstance.HasProperty("_SkyTint")) runtimeSkyboxInstance.SetColor("_SkyTint", skyTint);
                if (runtimeSkyboxInstance.HasProperty("_Exposure")) runtimeSkyboxInstance.SetFloat("_Exposure", exposure);
                if (runtimeSkyboxInstance.HasProperty("_AtmosphereThickness")) runtimeSkyboxInstance.SetFloat("_AtmosphereThickness", atmosphere);
            }

            RenderSettings.ambientLight = ambient;
            RenderSettings.fogColor = fog;

            if (directionalLight != null)
            {
                directionalLight.intensity = lightIntensity;
                float pitch = Mathf.Lerp(12f, 60f, Mathf.Sin(t * Mathf.PI));
                directionalLight.transform.rotation = Quaternion.Euler(pitch, -35f + t * 50f, 0f);
            }
        }
    }
}
