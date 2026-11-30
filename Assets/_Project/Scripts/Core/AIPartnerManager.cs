using System;
using System.Collections.Generic;
using NightStand.Data;
using NightStand.Equipment;
using NightStand.Items;
using NightStand.Vehicle;
using UnityEngine;

namespace NightStand.Core
{
    /// <summary>
    /// ระบบเพื่อนร่วมงาน AI (AI Partner) และระบบ Quest (5p):
    /// มอบหมาย Main Quest (อยู่ให้ครบ 06:00 น.) และ Side Quest ระหว่างคืน พร้อมส่งไอเทมมาที่โต๊ะป้อมยามเมื่อทำสำเร็จ
    /// </summary>
    public class AIPartnerManager : MonoBehaviour
    {
        public static AIPartnerManager Instance { get; private set; }

        [Header("Quests")]
        [SerializeField] private QuestDataSO mainQuest;

        // [Data Structure: List<QuestDataSO> - Sequential Side Quest List]
        // Stores side quests assigned by the AI Partner across Waves 1-3.
        // Time Complexity: TriggerSideQuestForWave / FindQuestById O(n) where n = number of side quests
        [SerializeField] private List<QuestDataSO> sideQuests = new List<QuestDataSO>();

        [Header("Side Quest Spawn Rules (Max 1 Per Wave, Rolled Per In-Game Hour)")]
        [SerializeField, Range(0f, 100f)] private float wave1HourlyQuestChancePercent = 2.5f;
        [SerializeField, Range(0f, 100f)] private float wave2HourlyQuestChancePercent = 25f;
        [SerializeField, Range(0f, 100f)] private float wave3HourlyQuestChancePercent = 100f;

        [Header("Dependencies")]
        [SerializeField] private TimeWaveManager timeWaveManager;
        [SerializeField] private DeskItemSpawner deskItemSpawner;
        [SerializeField] private EquipmentManager equipmentManager;
        [SerializeField] private VehicleSpawner vehicleSpawner;

        [Header("Radio Audio (Optional)")]
        [SerializeField] private AudioSource radioAudioSource;
        [SerializeField] private AudioClip radioMessageClip;
        [SerializeField] private AudioClip questCompleteClip;

        public event Action<QuestDataSO> OnQuestStarted;
        public event Action<QuestDataSO> OnQuestCompleted;
        public event Action<string> OnPartnerMessage;

        public QuestDataSO ActiveMainQuest { get; private set; }
        public QuestDataSO ActiveSideQuest { get; private set; }
        public QuestDataSO PendingTerminalQuest { get; private set; }
        public DocumentDataSO PendingReprintDocument { get; private set; }
        public bool HasPendingTerminalQuest => PendingTerminalQuest != null;
        public bool HasPendingReprintWarningAtTerminal => PendingReprintDocument != null;
        public bool IsMainQuestCompleted { get; private set; }
        public int RealIntelTrashedCount { get; private set; }

        // [Data Structure: HashSet<string> - Quest State Tracking]
        // Tracks started and completed Quest IDs to prevent duplicate triggers/rewards.
        // Time Complexity: Contains / Add O(1) average
        private readonly HashSet<string> completedQuestIds = new HashSet<string>();
        private readonly HashSet<string> startedQuestIds = new HashSet<string>();
        private readonly HashSet<GameWave> wavesWithTriggeredSideQuest = new HashSet<GameWave>();
        private int lastEvaluatedQuestHour = -1;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (timeWaveManager == null) timeWaveManager = FindFirstObjectByType<TimeWaveManager>();
            if (deskItemSpawner == null) deskItemSpawner = FindFirstObjectByType<DeskItemSpawner>();
            if (equipmentManager == null) equipmentManager = FindFirstObjectByType<EquipmentManager>();
            if (vehicleSpawner == null) vehicleSpawner = FindFirstObjectByType<VehicleSpawner>();
        }

        private void OnEnable()
        {
            if (timeWaveManager != null)
            {
                timeWaveManager.OnWaveChanged += HandleWaveChanged;
                timeWaveManager.OnShiftEnded += HandleShiftEnded;
                timeWaveManager.OnShiftClockedIn += HandleShiftClockedIn;
                timeWaveManager.OnClockOutRequired += HandleClockOutRequired;
                timeWaveManager.OnTimeUpdated += HandleInGameTimeUpdated;
            }
        }

