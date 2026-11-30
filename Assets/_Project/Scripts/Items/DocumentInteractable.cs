using NightStand.Core;
using NightStand.Data;
using NightStand.Equipment;
using NightStand.UI;
using NightStand.Vehicle;
using TMPro;
using UnityEngine;

namespace NightStand.Items
{
    /// <summary>
    /// เอกสารที่วางบนโต๊ะป้อมยาม (รายชื่อลูกบ้าน / บัตรผ่าน) กด E เพื่อเปิดดูแบบ 2D UI Overlay
    /// </summary>
    public class DocumentInteractable : MonoBehaviour, IInteractable
    {
        [Header("Document Data")]
        [SerializeField] private DocumentDataSO documentData;
        [SerializeField] private string promptOverride;

        [Header("Dynamic Vehicle Pass (Optional)")]
        [Tooltip("เปิดใช้เมื่อเอกสารชิ้นนี้เป็นบัตรผ่านของรถคันปัจจุบันที่จอดรอหน้าด่าน")]
        [SerializeField] private bool showCurrentVehiclePass = false;
        [SerializeField] private VehicleSpawner vehicleSpawner;

        [Header("3D Back-Side Clue (For 360° F-Key Inspect)")]
        [SerializeField] private TMP_Text backSideClueTextMesh;

        public static DocumentInteractable ActiveDeskVehiclePass { get; private set; }

        public DocumentDataSO DocumentData => documentData;
        public string DocumentTitle => showCurrentVehiclePass
            ? "Vehicle Entry Pass"
            : (documentData != null ? documentData.DocumentTitle : "Document");
        public bool IsSideQuestDocument => documentData != null && documentData.IsSideQuestDocument;
        public bool IsHeldInHand { get; private set; }

        private Transform deskParent;
        private Vector3 deskLocalPos;
        private Quaternion deskLocalRot;
        private Vector3 deskLocalScale;
        private Collider docCollider;
        private bool savedInitialTransform;

        public string InteractionPrompt
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(promptOverride))
                {
                    return promptOverride;
                }

