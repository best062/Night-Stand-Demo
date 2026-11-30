using System;
using NightStand.Core;
using NightStand.Data;
using NightStand.Equipment;
using NightStand.UI;
using UnityEngine;

namespace NightStand.Vehicle
{
    public enum VehicleWaypointType
    {
        Front,
        DriverWindow,
        BackSeat,
        Trunk
    }

    /// <summary>
    /// จุดตรวจบนตัวรถ พร้อมระบบแสดง/ซ่อนกรอบนำสายตา (Marker) แบบ Dynamic
    /// และให้ตัวผู้เล่นพูดวิเคราะห์สิ่งที่มองเห็นขึ้นบนหน้าจอ (PlayerMonologueUI) เมื่อกดตรวจสอบ
    /// </summary>
    public class VehicleWaypoint : MonoBehaviour, IInteractable
    {
        [Header("Waypoint Config")]
        [SerializeField] private VehicleWaypointType waypointType = VehicleWaypointType.Front;

        [Tooltip("จุดพื้นฐานจะแสดงเฉพาะ 2 ชม.แรกของกะ (18:00 - 19:59 น.)")]
        [SerializeField] private bool isBasicWaypoint = true;

        [Tooltip("Wave ที่จุดตรวจใหม่นี้จะปลดล็อกและแสดงกรอบนำสายตาเฉพาะคันแรกสุดของ Wave นั้น")]
        [SerializeField] private GameWave unlockWave = GameWave.Wave2;

        [Header("Visual Marker")]
        [SerializeField] private GameObject markerVisual;
        [SerializeField] private bool billboardToCamera = true;

        private VehicleController ownerVehicle;
        private Collider waypointCollider;
        private Camera mainCamera;

        public VehicleWaypointType WaypointType => waypointType;

        public string InteractionPrompt => $"Inspect {GetDisplayLabel()}";

