using System;
using NightStand.Core;
using NightStand.Data;
using NightStand.Items;
using TMPro;
using UnityEngine;

namespace NightStand.Vehicle
{
    public enum VehicleState
    {
        ApproachingQueue,
        WaitingInQueue,
        Approaching,
        WaitingAtGate,
        PassingThrough,
        TurningBack,
        Exited
    }

    /// <summary>
    /// ควบคุมการเคลื่อนที่ของรถแต่ละคัน ข้อมูล VehicleDataSO และจุด Waypoint บนตัวรถ
    /// </summary>
    public class VehicleController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private float stoppingDistance = 0.1f;
        [Tooltip("ระยะทางที่รถต้องขับพ้นจากจุดจอดตรวจเพื่อให้ท้ายรถพ้นไม้กั้นเต็มคัน")]
        [SerializeField] private float clearBarrierDistance = 6.5f;

        [Header("Optional Visuals")]
        [SerializeField] private Renderer[] bodyRenderers;
        [SerializeField] private TMP_Text frontPlateText;
        [SerializeField] private TMP_Text rearPlateText;

        [Header("Anomaly Visual Props (Optional)")]
        [SerializeField] private GameObject driverVisual;
        [SerializeField] private GameObject stowawayVisual;
        [SerializeField] private GameObject hitAndRunVisual;
        [SerializeField] private GameObject mimicSlimeVisual;
        [SerializeField] private GameObject trunkBloodVisual;
        [SerializeField] private GameObject clawMarksVisual;
        [SerializeField] private GameObject redHeadlightsVisual;
        [SerializeField] private GameObject driverHandoutPassVisual;

        public event Action<VehicleController> OnArrivedAtGate;
        public event Action<VehicleController> OnClearedBarrierGate;
        public event Action<VehicleController> OnVehicleExited;

        public VehicleDataSO VehicleData { get; private set; }
        public VehicleState CurrentState { get; private set; } = VehicleState.Approaching;
        public bool HasDriverHandedPass { get; private set; }
        public bool HasReturnedPassToDriver { get; private set; }
        public bool HasClearedBarrier { get; private set; }
        public bool CanGateProcessDecision => HasDriverHandedPass && HasReturnedPassToDriver;

        // [Data Structure: Array (VehicleWaypoint[]) - Fixed-Size Inspection Waypoints]
        // Stores all 4 inspection points around the vehicle (Front, DriverWindow, BackSeat, Trunk).
        // Time Complexity: RefreshWaypoints O(n) where n = number of waypoints on the vehicle (n = 4)
        private VehicleWaypoint[] waypoints;
        private TimeWaveManager timeWaveManager;
        private Vector3 targetPosition;
        private Vector3 passStartPosition;

        private void Awake()
        {
            waypoints = GetComponentsInChildren<VehicleWaypoint>(true);
            timeWaveManager = FindFirstObjectByType<TimeWaveManager>();
        }

        private void OnEnable()
        {
            if (timeWaveManager != null)
            {
                timeWaveManager.OnWaveChanged += HandleWaveChanged;
            }
        }

        private void OnDisable()
        {
            if (timeWaveManager != null)
            {
                timeWaveManager.OnWaveChanged -= HandleWaveChanged;
            }
        }

        private void Update()
        {
            if (CurrentState == VehicleState.WaitingAtGate ||
                CurrentState == VehicleState.WaitingInQueue ||
                CurrentState == VehicleState.Exited)
            {
                return;
            }

            transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);

            if (CurrentState == VehicleState.PassingThrough && !HasClearedBarrier)
            {
                if (Vector3.Distance(passStartPosition, transform.position) >= clearBarrierDistance)
                {
                    HasClearedBarrier = true;
                    OnClearedBarrierGate?.Invoke(this);
                }
            }