                return $"Pick up {DocumentTitle} (Hold / Inspect [G][F] / Click to Read)";
            }
        }

        private void Awake()
        {
            docCollider = GetComponent<Collider>();
            SaveDeskTransformIfNeeded();
            FormatPaperTextMeshLayout();
            RefreshBackSideClueText();

            if (showCurrentVehiclePass)
            {
                ActiveDeskVehiclePass = this;
                if (vehicleSpawner == null)
                {
                    vehicleSpawner = FindFirstObjectByType<VehicleSpawner>();
                }

                // ซ่อนบัตรบนโต๊ะไว้ก่อนจนกว่าผู้เล่นจะไปรับบัตรจากคนขับรถ
                gameObject.SetActive(false);
            }
        }

        public void SetPassOnDesk(bool visible)
        {
            if (showCurrentVehiclePass)
            {
                if (!visible && IsHeldInHand)
                {
                    EquipmentManager eq = FindFirstObjectByType<EquipmentManager>();
                    if (eq != null && eq.HeldDocument == this)
                    {
                        eq.ReturnHeldDocumentToDesk();
                    }
                }

                gameObject.SetActive(visible);
                if (visible)
                {
                    RefreshBackSideClueText();
                }
            }
        }

        public void SetDocumentData(DocumentDataSO data)
        {
            documentData = data;
            RefreshBackSideClueText();
        }

        public void AttachToHand(Transform handAnchor)
        {
            SaveDeskTransformIfNeeded();
            IsHeldInHand = true;

            if (docCollider != null)
            {
                docCollider.enabled = false;
            }

            if (handAnchor != null)
            {
                transform.SetParent(handAnchor, false);
                transform.localPosition = new Vector3(0f, 0.02f, 0.08f);
                transform.localRotation = Quaternion.Euler(55f, 0f, 0f);
            }

            RefreshBackSideClueText();
        }

        public void ReturnToDeskSpot()
        {
            IsHeldInHand = false;
            transform.SetParent(deskParent, false);
            transform.localPosition = deskLocalPos;
            transform.localRotation = deskLocalRot;
            transform.localScale = deskLocalScale;

            if (docCollider != null)
            {
                docCollider.enabled = true;
            }
        }

        public void Interact(GameObject interactor)
        {
            EquipmentManager eq = interactor != null
                ? interactor.GetComponentInChildren<EquipmentManager>()
                : FindFirstObjectByType<EquipmentManager>();

            if (eq != null && !IsHeldInHand)
            {
                eq.HoldDocument(this);
                string pickLine = showCurrentVehiclePass
                    ? "Driver's entry pass... let's click to read it or press [F] to check the back stamp."
                    : (IsSideQuestDocument
                        ? $"Picked up '{DocumentTitle}'. Better press [F] to verify the seal on the back too."
                        : "Resident Registry... names, plates, car colors, and personal profiles.");
                PlayerMonologueUI.Speak(pickLine, 3.8f);
                return;
            }

            OpenOverlayView();
        }

        public void OpenOverlayView()
        {
            if (DocumentViewerUI.Instance == null)
            {
                Debug.LogWarning("[DocumentInteractable] DocumentViewerUI.Instance is missing in scene.");
                return;
            }

            if (showCurrentVehiclePass)
            {
                OpenVehiclePassOverlay();
                return;
            }

            if (documentData != null)
            {
                DocumentViewerUI.Instance.OpenDocument(documentData);
            }
            else
            {
                Debug.LogWarning($"[DocumentInteractable] No DocumentDataSO assigned on {name}.");
            }
        }

        private void SaveDeskTransformIfNeeded()
        {
            if (savedInitialTransform)
            {
                return;
            }

            savedInitialTransform = true;
            deskParent = transform.parent;
            deskLocalPos = transform.localPosition;
            deskLocalRot = transform.localRotation;
            deskLocalScale = transform.localScale;
        }

        private void FormatPaperTextMeshLayout()
        {
            Vector3 baseScale = savedInitialTransform ? deskLocalScale : transform.localScale;
            float paperW = Mathf.Max(0.08f, Mathf.Abs(baseScale.x));
            float paperH = Mathf.Max(0.10f, Mathf.Abs(baseScale.z));

            // ชดเชยสัดส่วนแกน X/Z ของแผ่นกระดาษ (0.32 x 0.42) เพื่อไม่ให้ฟอนต์ยืดสูง และบีบขอบเขตข้อความให้อยู่ในกรอบกระดาษเสมอ
            const float worldUnitScale = 0.08f;
            Vector3 correctedTmpScale = new Vector3(worldUnitScale / paperW, worldUnitScale / paperH, 1f);
            Vector2 paddedRectSize = new Vector2(
                Mathf.Max(0.08f, paperW - 0.052f) / worldUnitScale,
                Mathf.Max(0.10f, paperH - 0.068f) / worldUnitScale
            );

            Transform frontLabelTr = transform.Find("FrontLabel3D");
            if (frontLabelTr != null)
            {
                TMP_Text frontTmp = frontLabelTr.GetComponent<TMP_Text>();
                if (frontTmp != null)
                {
                    frontLabelTr.localScale = correctedTmpScale;
                    frontTmp.rectTransform.sizeDelta = paddedRectSize;
                    frontTmp.textWrappingMode = TextWrappingModes.Normal;
                    frontTmp.overflowMode = TextOverflowModes.Ellipsis;
                    frontTmp.enableAutoSizing = true;
                    frontTmp.fontSizeMin = 0.90f;
                    frontTmp.fontSizeMax = 1.60f;
                    frontTmp.lineSpacing = 8f;
                    frontTmp.alignment = TextAlignmentOptions.Center;
                }
            }

            if (backSideClueTextMesh != null)
            {
                backSideClueTextMesh.transform.localScale = correctedTmpScale;
                backSideClueTextMesh.rectTransform.sizeDelta = paddedRectSize;
                backSideClueTextMesh.textWrappingMode = TextWrappingModes.Normal;
                backSideClueTextMesh.overflowMode = TextOverflowModes.Ellipsis;
                backSideClueTextMesh.enableAutoSizing = true;
                backSideClueTextMesh.fontSizeMin = 0.72f;
                backSideClueTextMesh.fontSizeMax = 1.24f;
                backSideClueTextMesh.lineSpacing = 10f;
                backSideClueTextMesh.alignment = TextAlignmentOptions.Center;
            }
        }

        private void RefreshBackSideClueText()
        {
            FormatPaperTextMeshLayout();

            if (backSideClueTextMesh == null)
            {
                return;
            }

            if (showCurrentVehiclePass)
            {
                if (vehicleSpawner == null) vehicleSpawner = FindFirstObjectByType<VehicleSpawner>();
                VehicleController current = vehicleSpawner != null ? vehicleSpawner.CurrentVehicle : null;
                if (current != null && current.VehicleData != null && current.VehicleData.NpcData != null)
                {
                    NPCDataSO npc = current.VehicleData.NpcData;
                    if (npc.Status == NPCStatus.Normal_Invalid && !string.IsNullOrWhiteSpace(npc.InvalidReason))
                    {
                        bool hasStampIssue =
                            npc.InvalidReason.IndexOf("Expired", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            npc.InvalidReason.IndexOf("Permit", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            npc.InvalidReason.IndexOf("Watchlist", System.StringComparison.OrdinalIgnoreCase) >= 0;

                        if (hasStampIssue)
                        {
                            backSideClueTextMesh.text = $"[BACK STAMP]\nNOTICE: {npc.InvalidReason}";
                            return;
                        }
                    }

                    // แสดงตราปลอมเฉพาะเคสที่ปลอมแปลงเอกสาร/ป้ายโดยตรง เพื่อไม่ให้ผู้เล่นพลิกหลังบัตรเช็ก Anomaly ทุกคันได้ฟรีๆ
                    AnomalyDataSO effAnom = current.VehicleData.EffectiveAnomalyData;
                    if (current.VehicleData.IsAnomalyVehicle &&
                        effAnom != null &&
                        !string.IsNullOrEmpty(effAnom.AnomalyName) &&
                        effAnom.AnomalyName.IndexOf("Fake", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        backSideClueTextMesh.text = "[BACK STAMP]\nSMUDGED / UNREGISTERED INK SEAL";
                        return;
                    }
                }

                backSideClueTextMesh.text = "[BACK STAMP]\nNIGHT STAND VILLAGE\nSTANDARD ENTRY PASS SEAL";
                return;
            }

            if (documentData != null && !string.IsNullOrWhiteSpace(documentData.HiddenBackClueText))
            {
                backSideClueTextMesh.text = documentData.HiddenBackClueText;
            }
        }

        private void OpenVehiclePassOverlay()
        {
            if (vehicleSpawner == null)
            {
                vehicleSpawner = FindFirstObjectByType<VehicleSpawner>();
            }

            VehicleController currentVehicle = vehicleSpawner != null ? vehicleSpawner.CurrentVehicle : null;
            if (currentVehicle == null || currentVehicle.VehicleData == null)
            {
                DocumentViewerUI.Instance.OpenCustomDocument(
                    "Village Entry Pass",
                    "No vehicle currently waiting at the checkpoint.",
                    documentData != null ? documentData.DocumentSprite : null
                );
                return;
            }

            VehicleDataSO vData = currentVehicle.VehicleData;
            NPCDataSO npc = vData.NpcData;
            string npcName = npc != null ? npc.NpcName : "-";
            string house = npc != null && !string.IsNullOrWhiteSpace(npc.HouseNumber) ? npc.HouseNumber : "-";
            string note = npc != null && !string.IsNullOrWhiteSpace(npc.InvalidReason)
                ? $"\nPass Note: {npc.InvalidReason}"
                : "\nPass Status: Standard Entry Permit";

            string passContent =
                $"Driver Name: {npcName}\n" +
                $"House Number: {house}\n" +
                $"Vehicle Model / Color: {vData.VehicleModel} ({vData.VehicleColorName})\n" +
                $"Front License Plate: {vData.FrontLicensePlate}\n" +
                $"Rear License Plate: {vData.RearLicensePlate}{note}\n\n" +
                "[Tip: Press F while holding this pass to rotate 360° and inspect the back stamp!]";

            DocumentViewerUI.Instance.OpenCustomDocument(
                documentData != null ? documentData.DocumentTitle : "Village Entry Pass",
                passContent,
                documentData != null ? documentData.DocumentSprite : null
            );
        }
    }
}
