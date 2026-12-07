using UnityEngine;
using UnityEngine.Rendering;

namespace NightStand.Core
{
    /// <summary>
    /// ปรับบรรยากาศยามค่ำคืนสไตล์ Nordic Noir / Detective Thriller:
    /// เน้นมวลหมอกหนาตาโทนฟ้าเทาหม่น (Visible Misty Slate Fog) + แสงจันทร์ Trilight 3 ระดับ
    /// ให้มองเห็นชั้นหมอกปกคลุมถนน ต้นสน และบ้านเรือนอย่างชัดเจน พร้อมอัปเกรดพาร์ติเคิลหมอกลอยเรี่ยพื้นอัตโนมัติ
    /// </summary>
    public class NightSkyboxController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TimeWaveManager timeWaveManager;
        [SerializeField] private Light directionalLight;
        [SerializeField] private Material proceduralSkyboxMaterial;

        [Header("Dusk (17:30 - 18:30 - Soft Misty Twilight)")]
        [SerializeField] private Color duskSkyTint = new Color(0.14f, 0.195f, 0.255f);
        [SerializeField] private Color duskAmbientSky = new Color(0.095f, 0.130f, 0.170f);
        [SerializeField] private Color duskFog = new Color(0.115f, 0.160f, 0.208f);
        [SerializeField] private float duskExposure = 0.34f;

        [Header("Evening (20:00 - Wave 1 Balanced Slate Mist)")]
        [SerializeField] private Color eveningSkyTint = new Color(0.095f, 0.142f, 0.192f);
        [SerializeField] private Color eveningAmbientSky = new Color(0.068f, 0.096f, 0.128f);
        [SerializeField] private Color eveningFog = new Color(0.082f, 0.122f, 0.168f);
        [SerializeField] private float eveningExposure = 0.25f;

        [Header("Deep Midnight (00:00 - 04:30 Wave 2-3 Atmospheric Mist)")]
        [SerializeField] private Color midnightSkyTint = new Color(0.068f, 0.105f, 0.148f);
        [SerializeField] private Color midnightAmbientSky = new Color(0.048f, 0.070f, 0.098f);
        [SerializeField] private Color midnightFog = new Color(0.060f, 0.092f, 0.132f);
        [SerializeField] private float midnightExposure = 0.19f;

        [Header("Pre-Dawn (05:30 - 06:00 Pale Morning Mist)")]
        [SerializeField] private Color dawnSkyTint = new Color(0.15f, 0.205f, 0.270f);
        [SerializeField] private Color dawnAmbientSky = new Color(0.095f, 0.130f, 0.175f);
        [SerializeField] private Color dawnFog = new Color(0.125f, 0.172f, 0.222f);
        [SerializeField] private float dawnExposure = 0.32f;

        private static readonly int SkyTintId = Shader.PropertyToID("_SkyTint");
        private static readonly int GroundColorId = Shader.PropertyToID("_GroundColor");
        private static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        private static readonly int AtmosphereId = Shader.PropertyToID("_AtmosphereThickness");

        private Material runtimeSkyboxInstance;
        private Camera[] cachedCameras;
        private float brightnessMultiplier = 1.0f;
        private int lastAppliedHour = -1;
        private int lastAppliedMinute = -1;
        private bool hasSkyTintProp;
        private bool hasGroundColorProp;
        private bool hasExposureProp;
        private bool hasAtmosphereProp;

        public void SetBrightnessMultiplier(float multiplier)
        {
            brightnessMultiplier = Mathf.Clamp(multiplier, 0.5f, 2.0f);
            lastAppliedHour = -1;
            ApplyEnvironmentForCurrentTime(forceUpdate: true);
        }

