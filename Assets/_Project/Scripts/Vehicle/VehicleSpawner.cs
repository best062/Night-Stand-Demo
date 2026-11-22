using System.Collections;
using System.Collections.Generic;
using NightStand.Core;
using NightStand.Data;
using UnityEngine;

namespace NightStand.Vehicle
{
    /// <summary>
    /// ระบบสุ่มและสร้างคิวรถยนต์ (Object Spawn) ตามน้ำหนักโอกาสและ Wave ปัจจุบัน
    /// </summary>
    public class VehicleSpawner : MonoBehaviour
    {
        [Header("Prefab & Spawn Points")]
        [SerializeField] private VehicleController vehiclePrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform gateStopPoint;
        [Tooltip("จุดจอดรอคิวด้านหลังรถคันหน้า (จอดรอได้สูงสุด 1 คัน)")]
        [SerializeField] private Transform queueWaitPoint;

        [Header("Waiting Car Behind Probability (Per 20 In-Game Mins)")]
        [SerializeField, Range(0f, 100f)] private float wave1WaitCarChancePercent = 1f;
        [SerializeField, Range(0f, 100f)] private float wave2WaitCarChancePercent = 10f;
        [SerializeField, Range(0f, 100f)] private float wave3WaitCarChancePercent = 25f;

        [Header("Vehicle Data Pool")]
        [SerializeField] private List<VehicleDataSO> vehiclePool = new List<VehicleDataSO>();

        [Header("Spawn Probabilities (Relative Weights)")]
        [Tooltip("โอกาสออก Normal_Valid (ควรสูงที่สุด)")]
        [SerializeField, Min(0f)] private float normalValidWeight = 60f;

        [Tooltip("โอกาสออก Anomaly (รองลงมาตาม Wave)")]
        [SerializeField, Min(0f)] private float anomalyWeight = 30f;

        [Tooltip("โอกาสออก Normal_Invalid (น้อยที่สุด)")]
        [SerializeField, Min(0f)] private float normalInvalidWeight = 10f;

        [Header("Timing & Queue (Randomized Rest Interval Between Cars)")]
        [SerializeField] private bool spawnOnStart = true;
        [Tooltip("เวลาพักขั้นต่ำก่อนที่รถคันถัดไปจะขับเข้ามา (วินาทีจริง) กรณีไม่มีรถจอดรอคิวต่อท้าย")]
        [SerializeField, Min(1f)] private float minRestDelayBetweenVehicles = 5.0f;
        [Tooltip("เวลาพักสูงสุดก่อนที่รถคันถัดไปจะขับเข้ามา (วินาทีจริง) เพื่อให้ผู้เล่นมีจังหวะพักตรวจเอกสาร/ทำเควสต์")]
        [SerializeField, Min(2f)] private float maxRestDelayBetweenVehicles = 13.0f;
        [SerializeField, Min(1)] private int queueBufferSize = 3;
        [Tooltip("หากเปิดไว้ ลูกบ้าน Normal_Valid แต่ละคนจะผ่านเข้าหมู่บ้านได้แค่ 1 ครั้ง (คันเดียว)")]
        [SerializeField] private bool allowEachValidResidentOnce = true;

        [Header("Dependencies")]
        [SerializeField] private TimeWaveManager timeWaveManager;
        [SerializeField] private ShiftTerminalBox shiftTerminalBox;

        public VehicleController CurrentVehicle { get; private set; }
        public VehicleController WaitingBehindVehicle { get; private set; }
        public int QueuedCount => vehicleQueue.Count;

        // [Data Structure: Queue<VehicleDataSO> - FIFO Vehicle Spawn Queue]
        // Stores upcoming vehicles in arrival order before spawning at the checkpoint.
        // Time Complexity: Enqueue O(1), Dequeue O(1)
        private readonly Queue<VehicleDataSO> vehicleQueue = new Queue<VehicleDataSO>();

        private Coroutine pendingSpawnCoroutine;
        private Transform fallbackQueueWaitPoint;
        private int lastEvaluatedTenMinuteBucket = -1;

        private void Awake()
        {
            if (timeWaveManager == null)
            {
                timeWaveManager = FindFirstObjectByType<TimeWaveManager>();
            }

            if (shiftTerminalBox == null)
            {
                shiftTerminalBox = FindFirstObjectByType<ShiftTerminalBox>();
            }

            if (queueWaitPoint == null && gateStopPoint != null)
            {
                GameObject waitPtObj = new GameObject("Runtime_Vehicle_QueueWaitPoint");
                waitPtObj.transform.position = gateStopPoint.position - gateStopPoint.forward * 7f;
                waitPtObj.transform.rotation = gateStopPoint.rotation;
                fallbackQueueWaitPoint = waitPtObj.transform;
                queueWaitPoint = fallbackQueueWaitPoint;
            }
        }