        private void OnDisable()
        {
            if (timeWaveManager != null)
            {
                timeWaveManager.OnWaveChanged -= HandleWaveChanged;
                timeWaveManager.OnShiftEnded -= HandleShiftEnded;
                timeWaveManager.OnShiftClockedIn -= HandleShiftClockedIn;
                timeWaveManager.OnClockOutRequired -= HandleClockOutRequired;
                timeWaveManager.OnTimeUpdated -= HandleInGameTimeUpdated;
            }
        }

        private void Start()
        {
            bool onTitleScreen = UI.MainMenuUI.Instance != null && UI.MainMenuUI.Instance.IsTitleActive;

            if (mainQuest != null)
            {
                StartQuest(mainQuest, suppressNotification: onTitleScreen);
            }

            if (!onTitleScreen && timeWaveManager != null && timeWaveManager.IsPreShift)
            {
                ShowSystemNotice("Arrived at 17:30 (30 mins before shift). Wait for 18:00 or go to the Terminal Box to clock in with your ID Card.");
            }
        }

        /// <summary>
        /// เรียกจาก MainMenuUI ทันทีที่ผู้เล่นกดปุ่มเริ่มเข้ากะ (Start Night Shift) เพื่อแจ้งเตือนตอนเข้าสู่ฉากจริงเท่านั้น
        /// </summary>
        public void NotifyEnteredPreShiftFromMenu()
        {
            if (mainQuest != null && ActiveMainQuest == null)
            {
                StartQuest(mainQuest, suppressNotification: true);
            }

            PlayRadioClip(radioMessageClip);
            ShowSystemNotice("Arrived at 17:30 (30 mins before shift). Wait for 18:00, then insert your ID Card at the Terminal Box to Clock In.");
        }

        private void HandleShiftClockedIn()
        {
            lastEvaluatedQuestHour = -1;
            ShowSystemNotice("18:00 Shift started! Watch the gate and check the Terminal Box whenever a new Side Quest dispatch arrives.");
            HandleInGameTimeUpdated(18, 0);
        }

        private void HandleClockOutRequired()
        {
            PlayRadioClip(radioMessageClip);
            ShowSystemNotice("06:00 AM! Shift hours complete. Follow the Waypoint to the Terminal Box and Clock Out with your ID Card!");
        }

        public void StartQuest(QuestDataSO quest, bool suppressNotification = false)
        {
            if (quest == null || startedQuestIds.Contains(quest.QuestId))
            {
                return;
            }

            startedQuestIds.Add(quest.QuestId);

            if (quest.Category == QuestCategory.MainQuest)
            {
                ActiveMainQuest = quest;
                IsMainQuestCompleted = false;
            }
            else
            {
                ActiveSideQuest = quest;
            }

            OnQuestStarted?.Invoke(quest);

            if (!suppressNotification)
            {
                PlayRadioClip(radioMessageClip);
                if (!string.IsNullOrWhiteSpace(quest.PartnerIntroMessage))
                {
                    OnPartnerMessage?.Invoke(quest.PartnerIntroMessage);
                }
            }
        }

        public void CompleteQuest(QuestDataSO quest)
        {
            if (quest == null)
            {
                return;
            }

            CompleteQuest(quest.QuestId);
        }

        public void CompleteQuest(string questId)
        {
            if (string.IsNullOrWhiteSpace(questId) || completedQuestIds.Contains(questId))
            {
                return;
            }

            QuestDataSO quest = FindQuestById(questId);
            if (quest == null)
            {
                Debug.LogWarning($"[AIPartnerManager] Quest ID '{questId}' not found.");
                return;
            }

            completedQuestIds.Add(questId);

            if (quest == ActiveMainQuest)
            {
                IsMainQuestCompleted = true;
            }
            else if (quest == ActiveSideQuest)
            {
                ActiveSideQuest = null;
                CleanupSideQuestPaper(quest);
            }
            else if (quest.Category == QuestCategory.SideQuest)
            {
                CleanupSideQuestPaper(quest);
            }

            PlayRadioClip(questCompleteClip);
            GrantQuestRewards(quest);

            OnQuestCompleted?.Invoke(quest);

            if (!string.IsNullOrWhiteSpace(quest.PartnerCompleteMessage))
            {
                OnPartnerMessage?.Invoke(quest.PartnerCompleteMessage);
            }
        }