        private void Awake()
        {
            UpgradeLegacySerializedFogPaletteIfNeeded();

            if (timeWaveManager == null)
            {
                timeWaveManager = FindFirstObjectByType<TimeWaveManager>();
            }

            if (directionalLight == null)
            {
                directionalLight = RenderSettings.sun;
            }

            if (directionalLight != null)
            {
                directionalLight.shadows = LightShadows.None;
                directionalLight.color = new Color(0.62f, 0.78f, 0.92f);
            }

            SetupRuntimeSkybox();
        }

        private void UpgradeLegacySerializedFogPaletteIfNeeded()
        {
            // ปรับจูนสีหมอกอัตโนมัติหาก Scene เดิมบันทึกค่าที่มืดเกินไป (< 0.12) หรือหนา/สว่างเกินไป (> 0.185)
            if (eveningFog.maxColorComponent < 0.12f || eveningFog.maxColorComponent > 0.185f)
            {
                duskSkyTint = new Color(0.14f, 0.195f, 0.255f);
                duskAmbientSky = new Color(0.095f, 0.130f, 0.170f);
                duskFog = new Color(0.115f, 0.160f, 0.208f);
                duskExposure = 0.34f;

                eveningSkyTint = new Color(0.095f, 0.142f, 0.192f);
                eveningAmbientSky = new Color(0.068f, 0.096f, 0.128f);
                eveningFog = new Color(0.082f, 0.122f, 0.168f);
                eveningExposure = 0.25f;

                midnightSkyTint = new Color(0.068f, 0.105f, 0.148f);
                midnightAmbientSky = new Color(0.048f, 0.070f, 0.098f);
                midnightFog = new Color(0.060f, 0.092f, 0.132f);
                midnightExposure = 0.19f;

                dawnSkyTint = new Color(0.15f, 0.205f, 0.270f);
                dawnAmbientSky = new Color(0.095f, 0.130f, 0.175f);
                dawnFog = new Color(0.125f, 0.172f, 0.222f);
                dawnExposure = 0.32f;
            }
        }

        private void OnEnable()
        {
            if (timeWaveManager != null)
            {
                timeWaveManager.OnTimeUpdated += HandleTimeUpdated;
            }
        }

        private void OnDisable()
        {
            if (timeWaveManager != null)
            {
                timeWaveManager.OnTimeUpdated -= HandleTimeUpdated;
            }
        }

        private void Start()
        {
            BoostExistingGroundFogIfPresent();
            ApplyEnvironmentForCurrentTime(forceUpdate: true);
        }

        private void HandleTimeUpdated(int hour, int minute)
        {
            ApplyEnvironmentForCurrentTime(forceUpdate: false);
        }

        private void SetupRuntimeSkybox()
        {
            cachedCameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            if (GameSettingsManager.IsWebGL)
            {
                // บน WebGL ข้าม Skybox/Procedural Shader ที่คำนวณ Rayleigh/Mie Scatter ทุกพิกเซล แล้วใช้ SolidColor กลืนกับสีหมอกแทน
                RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogDensity = 0.028f;
                return;
            }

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

                hasSkyTintProp = runtimeSkyboxInstance.HasProperty(SkyTintId);
                hasGroundColorProp = runtimeSkyboxInstance.HasProperty(GroundColorId);
                hasExposureProp = runtimeSkyboxInstance.HasProperty(ExposureId);
                hasAtmosphereProp = runtimeSkyboxInstance.HasProperty(AtmosphereId);

                RenderSettings.skybox = runtimeSkyboxInstance;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.028f;
        }

