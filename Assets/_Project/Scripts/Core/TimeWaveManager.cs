using System;
using NightStand.Data;
using UnityEngine;
using UnityEngine.Events;

namespace NightStand.Core
{
    /// <summary>
    /// จัดการเวลาในเกม (18:00 - 06:00 น.) ภายในเวลาจริง 9 นาที (ไม่นับช่วงรอก่อนตอกบัตร 17:30 - 18:00 น.) และแจ้งเตือนเมื่อเปลี่ยน Wave
    /// </summary>
    public class TimeWaveManager : MonoBehaviour
    {
        private const int StartHour = 18;
        private const float TotalInGameMinutes = 12f * 60f; // 18:00 -> 06:00 = 720 นาทีในเกม
        private const float Wave2StartInGameMinutes = 4f * 60f; // 22:00 (ผ่านไป 4 ชม. = นาทีที่ 3)
        private const float Wave3StartInGameMinutes = 8f * 60f; // 02:00 (ผ่านไป 8 ชม. = นาทีที่ 6)

        [Header("Shift Settings")]
        [Tooltip("ระยะเวลาช่วงก่อนเข้างาน 17:30 - 18:00 น. (วินาทีจริง) ไม่นับรวมในเวลาเล่นกะหลัก 9 นาที")]
        [SerializeField, Min(1f)] private float preShiftDurationSeconds = 15f;

        [Tooltip("ระยะเวลา 1 กะหลัก 18:00 - 06:00 น. ในเวลาจริง (วินาที) ค่ามาตรฐาน 9 นาที = 540 วินาที (Wave ละ 3 นาที)")]
        [SerializeField] private float shiftDurationSeconds = 540f;

        [SerializeField] private bool autoStartOnPlay = true;
        [Tooltip("เริ่มเกมที่เวลา 17:30 น. นับเวลาเดินไปถึง 18:00 น. แล้วหยุดรอตอกบัตรก่อนเริ่มเกมหลัก")]
        [SerializeField] private bool requireClockInBeforeShift = true;
        [Tooltip("เมื่อถึง 06:00 น. ต้องเดินไปตอกบัตรออกงาน (Clock-Out) ที่ตู้ Terminal ก่อนจบกะ")]
        [SerializeField] private bool requireClockOutAfterShift = true;

        [Header("Debug / Testing")]
        [Tooltip("ตัวคูณความเร็วเวลาสำหรับทดสอบ (ค่าปกติ = 1)")]
        [SerializeField, Min(0.1f)] private float debugTimeScale = 1f;

        [Header("Inspector UnityEvents (Optional)")]
        [SerializeField] private UnityEvent onWave1Started;
        [SerializeField] private UnityEvent onWave2Started;
        [SerializeField] private UnityEvent onWave3Started;
        [SerializeField] private UnityEvent onShiftEnded;

        public event Action<GameWave> OnWaveChanged;
        public event Action<int, int> OnTimeUpdated;
        public event Action OnShiftEnded;
        public event Action OnShiftClockedIn;
        public event Action OnClockInRequired;
        public event Action OnClockOutRequired;

        /// <summary>
        /// ใช้ข้ามหน้าจอ Title Screen ชั่วคราวเมื่อกดปุ่ม Restart Shift เพื่อเริ่มกะใหม่ที่ 17:30 น. ทันที
        /// </summary>
        public static bool SkipTitleScreenOnce { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            SkipTitleScreenOnce = false;
        }

        public GameWave CurrentWave { get; private set; } = GameWave.Wave1;
        public int CurrentHour { get; private set; } = 17;
        public int CurrentMinute { get; private set; } = 30;
        public bool IsPreShift { get; private set; }
        public bool IsWaitingForClockIn { get; private set; }
        public bool HasClockedInForShift { get; private set; }
        public bool IsWaitingForClockOut { get; private set; }
        public bool IsRunning { get; private set; }
        public bool HasShiftEnded { get; private set; }
        public float NormalizedProgress => shiftDurationSeconds > 0f
            ? Mathf.Clamp01(elapsedRealSeconds / shiftDurationSeconds)
            : 1f;

        public string FormattedTime => $"{CurrentHour:00}:{CurrentMinute:00}";

        private float elapsedPreShiftSeconds;
        private float elapsedRealSeconds;
        private int lastReportedTotalMinute = -1;

