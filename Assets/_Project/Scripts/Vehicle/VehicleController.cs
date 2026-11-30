using System;
using System.Collections.Generic;
using NightStand.Core;
using NightStand.Data;
using NightStand.Items;
using NightStand.UI;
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
        ReversingToTurn,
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
        [SerializeField] private float reverseSpeed = 4.5f;
        [SerializeField] private float turnSteerSpeed = 7.5f;
        [SerializeField] private float gearShiftPauseSeconds = 0.25f;
        [SerializeField] private float stoppingDistance = 0.1f;
        [Tooltip("ระยะทางที่รถต้องขับพ้นจากจุดจอดตรวจเพื่อให้ท้ายรถพ้นไม้กั้นเต็มคัน")]
        [SerializeField] private float clearBarrierDistance = 6.5f;

        [Header("Optional Visuals")]
        [SerializeField] private Renderer[] bodyRenderers;
        [SerializeField] private TMP_Text frontPlateText;
        [SerializeField] private TMP_Text rearPlateText;
        [SerializeField] private GameObject reverseLightsVisual;

        [Header("Anomaly Visual Props (Optional)")]
        [SerializeField] private GameObject normalHeadlightsVisual;
        [SerializeField] private GameObject driverVisual;
        [SerializeField] private GameObject stowawayVisual;
        [SerializeField] private GameObject hitAndRunVisual;
        [SerializeField] private GameObject mimicSlimeVisual;
        [SerializeField] private GameObject trunkBloodVisual;
        [SerializeField] private GameObject clawMarksVisual;
        [SerializeField] private GameObject redHeadlightsVisual;
        [SerializeField] private GameObject driverHandoutPassVisual;

        [Header("Audio (Optional)")]
        [SerializeField] private AudioSource engineAudioSource;
        [SerializeField] private AudioSource hornAudioSource;
        [SerializeField] private AudioClip impatientHornClip;

        [Header("Impatient Waiting & Horn Balance")]
        [Tooltip("เวลารอในคิวด้านหลัง (Wave 1) ก่อนบีบแตรส่งสัญญาณความไม่พอใจครั้งแรก (วินาที)")]
        [SerializeField, Min(5f)] private float queueImpatientHonkDelaySeconds = 22f;
        [Tooltip("เวลาที่รถจอดหน้าป้อมแล้วถูกปล่อยให้รอนานโดยผู้เล่นยังไม่คุย/ยังไม่รับบัตร ก่อนบีบแตรเตือน (วินาที)")]
        [SerializeField, Min(8f)] private float gateIgnoredHonkDelaySeconds = 28f;
        [Tooltip("ระยะห่างการบีบแตรซ้ำหากยังไม่ได้รับการตรวจ (วินาที)")]
        [SerializeField, Min(6f)] private float repeatHonkIntervalSeconds = 14f;
        [SerializeField, Range(1, 5)] private int maxHonkBurstsPerWait = 4;

        [Header("Trunk Inspection (Unlocked with Key)")]
        [SerializeField] private Transform trunkLidPivot;
        [SerializeField] private GameObject trunkAnomalyCargoVisual;
        [SerializeField] private Vector3 trunkOpenLocalEuler = new Vector3(65f, 0f, 0f);
        [SerializeField] private float trunkOpenSpeed = 160f;

        public event Action<VehicleController> OnArrivedAtGate;
        public event Action<VehicleController> OnClearedBarrierGate;
        public event Action<VehicleController> OnVehicleExited;

        public VehicleDataSO VehicleData { get; private set; }
        public VehicleState CurrentState { get; private set; } = VehicleState.Approaching;
        public bool HasDriverHandedPass { get; private set; }
        public bool HasReturnedPassToDriver { get; private set; }
        public bool HasClearedBarrier { get; private set; }
        public bool IsTrunkOpen { get; private set; }
        public bool IsDriverAnnoyedFromWaiting { get; private set; }
        public bool WasKeptWaitingInQueue { get; private set; }
        public bool HasPlayerTalkedToDriver { get; private set; }
        public int HonkBurstCount { get; private set; }
        public float GateWaitElapsedSeconds => gateWaitElapsed;
        public bool CanGateProcessDecision => HasDriverHandedPass && HasReturnedPassToDriver;

        private static readonly string[] QueueAnnoyedOpenings =
        {
            "About damn time! What were you doing with that last car—conducting a whole life interview?!",
            "Seriously, guard?! I've been stuck behind that car breathing exhaust forever! Hurry up and check my pass!",
            "Do they pay you extra to stall the whole road?! My foot went numb waiting my turn back there!",
            "Finally! One lane and the slowest checkpoint on earth—stop wasting time and process me!",
            "Wake up in there! Leaving cars backed up in the dark at this hour is ridiculous!",
            "Tch... took you long enough to clear the idiot ahead of me. Just check my papers and open the barrier!"
        };

        private static readonly string[] GateIgnoredAnnoyedOpenings =
        {
            "Hello?! Anybody working tonight, or were you napping under the desk?! Check my pass already!",
            "I've been parked right outside your glass! Put down whatever you're doing and open the barrier!",
            "Are you blind or just ignoring drivers tonight?! Process my entry already!",
            "Hey! How long does someone have to sit at this gate before you even look out the window?!"
        };

        // [Data Structure: Array (VehicleWaypoint[]) - Fixed-Size Inspection Waypoints]
        // Stores all 4 inspection points around the vehicle (Front, DriverWindow, BackSeat, Trunk).
        // Time Complexity: RefreshWaypoints O(n) where n = number of waypoints on the vehicle (n = 4)
        private VehicleWaypoint[] waypoints;
        private Light[] headlightSpotLights;
        private float[] baseHeadlightIntensities;
        private TimeWaveManager timeWaveManager;
        private Vector3 targetPosition;
        private Vector3 passStartPosition;

        private static readonly HashSet<GameWave> wavesWithFirstCarMarkerShown = new HashSet<GameWave>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticWaypointTracker()
        {
            wavesWithFirstCarMarkerShown.Clear();
        }

        public static void ResetWaveFirstCarMarkersForNewShift()
        {
            wavesWithFirstCarMarkerShown.Clear();
        }

        private readonly HashSet<GameWave> claimedFirstCarWavesOnThisVehicle = new HashSet<GameWave>();
        private float queueWaitElapsed;
        private float gateWaitElapsed;
        private float nextHonkThresholdSeconds;
        private float headlightFlashTimer;
        private int chosenAnnoyedLineIndex = -1;
        private float hornBasePitch = 1f;

        private Vector3 reverseStartPosition;
        private Vector3 reverseTargetPosition;
        private Quaternion reverseStartRotation;
        private Quaternion reverseEndRotation;
        private float gearShiftTimer;
        private readonly List<Vector3> smoothTurnPath = new List<Vector3>();
        private int turnPathIndex;

        private void Awake()
        {
            waypoints = GetComponentsInChildren<VehicleWaypoint>(true);
            headlightSpotLights = GetComponentsInChildren<Light>(true);
            if (headlightSpotLights != null)
            {
                baseHeadlightIntensities = new float[headlightSpotLights.Length];
                for (int i = 0; i < headlightSpotLights.Length; i++)
                {
                    baseHeadlightIntensities[i] = headlightSpotLights[i] != null ? headlightSpotLights[i].intensity : 0f;
                }
            }

            timeWaveManager = FindFirstObjectByType<TimeWaveManager>();
            if (engineAudioSource == null)
            {
                engineAudioSource = GetComponent<AudioSource>();
            }

            if (hornAudioSource == null)
            {
                Transform existingHorn = transform.Find("HornAudio");
                if (existingHorn != null)
                {
                    hornAudioSource = existingHorn.GetComponent<AudioSource>();
                }

                if (hornAudioSource == null)
                {
                    GameObject hornObj = new GameObject("Runtime_HornAudio");
                    hornObj.transform.SetParent(transform, false);
                    hornObj.transform.localPosition = new Vector3(0f, 0.65f, 1.9f);
                    hornAudioSource = hornObj.AddComponent<AudioSource>();
                    hornAudioSource.playOnAwake = false;
                    hornAudioSource.loop = false;
                    hornAudioSource.spatialBlend = 0.82f;
                    hornAudioSource.rolloffMode = AudioRolloffMode.Linear;
                    hornAudioSource.minDistance = 5f;
                    hornAudioSource.maxDistance = 55f;
                    hornAudioSource.volume = 0.78f;
                }
            }
        }

        private void Start()
        {
            if (engineAudioSource != null)
            {
                GameSettingsManager.Instance?.RegisterSfxSource(engineAudioSource);
            }

            if (hornAudioSource != null)
            {
                GameSettingsManager.Instance?.RegisterSfxSource(hornAudioSource);
            }
        }

        private void OnEnable()
        {
            if (timeWaveManager != null)
            {
                timeWaveManager.OnWaveChanged += HandleWaveChanged;
                timeWaveManager.OnTimeUpdated += HandleTimeUpdated;
            }
        }

        private void OnDisable()
        {
            if (timeWaveManager != null)
            {
                timeWaveManager.OnWaveChanged -= HandleWaveChanged;
                timeWaveManager.OnTimeUpdated -= HandleTimeUpdated;
            }
        }

        private void Update()
        {
            if (trunkLidPivot != null)
            {
                Quaternion targetLidRot = Quaternion.Euler(IsTrunkOpen ? trunkOpenLocalEuler : Vector3.zero);
                trunkLidPivot.localRotation = Quaternion.RotateTowards(
                    trunkLidPivot.localRotation,
                    targetLidRot,
                    trunkOpenSpeed * Time.deltaTime
                );
            }

            UpdateHeadlightFlash();

            if (CurrentState == VehicleState.WaitingAtGate ||
                CurrentState == VehicleState.WaitingInQueue ||
                CurrentState == VehicleState.Exited)
            {
                if (engineAudioSource != null)
                {
                    engineAudioSource.pitch = Mathf.MoveTowards(engineAudioSource.pitch, 1.0f, 1.5f * Time.deltaTime);
                }

                UpdateImpatientWaitingBehavior();
                return;
            }

            if (engineAudioSource != null)
            {
                float targetPitch = CurrentState == VehicleState.ReversingToTurn ? 1.12f : 1.25f;
                engineAudioSource.pitch = Mathf.MoveTowards(engineAudioSource.pitch, targetPitch, 1.5f * Time.deltaTime);
            }

            if (CurrentState == VehicleState.ReversingToTurn)
            {
                UpdateReversingToTurn();
                return;
            }

            if (CurrentState == VehicleState.TurningBack && smoothTurnPath.Count > 0)
            {
                UpdateSmoothTurnaroundPath();
                return;
            }

            Vector3 moveDir = targetPosition - transform.position;
            moveDir.y = 0f;
            if (moveDir.sqrMagnitude > 0.01f)
            {
                Quaternion desiredRot = Quaternion.LookRotation(moveDir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, turnSteerSpeed * Time.deltaTime);
            }

            float distToTarget = Vector3.Distance(transform.position, targetPosition);
            float effectiveMoveSpeed = (CurrentState == VehicleState.Approaching && distToTarget > 15f)
                ? moveSpeed * 1.45f
                : moveSpeed;
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, effectiveMoveSpeed * Time.deltaTime);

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

        private void UpdateReversingToTurn()
        {
            if (gearShiftTimer > 0f)
            {
                gearShiftTimer -= Time.deltaTime;
                if (engineAudioSource != null)
                {
                    engineAudioSource.pitch = Mathf.MoveTowards(engineAudioSource.pitch, 1.0f, 3f * Time.deltaTime);
                }

                if (gearShiftTimer <= 0f)
                {
                    if (reverseLightsVisual != null) reverseLightsVisual.SetActive(false);
                    CurrentState = VehicleState.TurningBack;
                    turnPathIndex = 0;
                    if (smoothTurnPath.Count > 0)
                    {
                        targetPosition = smoothTurnPath[0];
                    }
                }
                return;
            }

            transform.position = Vector3.MoveTowards(transform.position, reverseTargetPosition, reverseSpeed * Time.deltaTime);

            float totalDist = Vector3.Distance(reverseStartPosition, reverseTargetPosition);
            float covered = Vector3.Distance(reverseStartPosition, transform.position);
            float t = totalDist > 0.01f ? Mathf.Clamp01(covered / totalDist) : 1f;
            // หักท้ายรถเล็กน้อยช่วงครึ่งหลังของการถอยเพื่อเตรียมเลี้ยวเข้าช่องกลับรถอย่างเป็นธรรมชาติ
            float steerT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.35f) / 0.65f));
            transform.rotation = Quaternion.Slerp(reverseStartRotation, reverseEndRotation, steerT);

            if (Vector3.Distance(transform.position, reverseTargetPosition) <= stoppingDistance)
            {
                transform.position = reverseTargetPosition;
                transform.rotation = reverseEndRotation;
                gearShiftTimer = gearShiftPauseSeconds;
            }
        }

        private void UpdateSmoothTurnaroundPath()
        {
            if (turnPathIndex >= smoothTurnPath.Count)
            {
                HandleReachedDestination();
                return;
            }

            Vector3 wp = smoothTurnPath[turnPathIndex];
            Vector3 toWp = wp - transform.position;
            toWp.y = 0f;

            // มองล่วงหน้า 1 จุดย่อยเพื่อให้การหมุนตัวรถตอนตีวงกลับรถเนียนสมูทไม่หักเหลี่ยม
            Vector3 lookTarget = (turnPathIndex + 1 < smoothTurnPath.Count && toWp.magnitude < 1.8f)
                ? smoothTurnPath[turnPathIndex + 1]
                : wp;
            Vector3 lookDir = lookTarget - transform.position;
            lookDir.y = 0f;

            if (lookDir.sqrMagnitude > 0.005f)
            {
                Quaternion desiredRot = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, turnSteerSpeed * Time.deltaTime);
            }

            bool isFinalStraight = turnPathIndex >= smoothTurnPath.Count - 2;
            float currentSpeed = isFinalStraight ? moveSpeed * 1.1f : moveSpeed * 0.88f;
            transform.position = Vector3.MoveTowards(transform.position, wp, currentSpeed * Time.deltaTime);

            float reachThreshold = (turnPathIndex == smoothTurnPath.Count - 1) ? stoppingDistance : 0.35f;
            if (Vector3.Distance(transform.position, wp) <= reachThreshold)
            {
                turnPathIndex++;
                if (turnPathIndex >= smoothTurnPath.Count)
                {
                    HandleReachedDestination();
                }
            }
        }

        public void Initialize(VehicleDataSO data, Transform gateStopPoint, GameWave currentWave, bool startInWaitingQueue = false)
        {
            VehicleData = data;
            CurrentState = startInWaitingQueue ? VehicleState.ApproachingQueue : VehicleState.Approaching;
            HasDriverHandedPass = false;
            HasReturnedPassToDriver = false;
            HasClearedBarrier = false;
            IsTrunkOpen = false;
            IsDriverAnnoyedFromWaiting = false;
            WasKeptWaitingInQueue = false;
            HasPlayerTalkedToDriver = false;
            HonkBurstCount = 0;
            queueWaitElapsed = 0f;
            gateWaitElapsed = 0f;
            headlightFlashTimer = 0f;
            chosenAnnoyedLineIndex = -1;
            hornBasePitch = ComputeVehicleHornPitch(data);
            targetPosition = gateStopPoint != null ? gateStopPoint.position : transform.position;

            if (trunkLidPivot != null) trunkLidPivot.localRotation = Quaternion.identity;
            if (trunkAnomalyCargoVisual != null) trunkAnomalyCargoVisual.SetActive(false);
            if (reverseLightsVisual != null) reverseLightsVisual.SetActive(false);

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
        /// สั่งให้รถที่จอดรอคิวอยู่ด้านหลัง ขยับขึ้นมาเข้าจุดตรวจหน้าป้อมยาม (คงสถานะความหงุดหงิดหากรอนานจนบีบแตรมาก่อนหน้า)
        /// </summary>
        public void AdvanceFromQueueToGate(Transform gateStopPoint)
        {
            CurrentState = VehicleState.Approaching;
            HasDriverHandedPass = false;
            HasReturnedPassToDriver = false;
            HasClearedBarrier = false;
            IsTrunkOpen = false;
            HasPlayerTalkedToDriver = false;
            gateWaitElapsed = 0f;
            targetPosition = gateStopPoint != null ? gateStopPoint.position : transform.position;

            if (trunkLidPivot != null) trunkLidPivot.localRotation = Quaternion.identity;
            if (trunkAnomalyCargoVisual != null) trunkAnomalyCargoVisual.SetActive(false);
            if (reverseLightsVisual != null) reverseLightsVisual.SetActive(false);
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

        public void DenyEntry(Transform returnPoint, Transform reversePoint = null, IReadOnlyList<Transform> loopWaypoints = null)
        {
            if (CurrentState != VehicleState.WaitingAtGate)
            {
                return;
            }

            Vector3 startPos = transform.position;
            Vector3 fwd = transform.forward;
            Vector3 right = transform.right;

            reverseStartPosition = startPos;
            reverseTargetPosition = reversePoint != null
                ? reversePoint.position
                : startPos - fwd * 12.0f;
            reverseStartRotation = transform.rotation;
            reverseEndRotation = Quaternion.LookRotation((fwd + right * 0.28f).normalized, Vector3.up);
            gearShiftTimer = 0f;

            // สร้างเส้นทางโค้งวนกลับรถ (Chaikin Corner-Cutting Smoothing) จากจุดหยุดถอย -> วนรอบช่องกลับรถ -> ขับย้อนออกถนนหลัก
            List<Vector3> controlPoints = new List<Vector3> { reverseTargetPosition };
            if (loopWaypoints != null && loopWaypoints.Count > 0)
            {
                for (int i = 0; i < loopWaypoints.Count; i++)
                {
                    if (loopWaypoints[i] != null)
                    {
                        controlPoints.Add(loopWaypoints[i].position);
                    }
                }
            }
            else
            {
                // Fallback อัตโนมัติกรณีไม่ได้ผูก loopWaypoints ในฉาก
                controlPoints.Add(reverseTargetPosition + right * 3.4f + fwd * 1.4f);
                controlPoints.Add(reverseTargetPosition + right * 7.4f + fwd * 0.0f);
                controlPoints.Add(reverseTargetPosition + right * 8.6f - fwd * 4.4f);
                controlPoints.Add(reverseTargetPosition + right * 6.6f - fwd * 9.0f);
                controlPoints.Add(reverseTargetPosition + right * 1.7f - fwd * 13.7f);
                Vector3 finalOut = returnPoint != null
                    ? returnPoint.position
                    : (reverseTargetPosition + right * 1.7f - fwd * 25.5f);
                controlPoints.Add(finalOut);
            }

            BuildSmoothChaikinPath(controlPoints, smoothTurnPath, iterations: 2);
            // ข้ามจุดแรกสุดที่เป็นจุดเดียวกับ reverseTargetPosition
            if (smoothTurnPath.Count > 1)
            {
                smoothTurnPath.RemoveAt(0);
            }

            if (reverseLightsVisual != null)
            {
                reverseLightsVisual.SetActive(true);
            }

            CurrentState = VehicleState.ReversingToTurn;
            RefreshWaypoints(GetCurrentWave(), isVehicleWaiting: false);
        }

        private static void BuildSmoothChaikinPath(List<Vector3> input, List<Vector3> output, int iterations)
        {
            output.Clear();
            if (input == null || input.Count == 0)
            {
                return;
            }

            if (input.Count <= 2 || iterations <= 0)
            {
                output.AddRange(input);
                return;
            }

            List<Vector3> current = new List<Vector3>(input);
            List<Vector3> next = new List<Vector3>();

            for (int iter = 0; iter < iterations; iter++)
            {
                next.Clear();
                next.Add(current[0]);
                for (int i = 0; i < current.Count - 1; i++)
                {
                    Vector3 p0 = current[i];
                    Vector3 p1 = current[i + 1];
                    // ไม่ตัดมุมเส้นตรงช่วงสุดท้ายเพื่อให้รถตั้งลำตรงขนานถนนตอนขับออกไป
                    if (i == current.Count - 2)
                    {
                        next.Add(Vector3.Lerp(p0, p1, 0.25f));
                        next.Add(p1);
                    }
                    else
                    {
                        next.Add(Vector3.Lerp(p0, p1, 0.25f));
                        next.Add(Vector3.Lerp(p0, p1, 0.75f));
                    }
                }

                List<Vector3> swap = current;
                current = next;
                next = swap;
            }

            output.AddRange(current);
        }

        /// <summary>
        /// บันทึกว่าผู้เล่นได้เริ่มเปิดบทสนทนาซักถามคนขับแล้ว (เพื่อหยุดตัวนับบีบแตรจากการถูกเมินหน้าป้อม)
        /// </summary>
        public void MarkPlayerTalkedToDriver()
        {
            HasPlayerTalkedToDriver = true;
        }

        /// <summary>
        /// คืนประโยคต่อว่า/หงุดหงิดตอนเริ่มคุย หากรถคันนี้ต้องรอนานเกินกำหนดจนบีบแตรมาก่อน
        /// </summary>
        public string GetAnnoyedOpeningLine()
        {
            if (!IsDriverAnnoyedFromWaiting)
            {
                return string.Empty;
            }

            AnomalyDataSO effAnom = VehicleData != null ? VehicleData.EffectiveAnomalyData : null;
            bool isGhostDriver = VehicleData != null &&
                                 VehicleData.IsAnomalyVehicle &&
                                 effAnom != null &&
                                 !string.IsNullOrEmpty(effAnom.AnomalyName) &&
                                 effAnom.AnomalyName.IndexOf("Ghost", StringComparison.OrdinalIgnoreCase) >= 0;
            if (isGhostDriver)
            {
                return "* KZZZT... HORN STUCK ON STEERING WHEEL... DO NOT KEEP THE EMPTY CAR WAITING... *";
            }

            string[] pool = WasKeptWaitingInQueue ? QueueAnnoyedOpenings : GateIgnoredAnnoyedOpenings;
            if (pool == null || pool.Length == 0)
            {
                return string.Empty;
            }

            if (chosenAnnoyedLineIndex < 0)
            {
                chosenAnnoyedLineIndex = UnityEngine.Random.Range(0, 1000);
            }

            return pool[chosenAnnoyedLineIndex % pool.Length];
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
            HasPlayerTalkedToDriver = true;
            if (driverHandoutPassVisual != null)
            {
                driverHandoutPassVisual.SetActive(false);
            }

            DocumentInteractable.ActiveDeskVehiclePass?.SetPassOnDesk(true);
            PlayerMonologueUI.Speak("Got their entry pass. Placed it on the booth desk to check against the Resident List.", 3.6f);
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
            PlayerMonologueUI.Speak("Handed the pass back to the driver. Ready to hit Allow or Deny at the gate panel.", 3.6f);
        }

        /// <summary>
        /// เรียกเมื่อผู้เล่นใช้ Key (ช่อง 2) คลิกซ้ายไขเปิดฝากระโปรงท้ายรถ (LockedTarget.onUnlocked)
        /// </summary>
        public void OpenTrunk()
        {
            if (IsTrunkOpen)
            {
                return;
            }

            IsTrunkOpen = true;
            AnomalyDataSO anom = VehicleData != null ? VehicleData.EffectiveAnomalyData : null;
            bool isTrunkAnomaly = VehicleData != null && VehicleData.IsAnomalyVehicle &&
                                  anom != null && anom.AnomalyName != null &&
                                  anom.AnomalyName.IndexOf("Trunk", StringComparison.OrdinalIgnoreCase) >= 0;

            if (trunkAnomalyCargoVisual != null)
            {
                trunkAnomalyCargoVisual.SetActive(isTrunkAnomaly);
            }

            // ไม่ขึ้นข้อความเฉลยว่าเป็น Anomaly บน HUD และสุ่มโอกาสเกิด Jumpscare เบาๆ เพียง 28% เพื่อให้ผู้เล่นต้องเดินชะโงกส่องดูในท้ายรถเอง
            if (isTrunkAnomaly && UnityEngine.Random.value < 0.28f)
            {
                JumpscareManager.Instance?.TriggerJumpscare(null, 0.22f, 0.032f);
            }

            PlayerMonologueUI.Speak("Unlocked the trunk lid... let's step closer and see what's inside.", 3.8f);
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
                queueWaitElapsed = 0f;
                HonkBurstCount = 0;
                nextHonkThresholdSeconds = GetWaveBalancedDelay(queueImpatientHonkDelaySeconds);
                RefreshWaypoints(GetCurrentWave(), isVehicleWaiting: false);
            }
            else if (CurrentState == VehicleState.Approaching)
            {
                CurrentState = VehicleState.WaitingAtGate;
                gateWaitElapsed = 0f;
                HonkBurstCount = 0;
                nextHonkThresholdSeconds = GetWaveBalancedDelay(gateIgnoredHonkDelaySeconds);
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

        private void UpdateImpatientWaitingBehavior()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
            {
                return;
            }

            if (CurrentState == VehicleState.WaitingInQueue)
            {
                queueWaitElapsed += Time.deltaTime;
                if (queueWaitElapsed >= nextHonkThresholdSeconds && HonkBurstCount < maxHonkBurstsPerWait)
                {
                    TriggerImpatientHorn(fromQueue: true);
                    nextHonkThresholdSeconds = queueWaitElapsed + repeatHonkIntervalSeconds + UnityEngine.Random.Range(-1.5f, 2.0f);
                }
            }
            else if (CurrentState == VehicleState.WaitingAtGate)
            {
                gateWaitElapsed += Time.deltaTime;

                if (!HasPlayerTalkedToDriver && !HasDriverHandedPass)
                {
                    if (gateWaitElapsed >= nextHonkThresholdSeconds && HonkBurstCount < maxHonkBurstsPerWait)
                    {
                        TriggerImpatientHorn(fromQueue: false);
                        nextHonkThresholdSeconds = gateWaitElapsed + repeatHonkIntervalSeconds + UnityEngine.Random.Range(-1.5f, 2.0f);
                    }
                }
            }
        }

        private void TriggerImpatientHorn(bool fromQueue)
        {
            bool wasFirstComplaint = !IsDriverAnnoyedFromWaiting;
            IsDriverAnnoyedFromWaiting = true;
            if (fromQueue)
            {
                WasKeptWaitingInQueue = true;
            }

            if (chosenAnnoyedLineIndex < 0)
            {
                chosenAnnoyedLineIndex = UnityEngine.Random.Range(0, 1000);
            }

            HonkBurstCount++;
            headlightFlashTimer = 0.72f;

            if (hornAudioSource != null && impatientHornClip != null)
            {
                hornAudioSource.pitch = hornBasePitch * UnityEngine.Random.Range(0.98f, 1.03f);
                hornAudioSource.PlayOneShot(impatientHornClip);
            }

            if (fromQueue && wasFirstComplaint)
            {
                AIPartnerManager.Instance?.ShowSystemNotice("[Checkpoint Queue] The vehicle waiting behind is honking impatiently—finish your current check!");
            }
            else if (!fromQueue && wasFirstComplaint)
            {
                AIPartnerManager.Instance?.ShowSystemNotice("[Checkpoint Gate] The driver outside is honking for attention at the window!");
            }
        }

        private void UpdateHeadlightFlash()
        {
            if (headlightSpotLights == null || baseHeadlightIntensities == null)
            {
                return;
            }

            if (headlightFlashTimer <= 0f)
            {
                return;
            }

            headlightFlashTimer -= Time.deltaTime;
            float mul = 1f;
            if (headlightFlashTimer > 0f)
            {
                float elapsed = 0.72f - headlightFlashTimer;
                bool pulseOn = (elapsed >= 0.01f && elapsed <= 0.17f) || (elapsed >= 0.24f && elapsed <= 0.66f);
                mul = pulseOn ? 1.85f : 1.0f;
            }

            for (int i = 0; i < headlightSpotLights.Length; i++)
            {
                if (headlightSpotLights[i] != null)
                {
                    headlightSpotLights[i].intensity = baseHeadlightIntensities[i] * mul;
                }
            }
        }

        private float GetWaveBalancedDelay(float baseDelaySeconds)
        {
            float waveMult = GetCurrentWave() switch
            {
                GameWave.Wave2 => 0.86f,
                GameWave.Wave3 => 0.75f,
                _ => 1.0f
            };
            return Mathf.Max(5f, baseDelaySeconds * waveMult);
        }

        private static float ComputeVehicleHornPitch(VehicleDataSO data)
        {
            if (data == null || string.IsNullOrEmpty(data.VehicleModel))
            {
                return UnityEngine.Random.Range(0.95f, 1.03f);
            }

            string m = data.VehicleModel;
            if (m.IndexOf("SUV", StringComparison.OrdinalIgnoreCase) >= 0 ||
                m.IndexOf("Pickup", StringComparison.OrdinalIgnoreCase) >= 0 ||
                m.IndexOf("Van", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return UnityEngine.Random.Range(0.84f, 0.92f);
            }

            if (m.IndexOf("Compact", StringComparison.OrdinalIgnoreCase) >= 0 ||
                m.IndexOf("Hatchback", StringComparison.OrdinalIgnoreCase) >= 0 ||
                m.IndexOf("Coupe", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return UnityEngine.Random.Range(1.03f, 1.11f);
            }

            return UnityEngine.Random.Range(0.95f, 1.03f);
        }

        private void HandleWaveChanged(GameWave newWave)
        {
            if (CurrentState == VehicleState.WaitingAtGate)
            {
                RefreshWaypoints(newWave, isVehicleWaiting: true);
            }
        }

        private void HandleTimeUpdated(int hour, int minute)
        {
            // ซ่อนกรอบ Waypoint พื้นฐานทันทีเมื่อพ้น 2 ชั่วโมงแรกของกะ (ครบ 20:00 น.)
            if (CurrentState == VehicleState.WaitingAtGate && minute == 0 && hour == 20)
            {
                RefreshWaypoints(GetCurrentWave(), isVehicleWaiting: true);
            }
        }

        private void RefreshWaypoints(GameWave wave, bool isVehicleWaiting)
        {
            if (waypoints == null)
            {
                return;
            }

            int currentHour = timeWaveManager != null ? timeWaveManager.CurrentHour : 18;
            bool isFirstVehicleOfWave = false;

            if (isVehicleWaiting)
            {
                if (claimedFirstCarWavesOnThisVehicle.Contains(wave))
                {
                    isFirstVehicleOfWave = true;
                }
                else if (!wavesWithFirstCarMarkerShown.Contains(wave))
                {
                    wavesWithFirstCarMarkerShown.Add(wave);
                    claimedFirstCarWavesOnThisVehicle.Add(wave);
                    isFirstVehicleOfWave = true;
                }
            }

            foreach (VehicleWaypoint wp in waypoints)
            {
                if (wp != null)
                {
                    wp.UpdateVisibility(wave, isVehicleWaiting, currentHour, isFirstVehicleOfWave);
                }
            }
        }

        private static readonly int BaseColorShaderId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorShaderId = Shader.PropertyToID("_Color");
        private MaterialPropertyBlock bodyColorPropBlock;

        private void ApplyVisualData(VehicleDataSO data)
        {
            if (data == null)
            {
                return;
            }

            if (bodyRenderers != null)
            {
                if (bodyColorPropBlock == null)
                {
                    bodyColorPropBlock = new MaterialPropertyBlock();
                }

                foreach (Renderer rend in bodyRenderers)
                {
                    if (rend != null)
                    {
                        // ใช้ MaterialPropertyBlock แทน rend.material.color เพื่อไม่ให้แตก Material Instance ใหม่รั่วในหน่วยความจำทุกคัน
                        rend.GetPropertyBlock(bodyColorPropBlock);
                        bodyColorPropBlock.SetColor(BaseColorShaderId, data.VehicleColor);
                        bodyColorPropBlock.SetColor(LegacyColorShaderId, data.VehicleColor);
                        rend.SetPropertyBlock(bodyColorPropBlock);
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
            bool isCultHeadlightsOff = anomalyName.IndexOf("Cult", StringComparison.OrdinalIgnoreCase) >= 0;

            if (normalHeadlightsVisual != null) normalHeadlightsVisual.SetActive(!isRedHeadlights && !isCultHeadlightsOff);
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
