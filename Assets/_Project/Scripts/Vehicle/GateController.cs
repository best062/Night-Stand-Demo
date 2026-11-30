using System.Collections;
using NightStand.Core;
using NightStand.Data;
using NightStand.UI;
using UnityEngine;

namespace NightStand.Vehicle
{
    /// <summary>
    /// ควบคุมไม้กั้นหน้าป้อมยาม (ใช้เวลาขึ้น-ลง 2.25 วินาที):
    /// 1. เมื่อกด Allow ต้องรอไม้กั้นยกขึ้นจนสุดก่อน (2.25 วินาที) รถจึงจะเริ่มเคลื่อนตัวผ่านไป
    /// 2. ต้องรอให้รถขับพ้นไม้กั้นไปเต็มคันก่อน (OnClearedBarrierGate) จึงจะเอาไม้กั้นลงได้ และเรียกรถที่จอดรอคิวขยับเข้ามาแทน
    /// </summary>
    public class GateController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private VehicleSpawner vehicleSpawner;
        [SerializeField] private Transform exitPoint;
        [SerializeField] private Transform returnPoint;
        [Tooltip("จุดที่รถจะถอยหลังไปหยุดก่อนหักพวงมาลัยเลี้ยวเข้าช่องกลับรถ (เว้นว่างได้เพื่อคำนวณอัตโนมัติ)")]
        [SerializeField] private Transform reverseStopPoint;
        [Tooltip("ลำดับจุดโค้งสำหรับตีวงกลับรถแล้วขับย้อนออกถนนหลัก (เว้นว่างได้เพื่อคำนวณอัตโนมัติ)")]
        [SerializeField] private Transform[] turnaroundLoopPoints;

        [Header("Barrier Arm Visual (2.25s Raise/Lower)")]
        [SerializeField] private Transform barrierArm;
        [SerializeField] private Vector3 closedLocalEuler = Vector3.zero;
        [SerializeField] private Vector3 openLocalEuler = new Vector3(0f, 0f, 80f);
        [Tooltip("เวลาที่ใช้ในการยกไม้กั้นขึ้นหรือเอาลง (วินาที) ค่ามาตรฐาน = 2.25 วินาที")]
        [SerializeField, Min(0.2f)] private float barrierTransitionDuration = 2.25f;