        private void Awake()
        {
            if (requireClockInBeforeShift)
            {
                IsPreShift = true;
                IsWaitingForClockIn = false;
                HasClockedInForShift = false;
                IsRunning = true;
                CurrentHour = 17;
                CurrentMinute = 30;
            }
            else
            {
                IsPreShift = false;
                HasClockedInForShift = true;
            }
        }

        private void Start()
        {
            if (requireClockInBeforeShift)
            {
                EnterPreShiftState();
            }
            else if (autoStartOnPlay)
            {
                StartShift();
            }
            else
            {
                UpdateTimeState(0f);
            }
        }

        /// <summary>
        /// เริ่มเกมที่เวลา 17:30 น. และเริ่มเดินเวลาไปจนถึง 18:00 น. แล้วหยุดรอตอกบัตร
        /// </summary>
        public void EnterPreShiftState()
        {
            IsPreShift = true;
            IsWaitingForClockIn = false;
            HasClockedInForShift = false;
            HasShiftEnded = false;
            IsRunning = true;
            elapsedPreShiftSeconds = 0f;
            lastReportedTotalMinute = -1;
            CurrentHour = 17;
            CurrentMinute = 30;
            OnTimeUpdated?.Invoke(CurrentHour, CurrentMinute);
        }

        /// <summary>
        /// เรียกเมื่อผู้เล่นเสียบบัตรประชาชนและเก็บบัตรคืนที่ตู้ตอกบัตรเสร็จสิ้น -> เริ่มเกมหลัก 18:00 น.
        /// </summary>
        public void ClockInAndStartShift()
        {
            if (HasClockedInForShift)
            {
                return;
            }

            IsPreShift = false;
            IsWaitingForClockIn = false;
            HasClockedInForShift = true;
            StartShift();
            OnShiftClockedIn?.Invoke();
        }

        /// <summary>
        /// เริ่มต้นกะหลักตั้งแต่เวลา 18:00 น. (Wave 1)
        /// </summary>
        public void StartShift()
        {
            IsPreShift = false;
            IsWaitingForClockIn = false;
            HasClockedInForShift = true;
            elapsedRealSeconds = 0f;
            lastReportedTotalMinute = -1;
            HasShiftEnded = false;
            IsRunning = true;

            UpdateTimeState(0f);
            SetWave(GameWave.Wave1, forceNotify: true);
        }

        private void Update()
        {
            if (!IsRunning || HasShiftEnded)
            {
                return;
            }

            // ช่วง 17:30 -> 18:00 น. นับเวลาเดินปกติ แต่ยังไม่เสกรถ เมื่อถึง 18:00 น. จะหยุดเวลารอตอกบัตร
            if (IsPreShift)
            {
                if (IsWaitingForClockIn)
                {
                    return;
                }

                elapsedPreShiftSeconds += Time.deltaTime * debugTimeScale;
                float preProgress = preShiftDurationSeconds > 0f
                    ? Mathf.Clamp01(elapsedPreShiftSeconds / preShiftDurationSeconds)
                    : 1f;

                int minuteOffset = Mathf.Clamp(Mathf.FloorToInt(preProgress * 30f), 0, 30);
                if (minuteOffset != lastReportedTotalMinute)
                {
                    lastReportedTotalMinute = minuteOffset;
                    if (minuteOffset >= 30)
                    {
                        CurrentHour = 18;
                        CurrentMinute = 0;
                    }
                    else
                    {
                        CurrentHour = 17;
                        CurrentMinute = 30 + minuteOffset;
                    }
                    OnTimeUpdated?.Invoke(CurrentHour, CurrentMinute);
                }

                if (preProgress >= 1f)
                {
                    IsWaitingForClockIn = true;
                    IsRunning = false;
                    CurrentHour = 18;
                    CurrentMinute = 0;
                    OnTimeUpdated?.Invoke(CurrentHour, CurrentMinute);
                    Debug.Log("[TimeWaveManager] 18:00 Reached! Time paused waiting for Player to Clock In at Terminal Box.");
                    OnClockInRequired?.Invoke();
                }

                return;
            }

            elapsedRealSeconds += Time.deltaTime * debugTimeScale;
            float progress = NormalizedProgress;
            float inGameMinutesElapsed = progress * TotalInGameMinutes;

            UpdateTimeState(inGameMinutesElapsed);
            EvaluateWaveTransition(inGameMinutesElapsed);

            if (progress >= 1f)
            {
                CompleteShift();
            }
        }

        public void PauseTime()
        {
            IsRunning = false;
        }

        public void ResumeTime()
        {
            if (!HasShiftEnded)
            {
                IsRunning = true;
            }
        }