        public bool IsQuestCompleted(string questId)
        {
            return completedQuestIds.Contains(questId);
        }

        public void ShowSystemNotice(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
            {
                OnPartnerMessage?.Invoke(message);
            }
        }

        private void HandleWaveChanged(GameWave newWave)
        {
            // เมื่อขึ้น Wave ใหม่ ให้เช็กโอกาสเกิด Side Quest ของชั่วโมงแรกใน Wave นั้นทันที
            if (timeWaveManager != null)
            {
                HandleInGameTimeUpdated(timeWaveManager.CurrentHour, 0);
            }
        }

        private void HandleInGameTimeUpdated(int hour, int minute)
        {
            if (timeWaveManager == null || !timeWaveManager.HasClockedInForShift ||
                timeWaveManager.IsPreShift || timeWaveManager.IsWaitingForClockOut || timeWaveManager.HasShiftEnded)
            {
                return;
            }

            if (minute != 0 || hour == lastEvaluatedQuestHour)
            {
                return;
            }

            lastEvaluatedQuestHour = hour;
            GameWave currentWave = timeWaveManager.CurrentWave;

            // กฎ: Side Quest เกิดได้แค่ 1 อันต่อ Wave เท่านั้น
            if (wavesWithTriggeredSideQuest.Contains(currentWave) ||
                ActiveSideQuest != null ||
                PendingTerminalQuest != null)
            {
                return;
            }

            float hourlyChance = currentWave switch
            {
                GameWave.Wave1 => wave1HourlyQuestChancePercent,
                GameWave.Wave2 => wave2HourlyQuestChancePercent,
                GameWave.Wave3 => wave3HourlyQuestChancePercent,
                _ => wave1HourlyQuestChancePercent
            };

            if (UnityEngine.Random.Range(0f, 100f) < hourlyChance)
            {
                TriggerSideQuestForWave(currentWave, forceIgnoreWaveCap: false);
            }
        }

        private void HandleShiftEnded()
        {
            if (ActiveMainQuest != null && !IsMainQuestCompleted)
            {
                CompleteQuest(ActiveMainQuest);
            }
        }

        public void AdminForceTriggerSideQuest()
        {
            GameWave currentWave = timeWaveManager != null ? timeWaveManager.CurrentWave : GameWave.Wave1;
            TriggerSideQuestForWave(currentWave, forceIgnoreWaveCap: true);
        }

        private void TriggerSideQuestForWave(GameWave wave, bool forceIgnoreWaveCap = false)
        {
            if (!forceIgnoreWaveCap)
            {
                if (ActiveSideQuest != null || PendingTerminalQuest != null || wavesWithTriggeredSideQuest.Contains(wave))
                {
                    return;
                }

                if (timeWaveManager != null && (timeWaveManager.IsPreShift || !timeWaveManager.HasClockedInForShift))
                {
                    return;
                }
            }

            List<QuestDataSO> waveCandidates = new List<QuestDataSO>();
            foreach (QuestDataSO q in sideQuests)
            {
                if (q == null || startedQuestIds.Contains(q.QuestId))
                {
                    continue;
                }

                if (q.TriggerWave == wave)
                {
                    waveCandidates.Add(q);
                }
            }

            // Fallback หากใน Wave นั้นไม่มีเควสต์ตรง Wave เหลืออยู่ (เฉพาะตอนกด Force จาก Admin)
            if (waveCandidates.Count == 0 && forceIgnoreWaveCap)
            {
                foreach (QuestDataSO q in sideQuests)
                {
                    if (q != null && !startedQuestIds.Contains(q.QuestId))
                    {
                        waveCandidates.Add(q);
                    }
                }
            }

            if (waveCandidates.Count == 0)
            {
                return;
            }

            QuestDataSO chosenQuest = waveCandidates[UnityEngine.Random.Range(0, waveCandidates.Count)];
            wavesWithTriggeredSideQuest.Add(wave);
            PendingTerminalQuest = chosenQuest;

            PlayRadioClip(radioMessageClip);
            OnQuestStarted?.Invoke(chosenQuest);
            ShowSystemNotice($"[URGENT DISPATCH] New Side Quest waiting at the Terminal Box: '{chosenQuest.QuestTitle}'. Press [E] on the Terminal!");
        }