        [Header("Audio (Optional)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip gateMoveClip;
        [SerializeField] private AudioClip denyBuzzClip;

        private bool isBarrierOpen;
        private bool isGatePinnedOpen;
        private bool isOpeningForVehicle;
        private bool isVehiclePassingUnderBarrier;
        private Coroutine openSequenceCoroutine;

        public bool IsBarrierFullyOpen
        {
            get
            {
                if (barrierArm == null) return isBarrierOpen;
                return Quaternion.Angle(barrierArm.localRotation, Quaternion.Euler(openLocalEuler)) <= 1.0f;
            }
        }

        private void Awake()
        {
            if (vehicleSpawner == null)
            {
                vehicleSpawner = FindFirstObjectByType<VehicleSpawner>();
            }
        }

        private void Update()
        {
            if (isGatePinnedOpen && !isOpeningForVehicle && !isVehiclePassingUnderBarrier)
            {
                VehicleController arrivedVehicle = GetWaitingVehicle();
                if (arrivedVehicle != null)
                {
                    // หากเปิดไม้กั้นค้างไว้แล้วมีรถมาถึง ให้รอไม้กั้นขึ้นสุดแล้วผ่านไปตาม Gameplay ปกติ
                    AllowCurrentVehicle(bypassPassCheck: true);
                }
            }

            if (barrierArm == null)
            {
                return;
            }

            float totalAngle = Quaternion.Angle(Quaternion.Euler(closedLocalEuler), Quaternion.Euler(openLocalEuler));
            float rotateSpeed = barrierTransitionDuration > 0f ? totalAngle / barrierTransitionDuration : 35.56f;

            Quaternion targetRot = Quaternion.Euler(isBarrierOpen ? openLocalEuler : closedLocalEuler);
            barrierArm.localRotation = Quaternion.RotateTowards(
                barrierArm.localRotation,
                targetRot,
                rotateSpeed * Time.deltaTime
            );
        }

        public void AllowCurrentVehicle() => AllowCurrentVehicle(bypassPassCheck: false);

        public void AllowCurrentVehicle(bool bypassPassCheck)
        {
            if (isOpeningForVehicle || isVehiclePassingUnderBarrier)
            {
                return;
            }

            VehicleController vehicle = GetWaitingVehicle();
            if (vehicle == null)
            {
                isGatePinnedOpen = !isGatePinnedOpen;
                isBarrierOpen = isGatePinnedOpen;
                PlayGateClip(gateMoveClip);
                string notice = isGatePinnedOpen
                    ? "[WARNING] Barrier Gate is left OPEN! Watch out—incoming vehicles will pass straight through under normal rules!"
                    : "Barrier Gate lowering (2.25s) back to normal standby mode.";
                AIPartnerManager.Instance?.ShowSystemNotice(notice);
                return;
            }

            if (!bypassPassCheck && !ValidatePassReturned(vehicle))
            {
                PlayGateClip(denyBuzzClip);
                return;
            }

            if (openSequenceCoroutine != null)
            {
                StopCoroutine(openSequenceCoroutine);
            }

            PlayerMonologueUI.Speak("Everything checks out. Raising the barrier—you're clear to enter.", 3.4f);
            openSequenceCoroutine = StartCoroutine(OpenBarrierThenPassVehicleRoutine(vehicle));
        }

        private IEnumerator OpenBarrierThenPassVehicleRoutine(VehicleController vehicle)
        {
            isOpeningForVehicle = true;
            if (!isBarrierOpen)
            {
                PlayGateClip(gateMoveClip);
            }
            isBarrierOpen = true;

            // 1. รอให้ไม้กั้นยกขึ้นจนสุดก่อน (2.25 วินาที) รถจึงจะออกตัวได้
            while (!IsBarrierFullyOpen)
            {
                if (vehicle == null || vehicle.CurrentState != VehicleState.WaitingAtGate)
                {
                    isOpeningForVehicle = false;
                    if (!isGatePinnedOpen) isBarrierOpen = false;
                    yield break;
                }
                yield return null;
            }

            isOpeningForVehicle = false;
            isVehiclePassingUnderBarrier = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterVehicleDecision(vehicle.VehicleData, PlayerDecision.Allow);
            }

            if (ResidentDatabase.Instance != null && vehicle.VehicleData != null)
            {
                ResidentDatabase.Instance.RegisterVehicleEntry(vehicle.VehicleData.FrontLicensePlate);
            }

            // 2. เมื่อรถขับพ้นไม้กั้นไปเต็มคัน (OnClearedBarrierGate) จึงจะเอาไม้กั้นลงได้ และเรียกรถที่รอคิวขยับเข้ามาตรวจ
            vehicle.OnClearedBarrierGate += HandleVehicleClearedBarrier;
            vehicle.OnVehicleExited += HandleAllowedVehicleExited;
            vehicle.AllowPass(exitPoint);
            openSequenceCoroutine = null;
        }

        public void DenyCurrentVehicle() => DenyCurrentVehicle(bypassPassCheck: false);

        public void DenyCurrentVehicle(bool bypassPassCheck)
        {
            // ห้ามเอาไม้กั้นลงในขณะที่รถกำลังเคลื่อนตัวผ่านใต้ไม้กั้นยังไม่พ้นเต็มคัน
            if (isVehiclePassingUnderBarrier || isOpeningForVehicle)
            {
                AIPartnerManager.Instance?.ShowSystemNotice("Wait for the vehicle to pass completely clear of the barrier before lowering it!");
                return;
            }

            VehicleController vehicle = GetWaitingVehicle();
            if (vehicle == null)
            {
                if (isGatePinnedOpen || isBarrierOpen)
                {
                    isGatePinnedOpen = false;
                    isBarrierOpen = false;
                    PlayGateClip(gateMoveClip);
                    AIPartnerManager.Instance?.ShowSystemNotice("Barrier Gate lowering (2.25s).");
                }
                return;
            }

            if (!bypassPassCheck && !ValidatePassReturned(vehicle))
            {
                PlayGateClip(denyBuzzClip);
                return;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterVehicleDecision(vehicle.VehicleData, PlayerDecision.Deny);
            }

            if (isBarrierOpen)
            {
                PlayGateClip(gateMoveClip);
            }
            else
            {
                PlayGateClip(denyBuzzClip);
            }

            isGatePinnedOpen = false;
            isBarrierOpen = false;
            PlayerMonologueUI.Speak("Entry denied. Reverse and turn back onto the main road.", 3.6f);
            vehicle.DenyEntry(returnPoint, reverseStopPoint, turnaroundLoopPoints);
        }

        private bool ValidatePassReturned(VehicleController vehicle)
        {
            if (vehicle.CanGateProcessDecision)
            {
                return true;
            }

            string spoken = !vehicle.HasDriverHandedPass
                ? "Hold on—I haven't even taken the driver's entry pass at the window yet."
                : "Wait—their entry pass is still on my desk. Better return it to the driver first.";

            PlayerMonologueUI.Speak(spoken, 3.8f);
            return false;
        }

        private VehicleController GetWaitingVehicle()
        {
            if (vehicleSpawner == null || vehicleSpawner.CurrentVehicle == null)
            {
                return null;
            }

            VehicleController vehicle = vehicleSpawner.CurrentVehicle;
            return vehicle.CurrentState == VehicleState.WaitingAtGate ? vehicle : null;
        }

        private void HandleVehicleClearedBarrier(VehicleController vehicle)
        {
            if (vehicle != null)
            {
                vehicle.OnClearedBarrierGate -= HandleVehicleClearedBarrier;
            }

            isVehiclePassingUnderBarrier = false;

            if (!isGatePinnedOpen && isBarrierOpen)
            {
                isBarrierOpen = false;
                PlayGateClip(gateMoveClip);
            }

            // แจ้ง VehicleSpawner ว่าคันหน้าพ้นไม้กั้นเต็มคันแล้ว ให้รถที่จอดรอคิวด้านหลัง (ถ้ามี) ขยับเข้าจุดตรวจได้ทันที
            vehicleSpawner?.NotifyCurrentVehicleClearedGate(vehicle);
        }

        private void HandleAllowedVehicleExited(VehicleController vehicle)
        {
            if (vehicle != null)
            {
                vehicle.OnClearedBarrierGate -= HandleVehicleClearedBarrier;
                vehicle.OnVehicleExited -= HandleAllowedVehicleExited;
            }

            isVehiclePassingUnderBarrier = false;

            if (!isGatePinnedOpen)
            {
                isBarrierOpen = false;
            }
        }

        private void PlayGateClip(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
