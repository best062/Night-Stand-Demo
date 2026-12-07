using System.Collections;
using NightStand.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NightStand.Equipment
{
    /// <summary>
    /// ระบบตรวจสอบวัตถุในมือ 2 รูปแบบ:
    /// 1. กด G (CS2 / Valorant Style): หมุนควง/พลิกดูอุปกรณ์หรือเอกสารที่ถืออยู่ในมือขวา
    /// 2. กด F (360° Clue Investigation): ดึงวัตถุที่ถือมาไว้กลางจอ หมุนดูได้ 360 องศาทุกทิศทางเพื่อหาคำใบ้/ตราประทับที่ซ่อนอยู่ด้านหลัง
    /// </summary>
    public class ItemInspectorController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private EquipmentManager equipmentManager;
        [SerializeField] private Transform inspectCenterAnchor;
        [SerializeField] private Light inspectLight;
        [SerializeField] private TMP_Text inspectHintText;

        [Header("G - Flourish Inspect (CS2 / Valorant Style)")]
        [SerializeField] private float flourishDuration = 1.35f;

        [Header("F - 360° Clue Inspect Settings")]
        [SerializeField] private float rotateSensitivity = 0.45f;
        [SerializeField] private float keyboardRotateSpeed = 130f;
        [SerializeField] private float minZoomDistance = 0.32f;
        [SerializeField] private float maxZoomDistance = 0.85f;

        public bool Is360Inspecting { get; private set; }
        public bool IsFlourishing { get; private set; }

        private Transform inspectedTarget;
        private Transform originalParent;
        private Vector3 originalLocalPos;
        private Quaternion originalLocalRot;
        private Vector3 originalLocalScale;
        private float currentZoomDistance = 0.52f;
        private Coroutine flourishCoroutine;

        private void Awake()
        {
            if (playerController == null) playerController = GetComponentInParent<FirstPersonController>();
            if (equipmentManager == null) equipmentManager = GetComponentInParent<EquipmentManager>();

            if (inspectLight != null)
            {
                inspectLight.enabled = false;
            }
        }

        private void Update()
        {
            if (Keyboard.current == null)
            {
                return;
            }

            if (Is360Inspecting)
            {
                Handle360RotationInput();

                if (Keyboard.current.fKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    Exit360Inspect();
                }
                return;
            }

            if (playerController != null && !playerController.IsGameplayInputEnabled)
            {
                return;
            }

            // กด Q เพื่อวางเอกสารที่ถืออยู่ในมือกลับลงบนโต๊ะ
            if (Keyboard.current.qKey.wasPressedThisFrame && equipmentManager != null && equipmentManager.HeldDocument != null)
            {
                CancelFlourishIfActive();
                equipmentManager.ReturnHeldDocumentToDesk();
                return;
            }

            // กด G: CS2 / Valorant Flourish Inspect
            if (Keyboard.current.gKey.wasPressedThisFrame)
            {
                TriggerFlourishInspect();
            }

            // กด F: 360° Clue Investigation Mode
            if (Keyboard.current.fKey.wasPressedThisFrame)
            {
                Enter360Inspect();
            }
        }

        public void TriggerFlourishInspect()
        {
            if (Is360Inspecting || IsFlourishing || equipmentManager == null)
            {
                return;
            }

            Transform target = equipmentManager.GetActiveHeldTransform();
            if (target == null)
            {
                return;
            }

            flourishCoroutine = StartCoroutine(FlourishRoutine(target));
        }

        public void Enter360Inspect()
        {
            if (Is360Inspecting || equipmentManager == null)
            {
                return;
            }

            CancelFlourishIfActive();

            Transform target = equipmentManager.GetActiveHeldTransform();
            if (target == null || inspectCenterAnchor == null)
            {
                return;
            }

            Is360Inspecting = true;
            inspectedTarget = target;
            originalParent = target.parent;
            originalLocalPos = target.localPosition;
            originalLocalRot = target.localRotation;
            originalLocalScale = target.localScale;

            currentZoomDistance = 0.52f;
            inspectCenterAnchor.localPosition = new Vector3(0f, 0f, currentZoomDistance);

            target.SetParent(inspectCenterAnchor, false);
            target.localPosition = Vector3.zero;
            target.localRotation = Quaternion.identity;

            if (inspectLight != null)
            {
                inspectLight.enabled = true;
            }

            if (playerController != null)
            {
                playerController.SetGameplayInputEnabled(false);
                playerController.SetCursorLocked(true);
            }

            if (inspectHintText != null)
            {
                inspectHintText.text = "[360° INSPECT MODE] Move or Drag Mouse / WASD+QE: Rotate 360° | Scroll: Zoom | [F / ESC]: Exit";
            }
        }

        public void Exit360Inspect()
        {
            if (!Is360Inspecting)
            {
                return;
            }

            if (inspectedTarget != null && originalParent != null)
            {
                inspectedTarget.SetParent(originalParent, false);
                inspectedTarget.localPosition = originalLocalPos;
                inspectedTarget.localRotation = originalLocalRot;
                inspectedTarget.localScale = originalLocalScale;
            }

            inspectedTarget = null;
            Is360Inspecting = false;

            if (inspectLight != null)
            {
                inspectLight.enabled = false;
            }

            if (playerController != null)
            {
                playerController.SetGameplayInputEnabled(true);
            }

            if (inspectHintText != null)
            {
                inspectHintText.text = "[1-3 / 0] Equip or Empty Hands  |  [G] Flourish  |  [F] 360° Inspect  |  [Q] Put Down Doc";
            }
        }

        public void CancelFlourishIfActive()
        {
            if (flourishCoroutine != null && inspectedTarget != null)
            {
                StopCoroutine(flourishCoroutine);
                inspectedTarget.localPosition = originalLocalPos;
                inspectedTarget.localRotation = originalLocalRot;
            }

            flourishCoroutine = null;
            IsFlourishing = false;
        }

        private void Handle360RotationInput()
        {
            if (inspectedTarget == null)
            {
                Exit360Inspect();
                return;
            }

            Transform cam = playerController != null ? playerController.PlayerCamera : inspectCenterAnchor;

            if (Mouse.current != null)
            {
                if (Cursor.lockState == CursorLockMode.Locked || Mouse.current.leftButton.isPressed)
                {
                    Vector2 delta = Mouse.current.delta.ReadValue() * rotateSensitivity;
                    delta.x = Mathf.Clamp(delta.x, -35f, 35f);
                    delta.y = Mathf.Clamp(delta.y, -35f, 35f);
                    inspectedTarget.Rotate(cam.up, -delta.x, Space.World);
                    inspectedTarget.Rotate(cam.right, delta.y, Space.World);
                }

                float scroll = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f && inspectCenterAnchor != null)
                {
                    currentZoomDistance = Mathf.Clamp(currentZoomDistance - Mathf.Sign(scroll) * 0.05f, minZoomDistance, maxZoomDistance);
                    inspectCenterAnchor.localPosition = new Vector3(0f, 0f, currentZoomDistance);
                }
            }

            if (Keyboard.current != null)
            {
                float yaw = 0f;
                float pitch = 0f;
                float roll = 0f;

                if (Keyboard.current.aKey.isPressed) yaw += 1f;
                if (Keyboard.current.dKey.isPressed) yaw -= 1f;
                if (Keyboard.current.wKey.isPressed) pitch += 1f;
                if (Keyboard.current.sKey.isPressed) pitch -= 1f;
                if (Keyboard.current.qKey.isPressed) roll += 1f;
                if (Keyboard.current.eKey.isPressed) roll -= 1f;

                float dt = Time.unscaledDeltaTime * keyboardRotateSpeed;
                inspectedTarget.Rotate(cam.up, yaw * dt, Space.World);
                inspectedTarget.Rotate(cam.right, pitch * dt, Space.World);
                inspectedTarget.Rotate(cam.forward, roll * dt, Space.World);
            }
        }

        private IEnumerator FlourishRoutine(Transform target)
        {
            IsFlourishing = true;
            inspectedTarget = target;
            originalLocalPos = target.localPosition;
            originalLocalRot = target.localRotation;

            float elapsed = 0f;
            while (elapsed < flourishDuration && target != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / flourishDuration);
                float smooth = Mathf.SmoothStep(0f, 1f, t);

                // ยกขึ้นมาด้านหน้าเล็กน้อย หมุนควง 360 องศา + เอียงพลิกซ้าย-ขวาสไตล์ CS2 / Valorant
                float lift = Mathf.Sin(t * Mathf.PI) * 0.08f;
                float tiltX = Mathf.Sin(t * Mathf.PI * 2f) * 28f;
                float spinY = smooth * 360f;
                float rollZ = Mathf.Sin(t * Mathf.PI) * 35f;

                target.localPosition = originalLocalPos + new Vector3(-lift * 0.6f, lift, lift * 0.4f);
                target.localRotation = originalLocalRot * Quaternion.Euler(tiltX, spinY, rollZ);
                yield return null;
            }

            if (target != null)
            {
                target.localPosition = originalLocalPos;
                target.localRotation = originalLocalRot;
            }

            inspectedTarget = null;
            flourishCoroutine = null;
            IsFlourishing = false;
        }
    }
}