        /// <summary>
        /// ปรับสมดุลความโปร่งของพาร์ติเคิลหมอกในฉากให้อัตโนมัติ (และลด Overdraw บน WebGL โดยยังคงบรรยากาศหมอกครบถ้วน)
        /// </summary>
        private static void BoostExistingGroundFogIfPresent()
        {
            GameObject fxRoot = GameObject.Find("Atmosphere_Particles");
            if (fxRoot == null)
            {
                return;
            }

            bool isWebGL = GameSettingsManager.IsWebGL;

            Transform legacyMist = fxRoot.transform.Find("NightGround_RollingMist");
            if (legacyMist != null)
            {
                ParticleSystem ps = legacyMist.GetComponent<ParticleSystem>();
                if (ps != null)
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var main = ps.main;
                    main.maxParticles = isWebGL ? 24 : 65;
                    main.startSize = new ParticleSystem.MinMaxCurve(5.2f, 9.2f);
                    main.startColor = new Color(0.68f, 0.80f, 0.92f, isWebGL ? 0.12f : 0.10f);
                    var em = ps.emission;
                    em.rateOverTime = isWebGL ? 2.4f : 5.2f;
                    if (isWebGL)
                    {
                        ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
                        if (psr != null) psr.maxParticleSize = 0.28f;
                    }
                    ps.Play(true);
                }
            }

            Transform roadFog = fxRoot.transform.Find("Road_LowRollingFog");
            Transform forestFog = fxRoot.transform.Find("Forest_MidFogBanks");
            Transform motes = fxRoot.transform.Find("NightRoad_FloatingMotes");