            if (Vector3.Distance(transform.position, targetPosition) <= stoppingDistance)
            {
                transform.position = targetPosition;
                HandleReachedDestination();
            }
        }

        public void Initialize(VehicleDataSO data, Transform gateStopPoint, GameWave currentWave, bool startInWaitingQueue = false)
        {
            VehicleData = data;
            CurrentState = startInWaitingQueue ? VehicleState.ApproachingQueue : VehicleState.Approaching;
            HasDriverHandedPass = false;
            HasReturnedPassToDriver = false;
            HasClearedBarrier = false;
            targetPosition = gateStopPoint != null ? gateStopPoint.position : transform.position;

            if (driverHandoutPassVisual != null)
            {
                driverHandoutPassVisual.SetActive(false);
            }

            if (!startInWaitingQueue)
            {
                DocumentInteractable.ActiveDeskVehiclePass?.SetPassOnDesk(false);
            }

            ApplyVisualData(data);
            RefreshWaypoints(currentWave, isVehicleWaiting: false);
        }

        /// <summary>
        /// สั่งให้รถที่จอดรอคิวอยู่ด้านหลัง ขยับขึ้นมาเข้าจุดตรวจหน้าป้อมยาม
        /// </summary>
        public void AdvanceFromQueueToGate(Transform gateStopPoint)
        {
            CurrentState = VehicleState.Approaching;
            HasDriverHandedPass = false;
            HasReturnedPassToDriver = false;
            HasClearedBarrier = false;
            targetPosition = gateStopPoint != null ? gateStopPoint.position : transform.position;
            DocumentInteractable.ActiveDeskVehiclePass?.SetPassOnDesk(false);
            RefreshWaypoints(GetCurrentWave(), isVehicleWaiting: false);
        }

        public void AllowPass(Transform exitPoint)
        {
            if (CurrentState != VehicleState.WaitingAtGate)
            {
                return;
            }

            CurrentState = VehicleState.PassingThrough;
            HasClearedBarrier = false;
            passStartPosition = transform.position;
            targetPosition = exitPoint != null ? exitPoint.position : transform.position + transform.forward * 20f;
            RefreshWaypoints(GetCurrentWave(), isVehicleWaiting: false);
        }

        public void DenyEntry(Transform returnPoint)
        {
            if (CurrentState != VehicleState.WaitingAtGate)
            {
                return;
            }

            CurrentState = VehicleState.TurningBack;
            targetPosition = returnPoint != null ? returnPoint.position : transform.position - transform.forward * 20f;
            RefreshWaypoints(GetCurrentWave(), isVehicleWaiting: false);
        }

        /// <summary>
        /// รับบัตรผ่านจากมือคนขับมาวางบนโต๊ะป้อมยาม
        /// </summary>
        public void TakePassFromDriver()
        {
            if (CurrentState != VehicleState.WaitingAtGate || HasDriverHandedPass)
            {
                return;
            }

            HasDriverHandedPass = true;
            if (driverHandoutPassVisual != null)
            {
                driverHandoutPassVisual.SetActive(false);
            }

            DocumentInteractable.ActiveDeskVehiclePass?.SetPassOnDesk(true);
        }

        /// <summary>
        /// คืนบัตรผ่านให้คนขับก่อนกดเปิด/ปิดไม้กั้น
        /// </summary>
        public void ReturnPassToDriver()
        {
            if (CurrentState != VehicleState.WaitingAtGate || !HasDriverHandedPass || HasReturnedPassToDriver)
            {
                return;
            }

            HasReturnedPassToDriver = true;
            DocumentInteractable.ActiveDeskVehiclePass?.SetPassOnDesk(false);
        }

        /// <summary>
        /// ลบรถออกจากฉากทันทีหลังจากถูก Eliminator กำจัด (เพื่อแจ้ง VehicleSpawner ให้เรียกรถคันถัดไป)
        /// </summary>
        public void EliminateAndRemove()
        {
            if (CurrentState == VehicleState.Exited)
            {
                return;
            }

            CurrentState = VehicleState.Exited;
            DocumentInteractable.ActiveDeskVehiclePass?.SetPassOnDesk(false);
            RefreshWaypoints(GetCurrentWave(), isVehicleWaiting: false);
            OnVehicleExited?.Invoke(this);
            Destroy(gameObject);
        }

        private void HandleReachedDestination()
        {
            if (CurrentState == VehicleState.ApproachingQueue)
            {
                CurrentState = VehicleState.WaitingInQueue;
                RefreshWaypoints(GetCurrentWave(), isVehicleWaiting: false);
            }
            else if (CurrentState == VehicleState.Approaching)
            {
                CurrentState = VehicleState.WaitingAtGate;
                if (driverHandoutPassVisual != null)
                {
                    driverHandoutPassVisual.SetActive(true);
                }
                RefreshWaypoints(GetCurrentWave(), isVehicleWaiting: true);
                OnArrivedAtGate?.Invoke(this);
            }
            else if (CurrentState == VehicleState.PassingThrough || CurrentState == VehicleState.TurningBack)
            {
                if (CurrentState == VehicleState.PassingThrough && !HasClearedBarrier)
                {
                    HasClearedBarrier = true;
                    OnClearedBarrierGate?.Invoke(this);
                }
                CurrentState = VehicleState.Exited;
                OnVehicleExited?.Invoke(this);
                Destroy(gameObject);
            }
        }

        private void HandleWaveChanged(GameWave newWave)
        {
            if (CurrentState == VehicleState.WaitingAtGate)
            {
                RefreshWaypoints(newWave, isVehicleWaiting: true);
            }
        }

        private void RefreshWaypoints(GameWave wave, bool isVehicleWaiting)
        {
            if (waypoints == null)
            {
                return;
            }

            foreach (VehicleWaypoint wp in waypoints)
            {
                if (wp != null)
                {
                    wp.UpdateVisibility(wave, isVehicleWaiting);
                }
            }
        }

        private void ApplyVisualData(VehicleDataSO data)
        {
            if (data == null)
            {
                return;
            }

            if (bodyRenderers != null)
            {
                foreach (Renderer rend in bodyRenderers)
                {
                    if (rend != null)
                    {
                        rend.material.color = data.VehicleColor;
                    }
                }
            }

            if (frontPlateText != null)
            {
                frontPlateText.text = data.FrontLicensePlate;
            }

            if (rearPlateText != null)
            {
                rearPlateText.text = data.RearLicensePlate;
            }

            ApplyAnomalyVisuals(data);
        }

        private void ApplyAnomalyVisuals(VehicleDataSO data)
        {
            AnomalyDataSO effectiveAnomaly = data.EffectiveAnomalyData;
            string anomalyName = data.IsAnomalyVehicle && effectiveAnomaly != null
                ? effectiveAnomaly.AnomalyName ?? string.Empty
                : string.Empty;

            bool isGhostDriver = anomalyName.IndexOf("Ghost", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isStowaway = anomalyName.IndexOf("Stowaway", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isHitAndRun = anomalyName.IndexOf("Hit", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isMimic = anomalyName.IndexOf("Mimic", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isTrunkBlood = anomalyName.IndexOf("Trunk", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isClawMarks = anomalyName.IndexOf("Beast", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               anomalyName.IndexOf("Claw", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isRedHeadlights = anomalyName.IndexOf("Headlight", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   anomalyName.IndexOf("Possessed", StringComparison.OrdinalIgnoreCase) >= 0;

            if (driverVisual != null) driverVisual.SetActive(!isGhostDriver);
            if (stowawayVisual != null) stowawayVisual.SetActive(isStowaway);
            if (hitAndRunVisual != null) hitAndRunVisual.SetActive(isHitAndRun);
            if (mimicSlimeVisual != null) mimicSlimeVisual.SetActive(isMimic);
            if (trunkBloodVisual != null) trunkBloodVisual.SetActive(isTrunkBlood);
            if (clawMarksVisual != null) clawMarksVisual.SetActive(isClawMarks);
            if (redHeadlightsVisual != null) redHeadlightsVisual.SetActive(isRedHeadlights);
        }

        private GameWave GetCurrentWave()
        {
            return timeWaveManager != null ? timeWaveManager.CurrentWave : GameWave.Wave1;
        }
    }
}