        private void OnEnable()
        {
            if (timeWaveManager != null)
            {
                timeWaveManager.OnShiftClockedIn += HandleShiftClockedIn;
                timeWaveManager.OnTimeUpdated += HandleInGameTimeUpdated;
            }
        }

        private void OnDisable()
        {
            if (timeWaveManager != null)
            {
                timeWaveManager.OnShiftClockedIn -= HandleShiftClockedIn;
                timeWaveManager.OnTimeUpdated -= HandleInGameTimeUpdated;
            }
        }

        private void Start()
        {
            EnqueueUpcomingVehicles(queueBufferSize);

            if (spawnOnStart && CanSpawn())
            {
                SpawnNextVehicle();
            }
        }

        private void HandleShiftClockedIn()
        {
            lastEvaluatedTenMinuteBucket = -1;
            if (CurrentVehicle == null)
            {
                SpawnNextVehicle();
            }
        }

        /// <summary>
        /// ทุกๆ 20 นาทีในเกม จะสุ่มโอกาส 1% (Wave 1) / 10% (Wave 2) / 25% (Wave 3)
        /// เพื่อให้มีรถขับมาจอดต่อท้ายรอเข้าตรวจได้สูงสุด 1 คัน
        /// </summary>
        private void HandleInGameTimeUpdated(int hour, int minute)
        {
            if (!CanSpawnWaitingCarBehind())
            {
                return;
            }

            int bucket = hour * 3 + (minute / 20);
            if (minute % 20 != 0 || bucket == lastEvaluatedTenMinuteBucket)
            {
                return;
            }

            lastEvaluatedTenMinuteBucket = bucket;

            GameWave currentWave = timeWaveManager != null ? timeWaveManager.CurrentWave : GameWave.Wave1;
            float chance = currentWave switch
            {
                GameWave.Wave1 => wave1WaitCarChancePercent,
                GameWave.Wave2 => wave2WaitCarChancePercent,
                GameWave.Wave3 => wave3WaitCarChancePercent,
                _ => wave1WaitCarChancePercent
            };

            if (Random.Range(0f, 100f) < chance)
            {
                SpawnWaitingCarBehind();
            }
        }

        /// <summary>
        /// เสกรถมาจอดต่อท้ายรอเข้าตรวจ (สูงสุด 1 คัน)
        /// </summary>
        public void SpawnWaitingCarBehind()
        {
            if (!CanSpawnWaitingCarBehind())
            {
                return;
            }

            if (vehicleQueue.Count == 0)
            {
                EnqueueUpcomingVehicles(queueBufferSize);
            }

            if (vehicleQueue.Count == 0)
            {
                return;
            }

            VehicleDataSO selectedData = vehicleQueue.Dequeue();
            EnqueueUpcomingVehicles(1);

            Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position;
            Quaternion rot = spawnPoint != null ? spawnPoint.rotation : transform.rotation;
            Transform waitStop = queueWaitPoint != null ? queueWaitPoint : gateStopPoint;

            VehicleController spawned = Instantiate(vehiclePrefab, pos, rot);
            WaitingBehindVehicle = spawned;
            WaitingBehindVehicle.OnVehicleExited += HandleVehicleExited;

            GameWave currentWave = timeWaveManager != null ? timeWaveManager.CurrentWave : GameWave.Wave1;
            WaitingBehindVehicle.Initialize(selectedData, waitStop, currentWave, startInWaitingQueue: true);
        }

        /// <summary>
        /// เรียกจาก GateController ทันทีที่รถคันหน้าขับพ้นไม้กั้นไปเต็มคันแล้ว
        /// - หากมีรถจอดรอคิวต่อท้ายอยู่ (WaitingBehindVehicle) ให้ขยับขึ้นมาเข้าจุดตรวจทันที
        /// - หากไม่มีรถจอดต่อท้าย จะรอจนรถคันหน้าขับออกจากฉากแล้วเว้นช่วงเวลาพัก (Rest Delay) ก่อนเสกคันถัดไป
        /// </summary>
        public void NotifyCurrentVehicleClearedGate(VehicleController clearedVehicle)
        {
            if (CurrentVehicle != clearedVehicle)
            {
                return;
            }

            if (WaitingBehindVehicle != null && IsShiftActiveForSpawning())
            {
                CurrentVehicle = WaitingBehindVehicle;
                WaitingBehindVehicle = null;
                CurrentVehicle.AdvanceFromQueueToGate(gateStopPoint);
            }
        }

