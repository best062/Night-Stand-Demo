using NightStand.Data;
using UnityEngine;

namespace NightStand.Core
{
    /// <summary>
    /// สร้างเอฟเฟกต์ไฟเสาถนนสั่นไหวและกะพริบเบาๆ ตามระดับความตึงเครียดของ Wave (Wave 2 - Wave 3)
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
            float t = Time.time + noiseSeedOffset;

            // แรงดันไฟแกว่งเบาๆ ตลอดคืน
            float subtleHum = 0.96f + 0.04f * Mathf.PerlinNoise(t * 2.5f, 0.5f);
            float mult = subtleHum;

            if (wave >= GameWave.Wave2)
            {
                if (flickerBurstTimer > 0f)
                {
                    flickerBurstTimer -= Time.deltaTime;
                    float n = Mathf.PerlinNoise(t * 24f, noiseSeedOffset);
                    float minDip = wave == GameWave.Wave3 ? 0.12f : 0.45f;
                    mult = n < 0.42f ? minDip : subtleHum;
                }
                else
                {
                    nextBurstCountdown -= Time.deltaTime;
                    if (nextBurstCountdown <= 0f)
                    {
                        flickerBurstTimer = wave == GameWave.Wave3
                            ? Random.Range(0.25f, 0.75f)
                            : Random.Range(0.12f, 0.35f);
                        nextBurstCountdown = wave == GameWave.Wave3
                            ? Random.Range(4.5f, 11f)
                            : Random.Range(9f, 18f);
                    }
                }
            }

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