            if (isWebGL)
            {
                OptimizeFogEmitterForWebGL(roadFog, 0.13f, 24, 2.4f, 0.28f);
                OptimizeFogEmitterForWebGL(forestFog, 0.085f, 16, 1.6f, 0.26f);

                if (motes != null)
                {
                    ParticleSystem motesPs = motes.GetComponent<ParticleSystem>();
                    if (motesPs != null)
                    {
                        motesPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                        var main = motesPs.main;
                        main.maxParticles = 30;
                        var em = motesPs.emission;
                        em.rateOverTime = 5f;
                        motesPs.Play(true);
                    }
                }
            }
            else
            {
                AdjustFogEmitterOpacity(roadFog, 0.11f, 65, 5.5f);
                AdjustFogEmitterOpacity(forestFog, 0.075f, 45, 3.4f);
            }
        }

        private static void OptimizeFogEmitterForWebGL(
            Transform target,
            float alpha,
            int maxParticles,
            float rateOverTime,
            float maxParticleScreenSize)
        {
            if (target == null) return;
            ParticleSystem ps = target.GetComponent<ParticleSystem>();
            if (ps == null) return;

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            Color c = main.startColor.color;
            c.a = alpha;
            main.startColor = c;
            main.maxParticles = maxParticles;

            var em = ps.emission;
            em.rateOverTime = rateOverTime;

            ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.maxParticleSize = maxParticleScreenSize;
            }

            ps.Play(true);
        }

        private static void AdjustFogEmitterOpacity(Transform target, float maxAlpha, int maxParticles, float rateOverTime)
        {
            if (target == null) return;
            ParticleSystem ps = target.GetComponent<ParticleSystem>();
            if (ps == null) return;

            var main = ps.main;
            Color c = main.startColor.color;
            if (c.a > maxAlpha + 0.01f)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                c.a = maxAlpha;
                main.startColor = c;
                main.maxParticles = maxParticles;
                var em = ps.emission;
                em.rateOverTime = rateOverTime;
                ps.Play(true);
            }
        }

        private void ApplyEnvironmentForCurrentTime(bool forceUpdate)
        {
            if (timeWaveManager == null)
            {
                return;
            }

            int hour = timeWaveManager.CurrentHour;
            int minute = timeWaveManager.CurrentMinute;
            if (!forceUpdate && hour == lastAppliedHour && minute == lastAppliedMinute)
            {
                return;
            }

            lastAppliedHour = hour;
            lastAppliedMinute = minute;

            float totalMinutesFrom1730 = hour >= 17
                ? ((hour - 17) * 60f + minute - 30f)
                : ((hour + 7) * 60f + minute - 30f);

            float t = Mathf.Clamp01(totalMinutesFrom1730 / 750f);

            Color skyTint;
            Color ambientSky;
            Color fog;
            float exposure;
            float atmosphere;
            float moonIntensity;
            float fogDens;

            if (t < 0.16f)
            {
                float k = t / 0.16f;
                skyTint = Color.Lerp(duskSkyTint, eveningSkyTint, k);
                ambientSky = Color.Lerp(duskAmbientSky, eveningAmbientSky, k);
                fog = Color.Lerp(duskFog, eveningFog, k);
                exposure = Mathf.Lerp(duskExposure, eveningExposure, k);
                atmosphere = Mathf.Lerp(1.12f, 0.92f, k);
                moonIntensity = Mathf.Lerp(0.18f, 0.12f, k);
                fogDens = Mathf.Lerp(0.026f, 0.030f, k);
            }
            else if (t < 0.85f)
            {
                float k = (t - 0.16f) / 0.69f;
                skyTint = Color.Lerp(eveningSkyTint, midnightSkyTint, k);
                ambientSky = Color.Lerp(eveningAmbientSky, midnightAmbientSky, k);
                fog = Color.Lerp(eveningFog, midnightFog, k);
                exposure = Mathf.Lerp(eveningExposure, midnightExposure, k);
                atmosphere = Mathf.Lerp(0.92f, 0.78f, k);
                moonIntensity = Mathf.Lerp(0.12f, 0.08f, k);
                fogDens = Mathf.Lerp(0.030f, 0.035f, k);
            }
            else
            {
                float k = (t - 0.85f) / 0.15f;
                skyTint = Color.Lerp(midnightSkyTint, dawnSkyTint, k);
                ambientSky = Color.Lerp(midnightAmbientSky, dawnAmbientSky, k);
                fog = Color.Lerp(midnightFog, dawnFog, k);
                exposure = Mathf.Lerp(midnightExposure, dawnExposure, k);
                atmosphere = Mathf.Lerp(0.78f, 1.08f, k);
                moonIntensity = Mathf.Lerp(0.08f, 0.16f, k);
                fogDens = Mathf.Lerp(0.035f, 0.027f, k);
            }

            float bMult = brightnessMultiplier;
            Color finalFog = fog * Mathf.Lerp(1f, bMult, 0.75f);
            Color finalSkyAmb = ambientSky * bMult;
            Color finalEquatorAmb = Color.Lerp(finalFog, finalSkyAmb, 0.55f);
            Color finalGroundAmb = finalSkyAmb * 0.28f;

            if (runtimeSkyboxInstance != null)
            {
                if (hasSkyTintProp) runtimeSkyboxInstance.SetColor(SkyTintId, skyTint * bMult);
                // ตั้งสีพื้นขอบฟ้าของ Skybox ให้กลืนเป็นเนื้อเดียวกับสีหมอก (ไร้รอยต่อเส้นขอบฟ้าแข็งๆ)
                if (hasGroundColorProp) runtimeSkyboxInstance.SetColor(GroundColorId, finalFog * 0.96f);
                if (hasExposureProp) runtimeSkyboxInstance.SetFloat(ExposureId, exposure * bMult);
                if (hasAtmosphereProp) runtimeSkyboxInstance.SetFloat(AtmosphereId, atmosphere);
            }
            else if (GameSettingsManager.IsWebGL && cachedCameras != null)
            {
                Color webSkyCol = Color.Lerp(finalFog, skyTint * bMult, 0.35f);
                for (int i = 0; i < cachedCameras.Length; i++)
                {
                    if (cachedCameras[i] != null)
                    {
                        cachedCameras[i].clearFlags = CameraClearFlags.SolidColor;
                        cachedCameras[i].backgroundColor = webSkyCol;
                    }
                }
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = finalSkyAmb;
            RenderSettings.ambientEquatorColor = finalEquatorAmb;
            RenderSettings.ambientGroundColor = finalGroundAmb;
            RenderSettings.fogColor = finalFog;
            RenderSettings.fogDensity = fogDens;

            if (directionalLight != null)
            {
                directionalLight.intensity = moonIntensity * bMult;
            }
        }
    }
}
