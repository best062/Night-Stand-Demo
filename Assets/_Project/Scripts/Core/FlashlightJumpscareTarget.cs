using NightStand.Data;
using NightStand.Equipment;
using NightStand.Vehicle;
using UnityEngine;

namespace NightStand.Core
{
    /// <summary>
    /// ติดบนจุดซ่อนตัวของ Anomaly (เช่น เบาะหลัง Stowaway) เมื่อผู้เล่นส่องไฟฉายโดนใน Wave 2-3 จะทริกเกอร์ Jumpscare เบาๆ
    /// </summary>
    public class FlashlightJumpscareTarget : MonoBehaviour
    {
        [Header("Condition")]
        [SerializeField] private GameWave minWave = GameWave.Wave2;
        [SerializeField] private bool onlyWhenAnomalyVehicle = true;
        [SerializeField] private float triggerDistance = 4.5f;
        [SerializeField, Range(5f, 60f)] private float beamHalfAngle = 22f;

        [Header("Jumpscare (Rare & Subtle - Stowaway Only)")]
        [SerializeField] private AudioClip scareClip;
        [SerializeField] private float shakeDuration = 0.24f;
        [SerializeField] private float shakeIntensity = 0.032f;
        [SerializeField, Range(0f, 1f)] private float triggerProbability = 0.35f;

        private VehicleController vehicleController;
        private TimeWaveManager timeWaveManager;
        private FlashlightItem flashlight;
        private bool hasTriggered;

        private void Awake()
        {
            vehicleController = GetComponentInParent<VehicleController>();
            timeWaveManager = FindFirstObjectByType<TimeWaveManager>();
        }

        private void Update()
        {
            if (hasTriggered || JumpscareManager.Instance == null)
            {
                return;
            }

            if (vehicleController != null)
            {
                if (vehicleController.CurrentState != VehicleState.WaitingAtGate)
                {
                    return;
                }

                if (onlyWhenAnomalyVehicle)
                {
                    if (vehicleController.VehicleData == null || !vehicleController.VehicleData.IsAnomalyVehicle)
                    {
                        return;
                    }

                    // ทำงานเฉพาะรถที่มีร่างซ่อนเบาะหลัง (Stowaway) จริงๆ เท่านั้น ไม่ให้ส่องเบาะหลังเช็ก Anomaly ทุกคันได้ฟรี
                    AnomalyDataSO effAnom = vehicleController.VehicleData.EffectiveAnomalyData;
                    string anomName = effAnom != null ? effAnom.AnomalyName : string.Empty;
                    if (string.IsNullOrEmpty(anomName) ||
                        anomName.IndexOf("Stowaway", System.StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        return;
                    }
                }
            }

            if (timeWaveManager != null && (int)timeWaveManager.CurrentWave < (int)minWave)
            {
                return;
            }

            if (flashlight == null)
            {
                flashlight = FindFirstObjectByType<FlashlightItem>();
                if (flashlight == null)
                {
                    return;
                }
            }

            if (!flashlight.gameObject.activeInHierarchy || !flashlight.IsOn)
            {
                return;
            }

            Transform lightTransform = flashlight.transform;
            Vector3 toTarget = transform.position - lightTransform.position;
            float distance = toTarget.magnitude;

            if (distance > triggerDistance)
            {
                return;
            }

            float angle = Vector3.Angle(lightTransform.forward, toTarget.normalized);
            if (angle <= beamHalfAngle)
            {
                hasTriggered = true;
                if (Random.value <= triggerProbability)
                {
                    JumpscareManager.Instance.TriggerJumpscare(scareClip, shakeDuration, shakeIntensity);
                }
            }
        }
    }
}