        /// <summary>
        /// ส่งรถต้องสงสัยจาก Side Quest (ข้อมูลด่วนจากรัฐ) เข้าคิวรอตรวจ
        /// </summary>
        public void EnqueueSuspectVehicle(VehicleDataSO suspectVehicle)
        {
            if (suspectVehicle != null)
            {
                vehicleQueue.Enqueue(suspectVehicle);
            }
        }

        // [Operation: FIFO Enqueue O(1) per vehicle]
        public void EnqueueUpcomingVehicles(int count)
        {
            for (int i = 0; i < count; i++)
            {
                VehicleDataSO candidate = PickRandomVehicleData();
                if (candidate != null)
                {
                    vehicleQueue.Enqueue(candidate);
                }
            }
        }

        // [Operation: FIFO Dequeue O(1) when spawning the next vehicle to the gate]
        public void SpawnNextVehicle()
        {
            if (!CanSpawn())
            {
                return;
            }

            if (WaitingBehindVehicle != null)
            {
                CurrentVehicle = WaitingBehindVehicle;
                WaitingBehindVehicle = null;
                CurrentVehicle.AdvanceFromQueueToGate(gateStopPoint);
                return;
            }

            if (vehicleQueue.Count == 0)
            {
                EnqueueUpcomingVehicles(queueBufferSize);
            }

            if (vehicleQueue.Count == 0)
            {
                Debug.LogWarning("[VehicleSpawner] Vehicle Pool is empty! Add VehicleDataSO assets in Inspector.");
                return;
            }

            VehicleDataSO selectedData = vehicleQueue.Dequeue();
            EnqueueUpcomingVehicles(1);

            Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position;
            Quaternion rot = spawnPoint != null ? spawnPoint.rotation : transform.rotation;

            VehicleController spawned = Instantiate(vehiclePrefab, pos, rot);
            CurrentVehicle = spawned;
            CurrentVehicle.OnVehicleExited += HandleVehicleExited;

            GameWave currentWave = timeWaveManager != null ? timeWaveManager.CurrentWave : GameWave.Wave1;
            CurrentVehicle.Initialize(selectedData, gateStopPoint, currentWave);
        }

        public void AdminSpawnVehicleOfStatus(NPCStatus targetStatus)
        {
            if (vehiclePrefab == null || vehiclePool == null || vehiclePool.Count == 0)
            {
                return;
            }

            List<VehicleDataSO> matches = new List<VehicleDataSO>();
            foreach (VehicleDataSO data in vehiclePool)
            {
                if (data != null && data.NpcData != null && data.EffectiveStatus == targetStatus)
                {
                    matches.Add(data);
                }
            }

            if (matches.Count == 0)
            {
                Debug.LogWarning($"[VehicleSpawner] No vehicles found with status {targetStatus}.");
                return;
            }

            if (CurrentVehicle != null)
            {
                CurrentVehicle.OnVehicleExited -= HandleVehicleExited;
                Destroy(CurrentVehicle.gameObject);
                CurrentVehicle = null;
            }

            if (pendingSpawnCoroutine != null)
            {
                StopCoroutine(pendingSpawnCoroutine);
                pendingSpawnCoroutine = null;
            }

            VehicleDataSO chosen = matches[Random.Range(0, matches.Count)];
            Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position;
            Quaternion rot = spawnPoint != null ? spawnPoint.rotation : transform.rotation;

            VehicleController spawned = Instantiate(vehiclePrefab, pos, rot);
            CurrentVehicle = spawned;
            CurrentVehicle.OnVehicleExited += HandleVehicleExited;

            GameWave currentWave = timeWaveManager != null ? timeWaveManager.CurrentWave : GameWave.Wave1;
            CurrentVehicle.Initialize(chosen, gateStopPoint, currentWave);
        }

        private void HandleVehicleExited(VehicleController exitedVehicle)
        {
            if (exitedVehicle != null)
            {
                exitedVehicle.OnVehicleExited -= HandleVehicleExited;
            }

            if (WaitingBehindVehicle == exitedVehicle)
            {
                WaitingBehindVehicle = null;
                return;
            }

            if (CurrentVehicle == exitedVehicle)
            {
                CurrentVehicle = null;
                AdvanceWaitingCarOrScheduleNext();
            }
        }

