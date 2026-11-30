using NightStand.Data;
using NightStand.Equipment;
using NightStand.Items;
using UnityEngine;

namespace NightStand.Core
{
    public enum TerminalClockState
    {
        WaitingToInsertIDCard,
        WaitingToRetrieveIDCard,
        ClockedInReady,
        WaitingToInsertClockOutCard,
        WaitingToRetrieveClockOutCard,
        ClockedOutComplete
    }

    /// <summary>
    /// ตู้เครื่องตอกบัตรเข้างาน (17:30 -> 18:00 น.), ตอกบัตรออกงาน (06:00 น.),
    /// รับภารกิจด่วน Side Quest และรับคำเตือนจากรัฐเมื่อเผลอทิ้งเอกสารสำคัญ
    /// เป็นตัวเช็กเงื่อนไขหลักอีกตัวก่อนอนุญาตให้ VehicleSpawner เริ่มทำงาน
    /// </summary>
    public class ShiftTerminalBox : MonoBehaviour, IInteractable
    {
        [Header("Visuals & Waypoint")]
        [SerializeField] private GameObject insertedIdCardVisual;
        [SerializeField] private GameObject waypointMarker;
        [SerializeField] private bool billboardWaypoint = true;

        [Header("Dependencies")]
        [SerializeField] private TimeWaveManager timeWaveManager;
        [SerializeField] private AIPartnerManager aiPartnerManager;