        public void AdminSetTimeScale(float scale)
        {
            debugTimeScale = Mathf.Clamp(scale, 0.1f, 20f);
        }

        public void AdminSetWave(GameWave targetWave)
        {
            bool wasNotClockedIn = !HasClockedInForShift;
            IsPreShift = false;
            IsWaitingForClockIn = false;
            HasClockedInForShift = true;
            IsRunning = true;
            float targetInGameMinutes = targetWave switch
            {
                GameWave.Wave1 => 0f,
                GameWave.Wave2 => Wave2StartInGameMinutes,
                GameWave.Wave3 => Wave3StartInGameMinutes,
                _ => 0f
            };

            elapsedRealSeconds = (targetInGameMinutes / TotalInGameMinutes) * shiftDurationSeconds;
            lastReportedTotalMinute = -1;
            HasShiftEnded = false;
            UpdateTimeState(targetInGameMinutes);
            SetWave(targetWave, forceNotify: true);

            if (wasNotClockedIn)
            {
                OnShiftClockedIn?.Invoke();
            }
        }

        public void AdminJumpNearShiftEnd()
        {
            float targetMinutes = TotalInGameMinutes - 5f; // 05:55 AM
            elapsedRealSeconds = (targetMinutes / TotalInGameMinutes) * shiftDurationSeconds;
            lastReportedTotalMinute = -1;
            HasShiftEnded = false;
            IsRunning = true;
            UpdateTimeState(targetMinutes);
            EvaluateWaveTransition(targetMinutes);
        }

        private void UpdateTimeState(float inGameMinutesElapsed)
        {
            int totalMinuteInt = Mathf.Clamp(Mathf.FloorToInt(inGameMinutesElapsed), 0, (int)TotalInGameMinutes);
            if (totalMinuteInt == lastReportedTotalMinute)
            {
                return;
            }

            lastReportedTotalMinute = totalMinuteInt;
            int minutesFromMidnight = ((StartHour * 60) + totalMinuteInt) % (24 * 60);
            CurrentHour = minutesFromMidnight / 60;
            CurrentMinute = minutesFromMidnight % 60;

            OnTimeUpdated?.Invoke(CurrentHour, CurrentMinute);
        }

        private void EvaluateWaveTransition(float inGameMinutesElapsed)
        {
            GameWave targetWave;
            if (inGameMinutesElapsed >= Wave3StartInGameMinutes)
            {
                targetWave = GameWave.Wave3;
            }
            else if (inGameMinutesElapsed >= Wave2StartInGameMinutes)
            {
                targetWave = GameWave.Wave2;
            }
            else
            {
                targetWave = GameWave.Wave1;
            }

            if (targetWave != CurrentWave)
            {
                SetWave(targetWave, forceNotify: false);
            }
        }

        private void SetWave(GameWave wave, bool forceNotify)
        {
            if (!forceNotify && CurrentWave == wave)
            {
                return;
            }

            CurrentWave = wave;
            Debug.Log($"[TimeWaveManager] Entered {CurrentWave} at {FormattedTime}");

            OnWaveChanged?.Invoke(CurrentWave);

            switch (CurrentWave)
            {
                case GameWave.Wave1:
                    onWave1Started?.Invoke();
                    break;
                case GameWave.Wave2:
                    onWave2Started?.Invoke();
                    break;
                case GameWave.Wave3:
                    onWave3Started?.Invoke();
                    break;
            }
        }

        private void CompleteShift()
        {
            IsRunning = false;

            if (requireClockOutAfterShift && !IsWaitingForClockOut)
            {
                IsWaitingForClockOut = true;
                CurrentHour = 6;
                CurrentMinute = 0;
                OnTimeUpdated?.Invoke(CurrentHour, CurrentMinute);
                Debug.Log("[TimeWaveManager] 06:00 Reached! Waiting for Player to Clock Out at Terminal Box.");
                OnClockOutRequired?.Invoke();
                return;
            }

            FinalizeShiftEnd();
        }

        public void ConfirmClockOutAndEndShift()
        {
            if (!IsWaitingForClockOut || HasShiftEnded)
            {
                return;
            }

            IsWaitingForClockOut = false;
            FinalizeShiftEnd();
        }

        private void FinalizeShiftEnd()
        {
            HasShiftEnded = true;
            IsRunning = false;

            Debug.Log($"[TimeWaveManager] Shift Completed at {FormattedTime}");
            OnShiftEnded?.Invoke();
            onShiftEnded?.Invoke();
        }
    }
}