        private void AdvanceWaitingCarOrScheduleNext()
        {
            if (pendingSpawnCoroutine != null)
            {
                StopCoroutine(pendingSpawnCoroutine);
                pendingSpawnCoroutine = null;
            }

            // หากมีรถจอดรอคิวอยู่ด้านหลัง ให้ขยับขึ้นมาเข้าจุดตรวจทันทีที่คันหน้าพ้นไป
            if (WaitingBehindVehicle != null && IsShiftActiveForSpawning())
            {
                CurrentVehicle = WaitingBehindVehicle;
                WaitingBehindVehicle = null;
                CurrentVehicle.AdvanceFromQueueToGate(gateStopPoint);
                return;
            }

            if (CanSpawn())
            {
                pendingSpawnCoroutine = StartCoroutine(SpawnAfterDelay());
            }
        }

        private IEnumerator SpawnAfterDelay()
        {
            float minDelay = Mathf.Min(minRestDelayBetweenVehicles, maxRestDelayBetweenVehicles);
            float maxDelay = Mathf.Max(minRestDelayBetweenVehicles, maxRestDelayBetweenVehicles);
            float randomRestTime = Random.Range(minDelay, maxDelay);
            yield return new WaitForSeconds(randomRestTime);
            pendingSpawnCoroutine = null;
            SpawnNextVehicle();
        }

        private bool CanSpawn()
        {
            if (vehiclePrefab == null || CurrentVehicle != null)
            {
                return false;
            }

            return IsShiftActiveForSpawning();
        }

        private bool CanSpawnWaitingCarBehind()
        {
            if (vehiclePrefab == null || CurrentVehicle == null || WaitingBehindVehicle != null)
            {
                return false;
            }

            return IsShiftActiveForSpawning();
        }

        private bool IsShiftActiveForSpawning()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
            {
                return false;
            }

            // ล็อกไม่ให้รถเกิดเด็ดขาดจนกว่าจะตอกบัตรเข้างานเสร็จสิ้น (เช็กทั้ง TimeWaveManager และ ShiftTerminalBox)
            if (timeWaveManager != null &&
                (!timeWaveManager.HasClockedInForShift ||
                 timeWaveManager.IsPreShift ||
                 timeWaveManager.IsWaitingForClockIn ||
                 timeWaveManager.IsWaitingForClockOut ||
                 timeWaveManager.HasShiftEnded))
            {
                return false;
            }

            if (shiftTerminalBox != null && !shiftTerminalBox.HasCompletedClockIn)
            {
                return false;
            }

            return true;
        }

        private VehicleDataSO PickRandomVehicleData()
        {
            if (vehiclePool == null || vehiclePool.Count == 0)
            {
                return null;
            }

            GameWave currentWave = timeWaveManager != null ? timeWaveManager.CurrentWave : GameWave.Wave1;

            List<VehicleDataSO> validNormals = new List<VehicleDataSO>();
            List<VehicleDataSO> invalidNormals = new List<VehicleDataSO>();
            List<VehicleDataSO> waveAnomalies = new List<VehicleDataSO>();

            foreach (VehicleDataSO data in vehiclePool)
            {
                if (data == null || data.NpcData == null)
                {
                    continue;
                }

                switch (data.EffectiveStatus)
                {
                    case NPCStatus.Normal_Valid:
                        if (allowEachValidResidentOnce &&
                            ResidentDatabase.Instance != null &&
                            ResidentDatabase.Instance.IsDoppelganger(data.FrontLicensePlate))
                        {
                            // ลูกบ้านคนนี้เข้าไปแล้ว ห้ามสุ่มตัวจริงซ้ำอีก (เหลือแค่ตัวปลอม/Anomaly)
                            break;
                        }
                        validNormals.Add(data);
                        break;
                    case NPCStatus.Normal_Invalid:
                        invalidNormals.Add(data);
                        break;
                    case NPCStatus.Anomaly:
                        AnomalyDataSO anomaly = data.EffectiveAnomalyData;
                        if (anomaly == null || (int)anomaly.AppearWave <= (int)currentWave)
                        {
                            waveAnomalies.Add(data);
                        }
                        break;
                }
            }

            float wValid = validNormals.Count > 0 ? normalValidWeight : 0f;
            float wAnomaly = waveAnomalies.Count > 0 ? anomalyWeight : 0f;
            float wInvalid = invalidNormals.Count > 0 ? normalInvalidWeight : 0f;
            float totalWeight = wValid + wAnomaly + wInvalid;

            if (totalWeight <= 0f)
            {
                return vehiclePool[Random.Range(0, vehiclePool.Count)];
            }

            float roll = Random.Range(0f, totalWeight);

            if (roll < wValid)
            {
                return validNormals[Random.Range(0, validNormals.Count)];
            }

            if (roll < wValid + wAnomaly)
            {
                return waveAnomalies[Random.Range(0, waveAnomalies.Count)];
            }

            return invalidNormals[Random.Range(0, invalidNormals.Count)];
        }
    }
}