        [Header("Audio (Optional)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip cardInsertClip;
        [SerializeField] private AudioClip cardRetrieveClip;
        [SerializeField] private AudioClip questPrintClip;

        public TerminalClockState ClockState { get; private set; } = TerminalClockState.WaitingToInsertIDCard;

        /// <summary>
        /// เงื่อนไขยืนยันว่าผู้เล่นตอกบัตรเข้างานและดึงบัตรเก็บเรียบร้อยแล้ว (ใช้ล็อก VehicleSpawner ไม่ให้เสกรถก่อนเริ่มงาน)
        /// </summary>
        public bool HasCompletedClockIn =>
            ClockState == TerminalClockState.ClockedInReady ||
            ClockState == TerminalClockState.WaitingToInsertClockOutCard ||
            ClockState == TerminalClockState.WaitingToRetrieveClockOutCard ||
            ClockState == TerminalClockState.ClockedOutComplete;

        private Camera mainCam;

        public string InteractionPrompt
        {
            get
            {
                if (ClockState == TerminalClockState.WaitingToInsertIDCard)
                {
                    return "Insert ID Card to Clock In";
                }

                if (ClockState == TerminalClockState.WaitingToRetrieveIDCard)
                {
                    return "Collect ID Card & Start 18:00 Shift";
                }

                if (ClockState == TerminalClockState.WaitingToInsertClockOutCard)
                {
                    return "06:00 AM - Insert ID Card to Clock Out";
                }

                if (ClockState == TerminalClockState.WaitingToRetrieveClockOutCard)
                {
                    return "Collect ID Card & Complete Shift";
                }

                if (aiPartnerManager != null && aiPartnerManager.HasPendingReprintWarningAtTerminal)
                {
                    return "[STATE WARNING] Acknowledge Warning & Reprint Discarded Intel";
                }

                if (aiPartnerManager != null && aiPartnerManager.HasPendingTerminalQuest)
                {
                    QuestDataSO pending = aiPartnerManager.PendingTerminalQuest;
                    return $"Accept Urgent Dispatch: {pending.QuestTitle} (Print Intel to Desk)";
                }

                return "Terminal Standby (Clocked In - No Pending Dispatch)";
            }
        }

        private void Awake()
        {
            if (timeWaveManager == null) timeWaveManager = FindFirstObjectByType<TimeWaveManager>();
            if (aiPartnerManager == null) aiPartnerManager = FindFirstObjectByType<AIPartnerManager>();
            mainCam = Camera.main;

            ClockState = TerminalClockState.WaitingToInsertIDCard;

            if (insertedIdCardVisual != null)
            {
                insertedIdCardVisual.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (timeWaveManager != null)
            {
                timeWaveManager.OnClockInRequired += HandleClockInRequired;
                timeWaveManager.OnClockOutRequired += HandleClockOutRequired;
                timeWaveManager.OnShiftClockedIn += HandleShiftClockedIn;
            }
        }

        private void OnDisable()
        {
            if (timeWaveManager != null)
            {
                timeWaveManager.OnClockInRequired -= HandleClockInRequired;
                timeWaveManager.OnClockOutRequired -= HandleClockOutRequired;
                timeWaveManager.OnShiftClockedIn -= HandleShiftClockedIn;
            }
        }

        private void Start()
        {
            RefreshWaypointVisibility();
        }

        private void LateUpdate()
        {
            if (timeWaveManager != null && timeWaveManager.IsWaitingForClockOut &&
                ClockState == TerminalClockState.ClockedInReady)
            {
                ClockState = TerminalClockState.WaitingToInsertClockOutCard;
            }

            RefreshWaypointVisibility();

            if (billboardWaypoint && waypointMarker != null && waypointMarker.activeSelf)
            {
                if (mainCam == null) mainCam = Camera.main;
                if (mainCam != null)
                {
                    waypointMarker.transform.LookAt(
                        waypointMarker.transform.position + mainCam.transform.forward,
                        mainCam.transform.up
                    );
                }
            }
        }

        private void HandleClockInRequired()
        {
            if (ClockState == TerminalClockState.WaitingToInsertIDCard)
            {
                aiPartnerManager?.ShowSystemNotice("18:00 Shift Time! Time is paused. Go to the Terminal Box and press [E] to Clock In with your ID Card!");
            }
            RefreshWaypointVisibility();
        }

        private void HandleShiftClockedIn()
        {
            if (ClockState == TerminalClockState.WaitingToInsertIDCard ||
                ClockState == TerminalClockState.WaitingToRetrieveIDCard)
            {
                ClockState = TerminalClockState.ClockedInReady;
                if (insertedIdCardVisual != null) insertedIdCardVisual.SetActive(false);
            }
            RefreshWaypointVisibility();
        }

        private void HandleClockOutRequired()
        {
            ClockState = TerminalClockState.WaitingToInsertClockOutCard;
            RefreshWaypointVisibility();
        }

        public void Interact(GameObject interactor)
        {
            // 1. Pre-Shift Clock-In: Insert ID Card
            if (ClockState == TerminalClockState.WaitingToInsertIDCard)
            {
                ClockState = TerminalClockState.WaitingToRetrieveIDCard;
                if (insertedIdCardVisual != null) insertedIdCardVisual.SetActive(true);
                PlayClip(cardInsertClip);
                aiPartnerManager?.ShowSystemNotice("ID Card inserted into Terminal. Press [E] again to retrieve your ID Card and begin the 18:00 shift!");
                RefreshWaypointVisibility();
                return;
            }

            // 2. Pre-Shift Clock-In: Retrieve ID Card -> Start 18:00 Shift & Unlock VehicleSpawner!
            if (ClockState == TerminalClockState.WaitingToRetrieveIDCard)
            {
                ClockState = TerminalClockState.ClockedInReady;
                if (insertedIdCardVisual != null) insertedIdCardVisual.SetActive(false);
                PlayClip(cardRetrieveClip);
                timeWaveManager?.ClockInAndStartShift();
                RefreshWaypointVisibility();
                return;
            }

            // 3. 06:00 AM Clock-Out: Insert ID Card
            if (ClockState == TerminalClockState.WaitingToInsertClockOutCard)
            {
                ClockState = TerminalClockState.WaitingToRetrieveClockOutCard;
                if (insertedIdCardVisual != null) insertedIdCardVisual.SetActive(true);
                PlayClip(cardInsertClip);
                aiPartnerManager?.ShowSystemNotice("Clock-Out ID Card inserted. Press [E] again to retrieve your ID Card and finish the shift.");
                RefreshWaypointVisibility();
                return;
            }

            // 4. 06:00 AM Clock-Out: Retrieve ID Card -> Complete Shift & Show Ending!
            if (ClockState == TerminalClockState.WaitingToRetrieveClockOutCard)
            {
                ClockState = TerminalClockState.ClockedOutComplete;
                if (insertedIdCardVisual != null) insertedIdCardVisual.SetActive(false);
                PlayClip(cardRetrieveClip);
                RefreshWaypointVisibility();
                timeWaveManager?.ConfirmClockOutAndEndShift();
                return;
            }

            // 5. State Warning & Reprint after discarding Real State Intel (1st Warning)
            if (aiPartnerManager != null && aiPartnerManager.HasPendingReprintWarningAtTerminal)
            {
                PlayClip(questPrintClip);
                aiPartnerManager.AcknowledgeReprintWarningFromTerminal();
                RefreshWaypointVisibility();
                return;
            }

            // 6. Receive Pending Side Quest & Spawn Intel Document on Desk
            if (aiPartnerManager != null && aiPartnerManager.HasPendingTerminalQuest)
            {
                PlayClip(questPrintClip);
                aiPartnerManager.AcceptPendingQuestFromTerminal();
                RefreshWaypointVisibility();
                return;
            }

            // 7. Return / Archive Held Completed Side Quest Document into Terminal (Fallback)
            EquipmentManager eq = interactor != null
                ? interactor.GetComponentInChildren<EquipmentManager>()
                : FindFirstObjectByType<EquipmentManager>();
            if (eq != null && eq.HeldDocument != null && eq.HeldDocument.IsSideQuestDocument)
            {
                DocumentDataSO heldData = eq.HeldDocument.DocumentData;
                bool isCleared = heldData != null &&
                                 !string.IsNullOrEmpty(heldData.LinkedQuestId) &&
                                 aiPartnerManager != null &&
                                 aiPartnerManager.IsQuestCompleted(heldData.LinkedQuestId);
                if (isCleared)
                {
                    PlayClip(cardInsertClip);
                    eq.DiscardHeldSideQuestDocument();
                    aiPartnerManager?.ShowSystemNotice("Completed Side Quest dispatch returned and archived in the Terminal.");
                    return;
                }
            }

            aiPartnerManager?.ShowSystemNotice("No new dispatches waiting at the Terminal.");
        }

        public void RefreshWaypointVisibility()
        {
            if (waypointMarker == null)
            {
                return;
            }

            bool needClockInOrOut = ClockState == TerminalClockState.WaitingToInsertIDCard ||
                                    ClockState == TerminalClockState.WaitingToRetrieveIDCard ||
                                    ClockState == TerminalClockState.WaitingToInsertClockOutCard ||
                                    ClockState == TerminalClockState.WaitingToRetrieveClockOutCard;
            bool hasPendingQuest = aiPartnerManager != null &&
                                   (aiPartnerManager.HasPendingTerminalQuest || aiPartnerManager.HasPendingReprintWarningAtTerminal);
            bool shouldShow = needClockInOrOut || hasPendingQuest;
            if (waypointMarker.activeSelf != shouldShow)
            {
                waypointMarker.SetActive(shouldShow);
            }
        }

        private void PlayClip(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
