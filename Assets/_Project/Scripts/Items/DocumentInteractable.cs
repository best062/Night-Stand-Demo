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

        private void RefreshBackSideClueText()
        {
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
                        backSideClueTextMesh.text = $"[BACK STAMP]\nWARNING: {npc.InvalidReason}";
                        return;
                    }

                    if (current.VehicleData.IsAnomalyVehicle)
                    {
                        backSideClueTextMesh.text = "[BACK STAMP]\nUNVERIFIED / ANOMALOUS SEAL";
                        return;
                    }
                }

                backSideClueTextMesh.text = "[BACK STAMP]\nVILLAGE PASS - VERIFIED SEAL";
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
