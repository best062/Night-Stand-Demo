using NightStand.Equipment;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightStand.UI
{
    /// <summary>
    /// แสดงชื่ออุปกรณ์ที่ถืออยู่และไฮไลต์ช่อง 1-2-3 บน HUD
    /// </summary>
    public class EquipmentSlotUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EquipmentManager equipmentManager;
        [SerializeField] private TMP_Text activeItemNameText;
        [SerializeField] private Image[] slotBackgrounds;
        [SerializeField] private Image[] slotAccentBars;

        [Header("Colors")]
        [SerializeField] private Color normalSlotColor = new Color(0.08f, 0.10f, 0.14f, 0.82f);
        [SerializeField] private Color selectedSlotColor = new Color(0.16f, 0.24f, 0.34f, 0.96f);
        [SerializeField] private Color normalAccentColor = new Color(0.28f, 0.32f, 0.38f, 0.5f);
        [SerializeField] private Color selectedAccentColor = new Color(1f, 0.82f, 0.22f, 1f);

        private void Awake()
        {
            if (equipmentManager == null)
            {
                equipmentManager = FindFirstObjectByType<EquipmentManager>();
            }
        }

        private void OnEnable()
        {
            if (equipmentManager != null)
            {
                equipmentManager.OnEquipmentChanged += HandleEquipmentChanged;
            }
        }

        private void OnDisable()
        {
            if (equipmentManager != null)
            {
                equipmentManager.OnEquipmentChanged -= HandleEquipmentChanged;
            }
        }

        private void Start()
        {
            if (equipmentManager != null)
            {
                HandleEquipmentChanged(equipmentManager.CurrentSlotIndex, equipmentManager.CurrentItem);
            }
        }

        private void HandleEquipmentChanged(int slotIndex, EquipmentItemBase item)
        {
            if (activeItemNameText != null)
            {
                if (equipmentManager != null && equipmentManager.HeldDocument != null)
                {
                    activeItemNameText.text = $"Holding: {equipmentManager.HeldDocument.DocumentTitle}  <size=80%><color=#A8D0E6>([Click] Read | [G/F] Inspect | [Q] Put Down)</color></size>";
                }
                else if (item != null)
                {
                    activeItemNameText.text = $"{item.DisplayName}  <size=78%><color=#9AAEC4>([{slotIndex + 1} / 0 / X] Holster to Empty Hands)</color></size>";
                }
                else
                {
                    activeItemNameText.text = "Empty Hands  <size=78%><color=#9AAEC4>([1-3] Equip Tool)</color></size>";
                }
            }

            bool holdingDoc = equipmentManager != null && equipmentManager.HeldDocument != null;
            int highlightedIndex = holdingDoc ? -1 : slotIndex;

            if (slotBackgrounds != null)
            {
                for (int i = 0; i < slotBackgrounds.Length; i++)
                {
                    if (slotBackgrounds[i] != null)
                    {
                        slotBackgrounds[i].color = i == highlightedIndex ? selectedSlotColor : normalSlotColor;
                    }
                }
            }

            if (slotAccentBars != null)
            {
                for (int i = 0; i < slotAccentBars.Length; i++)
                {
                    if (slotAccentBars[i] != null)
                    {
                        slotAccentBars[i].color = i == highlightedIndex ? selectedAccentColor : normalAccentColor;
                    }
                }
            }
        }
    }
}