        private void Awake()
        {
            ownerVehicle = GetComponentInParent<VehicleController>();
            waypointCollider = GetComponent<Collider>();
            mainCamera = Camera.main;

            if (markerVisual != null)
            {
                markerVisual.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (!billboardToCamera || markerVisual == null || !markerVisual.activeSelf)
            {
                return;
            }

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            if (mainCamera != null)
            {
                markerVisual.transform.LookAt(
                    markerVisual.transform.position + mainCamera.transform.forward,
                    mainCamera.transform.up
                );
            }
        }

        /// <summary>
        /// อัปเดตการแสดงผลกรอบนำสายตา:
        /// - จุดพื้นฐาน (Wave 1): แสดงเฉพาะช่วง 2 ชั่วโมงแรกของกะ (18:00 - 19:59 น.) เท่านั้น
        /// - จุดตรวจปลดล็อกใหม่ (เช่น เบาะหลัง/ท้ายรถ): แสดงเฉพาะรถคันแรกสุดของ Wave ที่ปลดล็อกเท่านั้น
        /// </summary>
        public void UpdateVisibility(GameWave currentWave, bool isVehicleWaiting, int currentHour = 18, bool isFirstVehicleOfCurrentWave = false)
        {
            bool isUnlockedForInspect = isBasicWaypoint || (int)currentWave >= (int)unlockWave;
            if (waypointCollider != null)
            {
                waypointCollider.enabled = isVehicleWaiting && isUnlockedForInspect;
            }

            if (markerVisual == null)
            {
                return;
            }

            if (!isVehicleWaiting)
            {
                markerVisual.SetActive(false);
                return;
            }

            bool shouldShowMarker;
            if (isBasicWaypoint)
            {
                shouldShowMarker = currentWave == GameWave.Wave1 && currentHour >= 18 && currentHour < 20;
            }
            else
            {
                shouldShowMarker = currentWave == unlockWave && isFirstVehicleOfCurrentWave;
            }

            markerVisual.SetActive(shouldShowMarker);
        }

        public void Interact(GameObject interactor)
        {
            if (ownerVehicle == null || ownerVehicle.VehicleData == null)
            {
                return;
            }

            VehicleDataSO data = ownerVehicle.VehicleData;
            NPCDataSO npc = data.NpcData;
            AnomalyDataSO effAnom = data.EffectiveAnomalyData;
            string anomName = (data.IsAnomalyVehicle && effAnom != null && !string.IsNullOrEmpty(effAnom.AnomalyName))
                ? effAnom.AnomalyName
                : string.Empty;

            string spokenLine = BuildGuardInspectionLine(data, npc, anomName);
            PlayerMonologueUI.Speak(spokenLine, duration: 4.8f);
            Debug.Log($"[Inspect {GetDisplayLabel()}] {spokenLine}");
        }

        private string BuildGuardInspectionLine(VehicleDataSO data, NPCDataSO npc, string anomName)
        {
            switch (waypointType)
            {
                case VehicleWaypointType.Front:
                {
                    string baseInfo = $"Front plate reads {data.FrontLicensePlate}... {data.VehicleColorName} {data.VehicleModel}.";

                    if (anomName.IndexOf("Hit", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return $"{baseInfo} Hold on... fresh dark bloodstains smeared across the front bumper!";
                    }

                    if (anomName.IndexOf("Headlight", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        anomName.IndexOf("Possessed", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return $"{baseInfo} Wait... why are both headlights glowing crimson red?!";
                    }

                    if (anomName.IndexOf("Cult", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return $"{baseInfo} Strange... both headlights are stone-cold off in the middle of the night.";
                    }

                    return $"{baseInfo} Bumper and headlights look clean.";
                }

                case VehicleWaypointType.DriverWindow:
                {
                    if (anomName.IndexOf("Ghost", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return "What the hell... nobody's sitting in the driver's seat! Only radio static!";
                    }

                    if (anomName.IndexOf("Mimic", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return "Ugh... thick black slime is oozing down the side of the driver's door.";
                    }

                    if (anomName.IndexOf("Beast", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        anomName.IndexOf("Claw", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return "Deep claw gouges ripped straight into the door panel... that's not road rash.";
                    }

                    if (anomName.IndexOf("Bio", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return "Driver's coughing up dark fluid... something's terribly wrong here.";
                    }

                    string driverName = npc != null && !string.IsNullOrWhiteSpace(npc.NpcName) ? npc.NpcName : "Driver";
                    return $"{driverName} at the wheel. Looks calm enough—better talk and cross-check their story.";
                }

                case VehicleWaypointType.BackSeat:
                {
                    bool hasStowaway = anomName.IndexOf("Stowaway", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (hasStowaway)
                    {
                        FlashlightItem flash = FindFirstObjectByType<FlashlightItem>();
                        bool lightOn = flash != null && flash.gameObject.activeInHierarchy && flash.IsOn;
                        return lightOn
                            ? "Wait a second... there's a dark figure crouching right behind the driver's seat!!"
                            : "Pretty dark behind the rear glass... wait, is someone hunched down on the floor?! Let me shine my flashlight.";
                    }

                    return "Back seat's completely empty. Looks normal enough back here.";
                }

                case VehicleWaypointType.Trunk:
                {
                    string rearPlateInfo = $"Rear plate reads {data.RearLicensePlate}.";
                    bool hasBloodLeak = anomName.IndexOf("Trunk", StringComparison.OrdinalIgnoreCase) >= 0;

                    if (ownerVehicle.IsTrunkOpen)
                    {
                        if (hasBloodLeak)
                        {
                            return $"{rearPlateInfo} Dear God... there's a bound, blood-soaked bag stuffed in the trunk!";
                        }

                        return $"{rearPlateInfo} Trunk interior's clean—nothing suspicious inside.";
                    }

                    if (hasBloodLeak)
                    {
                        return $"{rearPlateInfo} Wait... dark red liquid is dripping out from under the locked trunk lid!";
                    }

                    return $"{rearPlateInfo} Trunk latch is locked—looks normal from the outside, or I can unlock it with my Key [2].";
                }

                default:
                    return "Looks normal.";
            }
        }

        private string GetDisplayLabel()
        {
            return waypointType switch
            {
                VehicleWaypointType.Front => "Front / Plate",
                VehicleWaypointType.DriverWindow => "Driver Window",
                VehicleWaypointType.BackSeat => "Back Seat",
                VehicleWaypointType.Trunk => "Trunk / Rear Plate",
                _ => "Vehicle"
            };
        }
    }
}
