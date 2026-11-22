using System.Collections.Generic;
using NightStand.Core;
using NightStand.Data;
using NightStand.Equipment;
using UnityEngine;

namespace NightStand.Items
{
    /// <summary>
    /// ถังขยะในป้อมยาม ใช้โครงสร้าง Stack<DocumentDataSO> (LIFO ความจุ 1 ชิ้นล่าสุด)
    /// สำหรับทิ้งเอกสารหลอก (Fake Intel) และดึงคืนได้เฉพาะเอกสารแผ่นล่าสุดที่เพิ่งทิ้งไปเท่านั้น
    /// </summary>
    public class TrashBinInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private EquipmentManager equipmentManager;
        [SerializeField] private AIPartnerManager aiPartnerManager;
        [SerializeField] private DeskItemSpawner deskItemSpawner;
        [SerializeField] private GameObject trashedPaperVisual;

        // [Data Structure: Stack<DocumentDataSO> - LIFO Single-Slot Trash Stack]
        // Stores only the most recently discarded document (Capacity = 1).
        // When a new document is pushed, any older document is cleared and permanently lost.
        // Time Complexity: Clear O(1), Push O(1), Pop O(1), Peek O(1)
        private readonly Stack<DocumentDataSO> trashStack = new Stack<DocumentDataSO>(1);

        public int TrashedCount => trashStack.Count;

        public string InteractionPrompt
        {
            get
            {
                if (equipmentManager != null && equipmentManager.HeldDocument != null)
                {
                    return $"Throw '{equipmentManager.HeldDocument.DocumentTitle}' into Trash Bin (Stack.Push)";
                }

                if (trashStack.Count > 0)
                {
                    DocumentDataSO topDoc = trashStack.Peek();
                    string title = topDoc != null ? topDoc.DocumentTitle : "Document";
                    return $"Retrieve Last Discarded: '{title}' (Stack.Pop)";
                }

                return "Trash Bin (Empty - Hold a Side Quest document to discard)";
            }
        }

        private void Awake()
        {
            if (equipmentManager == null) equipmentManager = FindFirstObjectByType<EquipmentManager>();
            if (aiPartnerManager == null) aiPartnerManager = FindFirstObjectByType<AIPartnerManager>();
            if (deskItemSpawner == null) deskItemSpawner = FindFirstObjectByType<DeskItemSpawner>();
            UpdateVisual();
        }

        public void Interact(GameObject interactor)
        {
            // กรณีถือเอกสารอยู่ในมือ -> ทิ้งลงถังขยะ (Stack.Push โดยลบชิ้นก่อนหน้าทิ้งทันที)
            if (equipmentManager != null && equipmentManager.HeldDocument != null)
            {
                DocumentInteractable heldDoc = equipmentManager.HeldDocument;
                if (!heldDoc.IsSideQuestDocument)
                {
                    aiPartnerManager?.ShowSystemNotice("Do not throw away essential booth documents! Placed back on desk.");
                    equipmentManager.ReturnHeldDocumentToDesk();
                    return;
                }

                DocumentDataSO docData = heldDoc.DocumentData;
                PushSingleLatestDocument(docData);
                equipmentManager.DiscardHeldSideQuestDocument();

                if (aiPartnerManager != null)
                {
                    aiPartnerManager.HandleSideQuestDocumentTrashed(docData);
                }

                return;
            }

            // กรณีมือไม่ได้ถือเอกสาร และมีเอกสารล่าสุดอยู่ในถังขยะ -> กู้คืนเอกสารล่าสุด (Stack.Pop)
            if (trashStack.Count > 0)
            {
                DocumentDataSO recoveredDoc = PopLatestDocument();
                if (recoveredDoc != null && deskItemSpawner != null)
                {
                    deskItemSpawner.SpawnSideQuestDocument(recoveredDoc);
                    aiPartnerManager?.HandleDocumentRecoveredFromTrash(recoveredDoc);
                }
                return;
            }

            aiPartnerManager?.ShowSystemNotice("Trash Bin is empty. Hold a suspicious Side Quest document and press [E] to discard it.");
        }

        // [Operation: Bounded LIFO Push O(1) - Keeps only the 1 most recent discarded document]
        private void PushSingleLatestDocument(DocumentDataSO docData)
        {
            if (docData == null)
            {
                return;
            }

            // ลบเอกสารชิ้นก่อนหน้าทิ้งทันที เก็บได้เฉพาะชิ้นล่าสุดที่เพิ่งทิ้งเท่านั้น
            trashStack.Clear();
            trashStack.Push(docData);
            UpdateVisual();
        }

        // [Operation: LIFO Pop O(1) - Retrieves the most recent discarded document]
        public DocumentDataSO PopLatestDocument()
        {
            if (trashStack.Count == 0)
            {
                return null;
            }

            DocumentDataSO doc = trashStack.Pop();
            UpdateVisual();
            return doc;
        }

        public void ClearTrashStack()
        {
            trashStack.Clear();
            UpdateVisual();
        }

        private void UpdateVisual()
        {
            if (trashedPaperVisual != null)
            {
                trashedPaperVisual.SetActive(trashStack.Count > 0);
            }
        }
    }
}
