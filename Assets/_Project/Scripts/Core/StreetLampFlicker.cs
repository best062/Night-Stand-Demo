using NightStand.Data;
using UnityEngine;

namespace NightStand.Core
{
    /// <summary>
    /// สร้างเอฟเฟกต์ไฟเสาถนนสั่นไหวและกะพริบเบาๆ ตามระดับความตึงเครียดของ Wave (Wave 2 - Wave 3)
    /// Optimize: จำกัดความถี่อัปเดตและข้ามการแก้ MaterialPropertyBlock ในช่วงไฟนิ่ง เพื่อรักษา SRP Batcher
    /// </summary>
    public class StreetLampFlicker : MonoBehaviour
    {
        [SerializeField] private Light targetLight;
        [SerializeField] private Renderer bulbRenderer;
        [SerializeField] private Color baseEmissionColor = new Color(1f, 0.82f, 0.48f) * 3.2f;
        [SerializeField] private float noiseSeedOffset = 13.7f;

        private TimeWaveManager timeWaveManager;
        private MaterialPropertyBlock propBlock;
        private float baseLightIntensity = 9f;
        private float flickerBurstTimer;
        private float nextBurstCountdown = 8f;
        private float stepTimer;
        private float lastAppliedMult = -1f;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            if (targetLight == null)
            {
                targetLight = GetComponentInChildren<Light>();
            }

            if (targetLight != null)
            {
                baseLightIntensity = targetLight.intensity;
            }

            propBlock = new MaterialPropertyBlock();
            timeWaveManager = FindFirstObjectByType<TimeWaveManager>();
            nextBurstCountdown = Random.Range(5f, 12f);
        }

        private void Update()
        {
            if (targetLight == null)
            {
                return;
            }

            GameWave wave = timeWaveManager != null ? timeWaveManager.CurrentWave : GameWave.Wave1;

            // Wave 1 ไฟนิ่งสนิท ไม่ต้องยิง PropertyBlock หรืออัปเดต Light Intensity ทุกเฟรม
            if (wave == GameWave.Wave1)
            {
                if (Mathf.Abs(lastAppliedMult - 1f) > 0.01f)
                {
                    ApplyMultiplier(1f);
                }
                return;
            }

            stepTimer -= Time.deltaTime;
            if (stepTimer > 0f && flickerBurstTimer <= 0f)
            {
                return;
            }
            stepTimer = 0.045f; // ~22 Hz

            float mult = 1f;
            if (flickerBurstTimer > 0f)
            {
                flickerBurstTimer -= Time.deltaTime;
                float n = Mathf.PerlinNoise((Time.time + noiseSeedOffset) * 24f, noiseSeedOffset);
                float minDip = wave == GameWave.Wave3 ? 0.14f : 0.48f;
                mult = n < 0.42f ? minDip : 1f;
            }
            else
            {
                nextBurstCountdown -= 0.045f;
                if (nextBurstCountdown <= 0f)
                {
                    flickerBurstTimer = wave == GameWave.Wave3
                        ? Random.Range(0.22f, 0.65f)
                        : Random.Range(0.12f, 0.30f);
                    nextBurstCountdown = wave == GameWave.Wave3
                        ? Random.Range(5.5f, 12f)
                        : Random.Range(10f, 18f);
                }
            }

            if (Mathf.Abs(mult - lastAppliedMult) > 0.02f)
            {
                ApplyMultiplier(mult);
            }
        }

        private void ApplyMultiplier(float mult)
        {
            lastAppliedMult = mult;
            targetLight.intensity = baseLightIntensity * mult;

            if (bulbRenderer != null)
            {
                bulbRenderer.GetPropertyBlock(propBlock);
                propBlock.SetColor(EmissionColorId, baseEmissionColor * mult);
                bulbRenderer.SetPropertyBlock(propBlock);
            }
        }
    }
}
