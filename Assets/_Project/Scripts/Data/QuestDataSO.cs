using UnityEngine;

namespace NightStand.Data
{
    public enum QuestCategory
    {
        MainQuest,
        SideQuest
    }

    /// <summary>
    /// ข้อมูลภารกิจที่มอบหมายโดยเพื่อนร่วมงาน AI (Quest 5p)
    /// </summary>
    [CreateAssetMenu(fileName = "NewQuestData", menuName = "Night Stand/Data/Quest Data")]
    public class QuestDataSO : ScriptableObject
    {
        [Header("Quest Identity")]
        [SerializeField] private string questId;
        [SerializeField] private string questTitle = "New Quest";
        [SerializeField] private QuestCategory category = QuestCategory.SideQuest;
        [SerializeField] private GameWave triggerWave = GameWave.Wave1;

        [TextArea(2, 4)]
        [SerializeField] private string description;

        [Header("AI Partner Radio Messages")]
        [TextArea(2, 3)]
        [SerializeField] private string partnerIntroMessage;

        [TextArea(2, 3)]
        [SerializeField] private string partnerCompleteMessage;

        [Header("Rewards (Item Spawn / Equipment Unlock)")]
        [Tooltip("Index ของ Entry ใน DeskItemSpawner ที่จะเสกของรางวัลเมื่อทำสำเร็จ (-1 = ไม่เสก)")]
        [SerializeField] private int rewardDeskSpawnIndex = -1;

        [Tooltip("Index ของ Slot ใน EquipmentManager ที่จะปลดล็อกทันทีเมื่อทำสำเร็จ (-1 = ไม่ปลดล็อกอัตโนมัติ)")]
        [SerializeField] private int rewardEquipmentSlotIndex = -1;

        [Header("Side Quest Intel & Suspect Vehicle (Phase 5)")]
        [Tooltip("เอกสารคำใบ้ที่จะถูกพิมพ์ลงบนโต๊ะป้อมยามเมื่อกดรับ Side Quest ที่ตู้ Terminal")]
        [SerializeField] private DocumentDataSO questIntelDocument;

        [Tooltip("รถต้องสงสัยจากข้อมูลรัฐที่จะถูกส่งเข้าคิว VehicleSpawner เมื่อรับเควสต์นี้")]
        [SerializeField] private VehicleDataSO suspectVehicleData;

        [Tooltip("หากเป็น Side Quest เอกสารหลอก (Fake Intel) วิธีผ่านคือเอาเอกสารไปทิ้งถังขยะ")]
        [SerializeField] private bool isFakeIntelQuest = false;

        public string QuestId => string.IsNullOrWhiteSpace(questId) ? name : questId;
        public string QuestTitle => questTitle;
        public QuestCategory Category => category;
        public GameWave TriggerWave => triggerWave;
        public string Description => description;
        public string PartnerIntroMessage => partnerIntroMessage;
        public string PartnerCompleteMessage => partnerCompleteMessage;
        public int RewardDeskSpawnIndex => rewardDeskSpawnIndex;
        public int RewardEquipmentSlotIndex => rewardEquipmentSlotIndex;
        public DocumentDataSO QuestIntelDocument => questIntelDocument;
        public VehicleDataSO SuspectVehicleData => suspectVehicleData;
        public bool IsFakeIntelQuest => isFakeIntelQuest;
    }
}
