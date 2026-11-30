using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace NightStand.Data
{
    [Serializable]
    public struct ResidentRecord
    {
        public string residentName;
        public string houseNumber;
        public string licensePlate;
        public string vehicleInfo;
        public string profileNote;
    }

    /// <summary>
    /// ข้อมูลเอกสารบนโต๊ะป้อมยาม (รายชื่อลูกบ้าน, บัตรผ่าน, บันทึก) สำหรับแสดงบน 2D UI Overlay
    /// </summary>
    [CreateAssetMenu(fileName = "NewDocumentData", menuName = "Night Stand/Data/Document Data")]
    public class DocumentDataSO : ScriptableObject
    {
        [Header("Document Info")]
        [SerializeField] private string documentTitle = "Inspection Document";
        [SerializeField] private DocumentType documentType = DocumentType.ResidentList;
        [SerializeField] private Sprite documentSprite;

        [Header("Content")]
        [TextArea(4, 10)]
        [SerializeField] private string bodyText;

        [Header("Resident Records (Optional - สำหรับ ResidentList)")]
        [SerializeField] private List<ResidentRecord> residentRecords = new List<ResidentRecord>();

        [Header("360° Inspector & Side Quest Metadata")]
        [Tooltip("ข้อความลับ/ตราประทับด้านหลังกระดาษ จะเห็นเมื่อกด F หมุนดูด้านหลัง 360 องศา")]
        [TextArea(2, 3)]
        [SerializeField] private string hiddenBackClueText = "OFFICIAL GUARD BOOTH DOCUMENT";

        [SerializeField] private bool isSideQuestDocument = false;
        [Tooltip("หากเป็นเอกสารปลอม (Fake Intel) ผู้เล่นต้องนำไปทิ้งที่ถังขยะ (Trash Bin) หรือไม่หลงเชื่อ")]
        [SerializeField] private bool isFakeDocument = false;
        [SerializeField] private string linkedQuestId;

        public string DocumentTitle => documentTitle;
        public DocumentType DocumentType => documentType;
        public Sprite DocumentSprite => documentSprite;
        public string BodyText => bodyText;
        public IReadOnlyList<ResidentRecord> ResidentRecords => residentRecords;
        public string HiddenBackClueText => hiddenBackClueText;
        public bool IsSideQuestDocument => isSideQuestDocument;
        public bool IsFakeDocument => isFakeDocument;
        public string LinkedQuestId => linkedQuestId;

        /// <summary>
        /// รวมข้อความสำหรับแสดงผลบน DocumentViewerUI
        /// </summary>
        public string GetFormattedContent()
        {
            StringBuilder sb = new StringBuilder();

            if (!string.IsNullOrWhiteSpace(bodyText))
            {
                sb.AppendLine(bodyText.Trim());
            }

            if (residentRecords != null && residentRecords.Count > 0)
            {
                if (sb.Length > 0)
                {
                    sb.AppendLine();
                }

                foreach (ResidentRecord record in residentRecords)
                {
                    if (!string.IsNullOrWhiteSpace(record.profileNote))
                    {
                        sb.AppendLine($"• <b>{record.houseNumber}</b> | <b>{record.residentName}</b> | {record.licensePlate} ({record.vehicleInfo})\n   <color=#B8C7DC>Note: {record.profileNote}</color>");
                    }
                    else
                    {
                        sb.AppendLine($"• House {record.houseNumber} | {record.residentName} | Plate: {record.licensePlate} ({record.vehicleInfo})");
                    }
                }
            }

            return sb.ToString().Trim();
        }
    }
}