        /// <summary>
        /// เรียกเมื่อผู้เล่นกดที่ตู้ ShiftTerminalBox เพื่อรับ Side Quest และพิมพ์เอกสารคำใบ้วางบนโต๊ะทันที
        /// </summary>
        public void AcceptPendingQuestFromTerminal()
        {
            if (PendingTerminalQuest == null)
            {
                return;
            }

            QuestDataSO quest = PendingTerminalQuest;
            PendingTerminalQuest = null;
            StartQuest(quest);

            if (quest.QuestIntelDocument != null && deskItemSpawner != null)
            {
                deskItemSpawner.SpawnSideQuestDocument(quest.QuestIntelDocument);
            }

            if (quest.SuspectVehicleData != null && vehicleSpawner != null)
            {
                vehicleSpawner.EnqueueSuspectVehicle(quest.SuspectVehicleData);
            }
        }

        /// <summary>
        /// เรียกเมื่อผู้เล่นนำเอกสาร Side Quest ไปทิ้งที่ถังขยะ (TrashBinInteractable)
        /// - หากเป็นเอกสารหลอก (Fake Intel): ผ่าน Side Quest ทันที
        /// - หากเป็นเอกสารจริงของรัฐ: ครั้งที่ 1 ให้ไปกดรับเอกสารคืนพร้อมคำเตือนจากรัฐที่ตู้ Terminal / ครั้งที่ 2 ถูกจับข้อหาละเลยหน้าที่ทันที!
        /// </summary>
        public void HandleSideQuestDocumentTrashed(DocumentDataSO docData)
        {
            bool isFake = (docData != null && docData.IsFakeDocument) ||
                          (ActiveSideQuest != null && ActiveSideQuest.IsFakeIntelQuest);

            if (isFake)
            {
                if (ActiveSideQuest != null && ActiveSideQuest.IsFakeIntelQuest)
                {
                    CompleteQuest(ActiveSideQuest);
                }
                else
                {
                    ShowSystemNotice("Discarded forged document into the Trash Bin.");
                }
                return;
            }

            // กรณีทิ้งเอกสารสำคัญของจริงจากรัฐ!
            RealIntelTrashedCount++;
            PlayRadioClip(radioMessageClip);

            if (RealIntelTrashedCount == 1)
            {
                PendingReprintDocument = docData != null
                    ? docData
                    : (ActiveSideQuest != null ? ActiveSideQuest.QuestIntelDocument : null);

                ShowSystemNotice("[STATE WARNING] You discarded classified State Intel! Report to the Terminal Box immediately to retrieve it!");
            }
            else
            {
                ShowSystemNotice("[STATE ARREST ORDER] You discarded classified State Intel a second time! Arrested for Dereliction of Duty!");
                GameManager.Instance?.TriggerDerelictionOfDutyArrest();
            }
        }

        /// <summary>
        /// เรียกเมื่อผู้เล่นกดที่ตู้ ShiftTerminalBox หลังเผลอทิ้งเอกสารสำคัญครั้งที่ 1
        /// เพื่อพิมพ์เอกสารที่ทิ้งไปกลับมาวางบนโต๊ะ พร้อมแสดงคำเตือนจากรัฐ
        /// </summary>
        public void AcknowledgeReprintWarningFromTerminal()
        {
            if (PendingReprintDocument == null)
            {
                return;
            }

            DocumentDataSO docToReprint = PendingReprintDocument;
            PendingReprintDocument = null;

            if (deskItemSpawner != null)
            {
                deskItemSpawner.SpawnSideQuestDocument(docToReprint);
            }

            TrashBinInteractable trashBin = FindFirstObjectByType<TrashBinInteractable>();
            trashBin?.ClearTrashStack();

            const string stateWarning =
                "[OFFICIAL STATE WARNING]: You have discarded a classified State Intel document! " +
                "The document has been reprinted to your desk. If you neglect or discard State Intel ONE MORE TIME, " +
                "you will be immediately ARRESTED for Dereliction of Duty!";

            PlayRadioClip(radioMessageClip);
            ShowSystemNotice(stateWarning);

            if (UI.DocumentViewerUI.Instance != null)
            {
                UI.DocumentViewerUI.Instance.OpenCustomDocument("URGENT WARNING FROM STATE COMMAND", stateWarning);
            }
        }

