using System;
using System.Collections.Generic;
using NightStand.Items;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NightStand.Equipment
{
    [Serializable]
    public class EquipmentSlot
    {
        public string slotLabel = "Slot";
        public EquipmentItemBase itemInstance;
        public bool unlocked = true;
    }

    /// <summary>
    /// ระบบ Equipment (2p): ถือของมือขวาได้ทีละ 1 ชิ้น สลับช่องด้วยปุ่ม 1, 2, 3 หรือ Scroll Wheel
    /// </summary>
    public class EquipmentManager : MonoBehaviour
    {
        [Header("Hand Anchor & Camera")]
        [SerializeField] private Transform rightHandAnchor;
        [SerializeField] private Transform playerCamera;

        [Header("3 Equipment Slots (1 = Flashlight, 2 = Key, 3 = Eliminator)")]
        // [Data Structure: List<EquipmentSlot> - Indexed Equipment Inventory]
        // Holds the player's right-hand equipment slots (1-3) for instant slot switching.
        // Time Complexity: EquipSlot(index) O(1) random access
        [SerializeField] private List<EquipmentSlot> slots = new List<EquipmentSlot>(3);
        [SerializeField] private int startingSlotIndex = 0;

        public event Action<int, EquipmentItemBase> OnEquipmentChanged;

        public Transform PlayerCamera => playerCamera;
        public int CurrentSlotIndex { get; private set; } = -1;
        public EquipmentItemBase CurrentItem { get; private set; }
        public DocumentInteractable HeldDocument { get; private set; }
        public bool HasEquippedItem => CurrentItem != null || HeldDocument != null;
        public bool IsInputEnabled { get; private set; } = true;
        public IReadOnlyList<EquipmentSlot> Slots => slots;

        private void Awake()
        {
            if (playerCamera == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null)
                {
                    playerCamera = cam.transform;
                }
            }

            DeactivateAllItems();
        }

        private void Start()
        {
            if (slots.Count > 0 && startingSlotIndex >= 0 && startingSlotIndex < slots.Count)
            {
                EquipSlot(startingSlotIndex);
            }
            else
            {
                OnEquipmentChanged?.Invoke(-1, null);
            }
        }

        private void Update()
        {
            if (!IsInputEnabled || slots.Count == 0)
            {
                return;
            }

            HandleSlotSwitchInput();
        }

        public void SetEquipmentInputEnabled(bool enabled)
        {
            IsInputEnabled = enabled;
        }

        public bool TryUseCurrentItem()
        {
            if (!IsInputEnabled)
            {
                return false;
            }

            if (HeldDocument != null)
            {
                HeldDocument.OpenOverlayView();
                return true;
            }

            if (CurrentItem == null)
            {
                return false;
            }

            return CurrentItem.TryUse();
        }

        public Transform GetActiveHeldTransform()
        {
            if (HeldDocument != null)
            {
                return HeldDocument.transform;
            }

            return CurrentItem != null ? CurrentItem.transform : null;
        }

        public void HoldDocument(DocumentInteractable doc)
        {
            if (doc == null)
            {
                return;
            }

            GetComponent<ItemInspectorController>()?.CancelFlourishIfActive();

            if (HeldDocument != null && HeldDocument != doc)
            {
                ReturnHeldDocumentToDesk();
            }

            if (CurrentItem != null)
            {
                CurrentItem.gameObject.SetActive(false);
            }

            HeldDocument = doc;
            doc.AttachToHand(rightHandAnchor);
            OnEquipmentChanged?.Invoke(CurrentSlotIndex, CurrentItem);
        }

        public void ReturnHeldDocumentToDesk()
        {
            if (HeldDocument == null)
            {
                return;
            }

            GetComponent<ItemInspectorController>()?.CancelFlourishIfActive();

            DocumentInteractable doc = HeldDocument;
            HeldDocument = null;
            doc.ReturnToDeskSpot();

            if (CurrentItem != null)
            {
                CurrentItem.gameObject.SetActive(true);
            }

            OnEquipmentChanged?.Invoke(CurrentSlotIndex, CurrentItem);
        }

        public void DiscardHeldSideQuestDocument()
        {
            if (HeldDocument == null)
            {
                return;
            }

            GetComponent<ItemInspectorController>()?.CancelFlourishIfActive();

            DocumentInteractable doc = HeldDocument;
            HeldDocument = null;
            Destroy(doc.gameObject);

            if (CurrentItem != null)
            {
                CurrentItem.gameObject.SetActive(true);
            }

            OnEquipmentChanged?.Invoke(CurrentSlotIndex, CurrentItem);
        }

        public void EquipSlot(int index)
        {
            if (index < 0 || index >= slots.Count)
            {
                return;
            }

            if (HeldDocument != null)
            {
                ReturnHeldDocumentToDesk();
            }

            EquipmentSlot targetSlot = slots[index];
            if (!targetSlot.unlocked || targetSlot.itemInstance == null)
            {
                return;
            }

            if (CurrentSlotIndex == index && CurrentItem == targetSlot.itemInstance)
            {
                return;
            }

            if (CurrentItem != null)
            {
                CurrentItem.OnUnequip();
            }

            CurrentSlotIndex = index;
            CurrentItem = targetSlot.itemInstance;
            CurrentItem.OnEquip(this);

            OnEquipmentChanged?.Invoke(CurrentSlotIndex, CurrentItem);
        }

        public void UnequipCurrent()
        {
            if (CurrentItem != null)
            {
                CurrentItem.OnUnequip();
            }

            CurrentSlotIndex = -1;
            CurrentItem = null;
            OnEquipmentChanged?.Invoke(-1, null);
        }

        /// <summary>
        /// ปลดล็อกหรือเพิ่มอุปกรณ์ใหม่เข้าสู่ Slot (รองรับระบบ Quest / AI Partner ใน Phase 4)
        /// </summary>
        public void UnlockSlot(int index, bool equipImmediately = false)
        {
            if (index < 0 || index >= slots.Count)
            {
                return;
            }

            slots[index].unlocked = true;
            if (equipImmediately)
            {
                EquipSlot(index);
            }
        }

        private void HandleSlotSwitchInput()
        {
            if (Keyboard.current != null)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame) EquipSlot(0);
                else if (Keyboard.current.digit2Key.wasPressedThisFrame) EquipSlot(1);
                else if (Keyboard.current.digit3Key.wasPressedThisFrame) EquipSlot(2);
            }

            if (Mouse.current != null)
            {
                float scrollY = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    CycleSlot(scrollY > 0f ? -1 : 1);
                }
            }
        }

        private void CycleSlot(int direction)
        {
            if (slots.Count == 0)
            {
                return;
            }

            int start = CurrentSlotIndex < 0 ? 0 : CurrentSlotIndex;
            for (int step = 1; step <= slots.Count; step++)
            {
                int candidate = (start + direction * step + slots.Count) % slots.Count;
                if (slots[candidate].unlocked && slots[candidate].itemInstance != null)
                {
                    EquipSlot(candidate);
                    return;
                }
            }
        }

        private void DeactivateAllItems()
        {
            foreach (EquipmentSlot slot in slots)
            {
                if (slot != null && slot.itemInstance != null)
                {
                    if (rightHandAnchor != null && slot.itemInstance.transform.parent != rightHandAnchor)
                    {
                        slot.itemInstance.transform.SetParent(rightHandAnchor, false);
                    }

                    slot.itemInstance.gameObject.SetActive(false);
                }
            }
        }
    }
}
