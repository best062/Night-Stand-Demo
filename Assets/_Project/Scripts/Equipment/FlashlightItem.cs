using UnityEngine;

namespace NightStand.Equipment
{
    /// <summary>
    /// ไฟฉายสืบสวนสไตล์ Detective Noir:
    /// - มีจุดโฟกัสตรงกลางคมชัด (Tight Hotspot) และวงแสงสลัวรอบนอก (Soft Outer Spill)
    /// - มีกรวยลำแสงพุ่งแหวกหมอก (Volumetric Beam Mesh) ที่หดระยะหยุดตามพื้นผิวที่ส่องชนจริง
    /// - ปรับหรี่ความจ้าอัตโนมัติเมื่อส่องจ่อระยะใกล้ (ป้ายทะเบียน/กระจกรถ) ไม่ให้ขาวจ้าแสบตา
    /// </summary>
    public class FlashlightItem : EquipmentItemBase
    {
        [Header("Flashlight Components")]
        [SerializeField] private Light spotLight;
        [SerializeField] private Transform volumetricBeamTransform;
        [SerializeField] private Renderer lensGlowRenderer;
        [SerializeField] private bool startTurnedOn = false;

        [Header("Noir Beam & Adaptive Dimming")]
        [SerializeField] private float baseIntensity = 23.4f;
        [SerializeField] private float closeRangeMinFactor = 0.65f;
        [SerializeField] private float closeDimDistance = 1.6f;
        [SerializeField] private float maxVolumetricLength = 9.0f;
        [SerializeField] private float handSwayDegrees = 0.45f;

        [Header("Audio (Optional)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip toggleClip;

        public bool IsOn { get; private set; }

        private ItemInspectorController itemInspector;
        private Vector3 baseBeamScale = new Vector3(1f, 1f, 8.5f);
        private Quaternion baseSpotLocalRot = Quaternion.identity;
        private float currentIntensity;
        private float targetIntensity;
        private float targetBeamLen;
        private float rayTimer;

        private void Awake()
        {
            if (spotLight == null)
            {
                spotLight = GetComponentInChildren<Light>(true);
            }

            if (volumetricBeamTransform == null)
            {
                Transform found = transform.Find("VolumetricBeam");
                if (found == null && spotLight != null)
                {
                    found = spotLight.transform.Find("VolumetricBeam");
                }
                volumetricBeamTransform = found;
            }

            if (spotLight != null)
            {
                if (spotLight.intensity > 0.1f)
                {
                    // รองรับฉากเดิมที่เคยตั้งไว้ 36 ให้ลดลง 35% เหลือ 23.4 ทันทีโดยไม่ต้อง Generate ฉากใหม่ซ้ำ
                    baseIntensity = spotLight.intensity > 30f ? spotLight.intensity * 0.65f : spotLight.intensity;
                    spotLight.intensity = baseIntensity;
                }
                baseSpotLocalRot = spotLight.transform.localRotation;
            }

            if (volumetricBeamTransform != null)
            {
                baseBeamScale = volumetricBeamTransform.localScale;
                if (baseBeamScale.z > 0.5f)
                {
                    maxVolumetricLength = baseBeamScale.z;
                }
            }

            itemInspector = GetComponentInParent<ItemInspectorController>();
            currentIntensity = baseIntensity;
            targetIntensity = baseIntensity;
            targetBeamLen = maxVolumetricLength;

            SetLightState(startTurnedOn, playSound: false);
        }

        private void Update()
        {
            if (!IsOn || spotLight == null)
            {
                return;
            }

            bool inspecting = itemInspector != null && (itemInspector.Is360Inspecting || itemInspector.IsFlourishing);

            // ตรวจวัดระยะพื้นผิวตรงหน้า 25 ครั้ง/วินาที เพื่อหรี่แสงระยะใกล้และตัดความยาวลำแสงหมอกไม่ให้ทะลุกำแพง/ตัวรถ
            rayTimer -= Time.deltaTime;
            if (rayTimer <= 0f)
            {
                rayTimer = 0.04f;
                UpdateAdaptiveDistanceCheck(inspecting);
            }

            currentIntensity = Mathf.Lerp(currentIntensity, targetIntensity, 14f * Time.deltaTime);
            spotLight.intensity = currentIntensity;

            if (volumetricBeamTransform != null)
            {
                if (inspecting)
                {
                    if (volumetricBeamTransform.gameObject.activeSelf)
                    {
                        volumetricBeamTransform.gameObject.SetActive(false);
                    }
                }
                else
                {
                    if (!volumetricBeamTransform.gameObject.activeSelf)
                    {
                        volumetricBeamTransform.gameObject.SetActive(true);
                    }

                    Vector3 s = volumetricBeamTransform.localScale;
                    float nextZ = Mathf.Lerp(s.z, targetBeamLen, 18f * Time.deltaTime);
                    float xyRatio = Mathf.Clamp(nextZ / Mathf.Max(1f, maxVolumetricLength), 0.22f, 1f);
                    volumetricBeamTransform.localScale = new Vector3(
                        baseBeamScale.x * xyRatio,
                        baseBeamScale.y * xyRatio,
                        nextZ
                    );
                }
            }

            // อาการขยับมือเบาๆ แบบสมจริงเมื่อถือไฟฉายเดินสืบสวน
            if (!inspecting && handSwayDegrees > 0.01f)
            {
                float t = Time.time;
                float swayX = Mathf.Sin(t * 1.65f) * handSwayDegrees + (Mathf.PerlinNoise(t * 2.3f, 1.7f) - 0.5f) * handSwayDegrees;
                float swayY = Mathf.Cos(t * 1.25f) * (handSwayDegrees * 0.85f);
                spotLight.transform.localRotation = baseSpotLocalRot * Quaternion.Euler(swayX, swayY, 0f);
            }
            else
            {
                spotLight.transform.localRotation = baseSpotLocalRot;
            }
        }

        private void UpdateAdaptiveDistanceCheck(bool inspecting)
        {
            if (inspecting)
            {
                targetIntensity = baseIntensity * 0.25f;
                targetBeamLen = 0.5f;
                return;
            }

            Ray ray = new Ray(spotLight.transform.position, spotLight.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, maxVolumetricLength, ~0, QueryTriggerInteraction.Ignore))
            {
                float d = hit.distance;
                float dimT = Mathf.Clamp01((d - 0.45f) / Mathf.Max(0.5f, closeDimDistance - 0.45f));
                targetIntensity = baseIntensity * Mathf.Lerp(closeRangeMinFactor, 1f, Mathf.SmoothStep(0f, 1f, dimT));
                targetBeamLen = Mathf.Clamp(d * 0.96f, 0.38f, maxVolumetricLength);
            }
            else
            {
                targetIntensity = baseIntensity;
                targetBeamLen = maxVolumetricLength;
            }
        }

        public override void OnUnequip()
        {
            SetLightState(false, playSound: false);
            base.OnUnequip();
        }

        public override bool TryUse()
        {
            SetLightState(!IsOn, playSound: true);
            return true;
        }

        private void SetLightState(bool on, bool playSound)
        {
            IsOn = on;

            if (spotLight != null)
            {
                spotLight.enabled = on;
            }

            if (volumetricBeamTransform != null)
            {
                volumetricBeamTransform.gameObject.SetActive(on);
            }

            if (lensGlowRenderer != null)
            {
                lensGlowRenderer.enabled = on;
            }

            if (playSound && audioSource != null && toggleClip != null)
            {
                audioSource.PlayOneShot(toggleClip);
            }
        }
    }
}
