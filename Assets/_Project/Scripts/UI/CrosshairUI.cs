using NightStand.Core;
using NightStand.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightStand.UI
{
    /// <summary>
    /// แสดงจุด Crosshair กลางจอและข้อความแจ้งเตือนเมื่อเล็งไปยังวัตถุที่ Interact ได้
    /// แยก Sub-Canvas อัตโนมัติและหลีกเลี่ยง SetActive/สร้าง String ซ้ำ เพื่อป้องกันอาการกระตุกตอนหันเมาส์เร็วๆ
    /// </summary>
    public class CrosshairUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private Image crosshairImage;
        [SerializeField] private TMP_Text interactionPromptText;

        [Header("Appearance")]
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color interactableColor = Color.yellow;

        private Canvas promptSubCanvas;
        private string lastPromptRaw = string.Empty;
        private bool lastHadTarget = true;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = FindFirstObjectByType<FirstPersonController>();
            }

            IsolateDynamicHudElements();
        }

        private void IsolateDynamicHudElements()
        {
            // แยก Sub-Canvas ให้ข้อความ Prompt และจุด Crosshair เพื่อไม่ให้การเปลี่ยนข้อความ/สีไปสั่ง Rebuild MainHUD_Canvas ทั้งจอ
            if (interactionPromptText != null)
            {
                interactionPromptText.raycastTarget = false;
                promptSubCanvas = interactionPromptText.GetComponent<Canvas>();
                if (promptSubCanvas == null)
                {
                    promptSubCanvas = interactionPromptText.gameObject.AddComponent<Canvas>();
                }
                promptSubCanvas.overrideSorting = false;
            }

            if (crosshairImage != null)
            {
                crosshairImage.raycastTarget = false;
                Canvas crossSub = crosshairImage.GetComponent<Canvas>();
                if (crossSub == null)
                {
                    crossSub = crosshairImage.gameObject.AddComponent<Canvas>();
                }
                crossSub.overrideSorting = false;
            }
        }

        private void OnEnable()
        {
            if (playerController != null)
            {
                playerController.OnHoverInteractableChanged += HandleHoverChanged;
            }
        }

        private void OnDisable()
        {
            if (playerController != null)
            {
                playerController.OnHoverInteractableChanged -= HandleHoverChanged;
            }
        }

        private void Start()
        {
            HandleHoverChanged(null);
        }

        private void Update()
        {
            // อัปเดตข้อความเฉพาะกรณีเล็งค้างที่วัตถุเดิมแต่สถานะข้อความเปลี่ยน (เช่น Driver Impatient)
            if (lastHadTarget && playerController != null && playerController.CurrentInteractable != null)
            {
                RefreshPromptTextIfChanged(playerController.CurrentInteractable);
            }
        }

        private void HandleHoverChanged(IInteractable interactable)
        {
            bool hasTarget = interactable != null;

            if (hasTarget != lastHadTarget)
            {
                lastHadTarget = hasTarget;

                if (crosshairImage != null)
                {
                    crosshairImage.color = hasTarget ? interactableColor : normalColor;
                }

                if (interactionPromptText != null)
                {
                    // ใช้ .enabled แทน gameObject.SetActive เพื่อไม่ให้เกิด Hierarchy Layout Dirty ตอนกวาดเป้าเล็งเร็วๆ
                    interactionPromptText.enabled = hasTarget;
                }

                if (!hasTarget)
                {
                    lastPromptRaw = string.Empty;
                }
            }

            if (hasTarget)
            {
                RefreshPromptTextIfChanged(interactable);
            }
        }

        private void RefreshPromptTextIfChanged(IInteractable interactable)
        {
            if (interactionPromptText == null || interactable == null)
            {
                return;
            }

            string raw = interactable.InteractionPrompt ?? string.Empty;
            if (string.Equals(raw, lastPromptRaw, System.StringComparison.Ordinal))
            {
                return;
            }

            lastPromptRaw = raw;
            interactionPromptText.text = $"[E / Click] {raw}";
        }
    }
}