        /// <summary>
        /// เรียกเมื่อผู้เล่นกดดึงเอกสารล่าสุดกลับมาจากถังขยะ (Stack.Pop)
        /// </summary>
        public void HandleDocumentRecoveredFromTrash(DocumentDataSO recoveredDoc)
        {
            if (recoveredDoc == null)
            {
                return;
            }

            if (PendingReprintDocument == recoveredDoc)
            {
                PendingReprintDocument = null;
            }

            ShowSystemNotice($"Recovered '{recoveredDoc.DocumentTitle}' from the Trash Bin and placed it back on the desk.");
        }

        /// <summary>
        /// เรียกจาก GameManager เมื่อผู้เล่นตัดสินใจต่อรถ 1 คัน เพื่อตรวจว่าตรงกับรถต้องสงสัยใน Side Quest หรือไม่
        /// </summary>
        public void NotifyVehicleDecision(VehicleDataSO vehicle, PlayerDecision decision)
        {
            if (ActiveSideQuest == null || vehicle == null || ActiveSideQuest.SuspectVehicleData == null)
            {
                return;
            }

            if (vehicle == ActiveSideQuest.SuspectVehicleData ||
                string.Equals(vehicle.FrontLicensePlate, ActiveSideQuest.SuspectVehicleData.FrontLicensePlate, StringComparison.OrdinalIgnoreCase))
            {
                bool isAnomalySuspect = vehicle.EffectiveStatus == NPCStatus.Anomaly;
                bool handledCorrectly = (isAnomalySuspect && decision == PlayerDecision.Eliminate) ||
                                        (!isAnomalySuspect && decision == PlayerDecision.Deny);

                if (handledCorrectly)
                {
                    CompleteQuest(ActiveSideQuest);
                }
                else
                {
                    FailActiveSideQuest($"Suspect vehicle ({vehicle.FrontLicensePlate}) was mishandled!");
                }
            }
        }

        public void FailActiveSideQuest(string reason)
        {
            if (ActiveSideQuest == null)
            {
                return;
            }

            QuestDataSO failedQuest = ActiveSideQuest;
            ActiveSideQuest = null;
            completedQuestIds.Add(failedQuest.QuestId);
            CleanupSideQuestPaper(failedQuest);

            PlayRadioClip(radioMessageClip);
            OnQuestCompleted?.Invoke(failedQuest);
            ShowSystemNotice($"[SIDE QUEST FAILED] '{failedQuest.QuestTitle}': {reason}");
        }

        private void CleanupSideQuestPaper(QuestDataSO quest)
        {
            if (quest == null)
            {
                return;
            }

            if (PendingReprintDocument != null && PendingReprintDocument == quest.QuestIntelDocument)
            {
                PendingReprintDocument = null;
            }

            if (deskItemSpawner == null)
            {
                deskItemSpawner = FindFirstObjectByType<DeskItemSpawner>();
            }
            deskItemSpawner?.ClearActiveSideQuestDocument(equipmentManager);

            // ล้างถังขยะเฉพาะเมื่อเอกสารในถังขยะเป็นของเควสต์ที่เพิ่งเคลียร์เสร็จ (เช่น Fake Intel)
            TrashBinInteractable trashBin = FindFirstObjectByType<TrashBinInteractable>();
            if (trashBin != null && quest.IsFakeIntelQuest)
            {
                trashBin.ClearTrashStack();
            }
        }

        private void GrantQuestRewards(QuestDataSO quest)
        {
            if (quest.RewardDeskSpawnIndex >= 0 && deskItemSpawner != null)
            {
                deskItemSpawner.SpawnEntry(quest.RewardDeskSpawnIndex);
            }

            if (quest.RewardEquipmentSlotIndex >= 0 && equipmentManager != null)
            {
                equipmentManager.UnlockSlot(quest.RewardEquipmentSlotIndex, equipImmediately: false);
            }
        }

        private QuestDataSO FindQuestById(string questId)
        {
            if (mainQuest != null && mainQuest.QuestId == questId)
            {
                return mainQuest;
            }

            foreach (QuestDataSO q in sideQuests)
            {
                if (q != null && q.QuestId == questId)
                {
                    return q;
                }
            }

            return null;
        }

        private void PlayRadioClip(AudioClip clip)
        {
            if (radioAudioSource != null && clip != null)
            {
                radioAudioSource.PlayOneShot(clip);
            }
        }
    }
}
