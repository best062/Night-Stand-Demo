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
        [SerializeField] private int startingSlotIndex = -1;
        [Tooltip("เปิดเพื่อให้เริ่มกะด้วยมือเปล่า ไม่ต้องถืออุปกรณ์ค้างไว้ตลอดเวลา")]
        [SerializeField] private bool startEmptyHanded = true;

        public event Action<int, EquipmentItemBase> OnEquipmentChanged;

        public Transform PlayerCamera => playerCamera;
        public int CurrentSlotIndex { get; private set; } = -1;
        public EquipmentItemBase CurrentItem { get; private set; }
        public DocumentInteractable HeldDocument { get; private set; }
        public bool HasEquippedItem => CurrentItem != null || HeldDocument != null;
        public bool IsInputEnabled { get; private set; } = true;
        public IReadOnlyList<EquipmentSlot> Slots => slots;

        private float scrollSwitchCooldown;
        private const float ScrollSwitchCooldownSeconds = 0.12f;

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
            if (!startEmptyHanded && slots.Count > 0 && startingSlotIndex >= 0 && startingSlotIndex < slots.Count)
            {
                EquipSlot(startingSlotIndex);
            }
            else
            {
                UnequipCurrent();
            }
        }

        private void Update()
        {
            if (scrollSwitchCooldown > 0f)
            {
                scrollSwitchCooldown -= Time.unscaledDeltaTime;
            }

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

            ItemInspectorController inspector = GetComponent<ItemInspectorController>();
            if (inspector != null)
            {
                if (inspector.Is360Inspecting) inspector.Exit360Inspect();
                inspector.CancelFlourishIfActive();
            }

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

            ItemInspectorController inspector = GetComponent<ItemInspectorController>();
            if (inspector != null)
            {
                if (inspector.Is360Inspecting) inspector.Exit360Inspect();
                inspector.CancelFlourishIfActive();
            }

            DocumentInteractable doc = HeldDocument;
            HeldDocument = null;
            Destroy(doc.gameObject);

            if (CurrentItem != null)
            {
                CurrentItem.gameObject.SetActive(true);
            }

            OnEquipmentChanged?.Invoke(CurrentSlotIndex, CurrentItem);
        }

        /// <summary>
        /// กดปุ่มช่องเดิมซ้ำเพื่อเก็บของลงเป็นมือเปล่า (Holster) หรือสลับถืออุปกรณ์ช่องใหม่
        /// </summary>
        public void ToggleOrEquipSlot(int index)
        {
            if (HeldDocument == null && CurrentSlotIndex == index && CurrentItem != null)
            {
                UnequipCurrent();
                return;
            }

            EquipSlot(index);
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
            GetComponent<ItemInspectorController>()?.CancelFlourishIfActive();

            if (HeldDocument != null)
            {
                DocumentInteractable doc = HeldDocument;
                HeldDocument = null;
                doc.ReturnToDeskSpot();
            }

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
                if (Keyboard.current.digit1Key.wasPressedThisFrame) ToggleOrEquipSlot(0);
                else if (Keyboard.current.digit2Key.wasPressedThisFrame) ToggleOrEquipSlot(1);
                else if (Keyboard.current.digit3Key.wasPressedThisFrame) ToggleOrEquipSlot(2);
                else if (Keyboard.current.digit0Key.wasPressedThisFrame ||
                         Keyboard.current.xKey.wasPressedThisFrame ||
                         Keyboard.current.backquoteKey.wasPressedThisFrame)
                {
                    UnequipCurrent();
                }
            }

            if (Mouse.current != null && scrollSwitchCooldown <= 0f)
            {
                float scrollY = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    scrollSwitchCooldown = ScrollSwitchCooldownSeconds;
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

            // รวมสถานะมือเปล่า (-1) อยู่ในวงรอบ Scroll Wheel ด้วย (Empty Hands <-> Slot 0 <-> Slot 1 <-> Slot 2)
            int totalStates = slots.Count + 1; // index 0..slots.Count-1, และ slots.Count แทน Empty Hands (-1)
            int currentState = CurrentSlotIndex < 0 ? slots.Count : CurrentSlotIndex;

            for (int step = 1; step <= totalStates; step++)
            {
                int nextState = (currentState + direction * step + totalStates) % totalStates;
                if (nextState == slots.Count)
                {
                    UnequipCurrent();
                    return;
                }

                if (slots[nextState].unlocked && slots[nextState].itemInstance != null)
                {
                    EquipSlot(nextState);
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
