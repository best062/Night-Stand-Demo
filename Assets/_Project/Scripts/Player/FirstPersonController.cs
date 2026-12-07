using System;
using NightStand.Core;
using NightStand.Equipment;
using NightStand.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NightStand.Player
{
    /// <summary>
    /// ควบคุมตัวละครมุมมองบุคคลที่หนึ่ง (WASD, Smooth Mouse Look ใน LateUpdate)
    /// และระบบ Zero-Alloc Cached Raycast Interact เพื่อความลื่นไหลสูงสุดตอนสะบัดเมาส์เร็วๆ ในไฟล์ Build
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 4.5f;
        [SerializeField] private float sprintSpeed = 6.5f;
        [SerializeField] private float gravity = -19.62f;

        [Header("Mouse Look")]
        [SerializeField] private Transform playerCamera;
        [SerializeField] private float mouseSensitivity = 0.15f;
        [SerializeField] private float maxLookAngle = 85f;
        [Tooltip("กรองอาการกระตุกจากเมาส์ 1000Hz+ ตอนเฟรมเรตแกว่งโดยไม่เกิด Input Lag (ค่ายิ่งสูงยิ่งตอบสนองไว)")]
        [SerializeField, Range(20f, 120f)] private float mouseMicroSmoothSpeed = 65f;

        [Header("Interaction")]
        [SerializeField] private float interactDistance = 3.0f;
        [SerializeField] private LayerMask interactLayerMask = ~0;

        [Header("Equipment (Optional)")]
        [SerializeField] private EquipmentManager equipmentManager;

        public event Action<IInteractable> OnHoverInteractableChanged;

        public IInteractable CurrentInteractable { get; private set; }
        public bool IsCursorLocked => Cursor.lockState == CursorLockMode.Locked;
        public bool IsGameplayInputEnabled { get; private set; } = true;
        public float LastCursorLockRequestTime { get; private set; } = -10f;
        public Transform PlayerCamera => playerCamera;
        public LayerMask InteractLayerMask => interactLayerMask;

        private CharacterController characterController;
        private float verticalVelocity;
        private float cameraPitch;
        private float targetYaw;
        private Vector2 smoothedMouseDelta;
        private float sensitivityMultiplier = 1f;
        private bool invertMouseY;
        private bool wantsCursorLocked;
        private bool wasLockedInLateUpdate;
        private int framesSincePointerLocked;
        private int relockConsumedFrame = -1;

        // Lightweight isolated WebGL Pointer Lock Hint Overlay
        private GameObject pointerHintCanvasObj;
        private TMP_Text pointerHintText;

        // Zero-Alloc Raycast & Collider Cache (ป้องกันการเดินหา GetComponentInParent ซ้ำทุกเฟรม)
        private readonly RaycastHit[] raycastHitBuffer = new RaycastHit[8];
        private Collider lastHitCollider;
        private IInteractable lastResolvedInteractable;
        private float raycastIntervalTimer;
        private const float HoverRaycastInterval = 0.025f; // 40 Hz

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            targetYaw = transform.eulerAngles.y;

            if (playerCamera == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null)
                {
                    playerCamera = cam.transform;
                }
            }

            if (equipmentManager == null)
            {
                equipmentManager = GetComponentInChildren<EquipmentManager>();
            }
        }

        private void Start()
        {
            targetYaw = transform.eulerAngles.y;
            EnsureWebGLPointerHintOverlay();
            SetCursorLocked(IsGameplayInputEnabled);
        }

        private void Update()
        {
            UpdatePointerHintOverlay();

            if (!IsGameplayInputEnabled)
            {
                smoothedMouseDelta = Vector2.zero;
                return;
            }

            if (wantsCursorLocked && Cursor.lockState != CursorLockMode.Locked)
            {
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                    (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
                {
                    SetCursorLocked(true);
                    relockConsumedFrame = Time.frameCount;
                }
            }

            if (GameSettingsManager.Instance == null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SetCursorLocked(!IsCursorLocked);
            }

            HandleMovement();

            raycastIntervalTimer -= Time.unscaledDeltaTime;
            if (raycastIntervalTimer <= 0f)
            {
                raycastIntervalTimer = HoverRaycastInterval;
                PerformInteractionRaycast();
            }

            HandleInteractionInput();
        }

        private void LateUpdate()
        {
            bool isLockedNow = IsCursorLocked;
            if (isLockedNow)
            {
                if (!wasLockedInLateUpdate)
                {
                    framesSincePointerLocked = 0;
                    smoothedMouseDelta = Vector2.zero;
                }
                else
                {
                    framesSincePointerLocked++;
                }
            }
            else
            {
                framesSincePointerLocked = 0;
            }
            wasLockedInLateUpdate = isLockedNow;

            if (!IsGameplayInputEnabled || !isLockedNow)
            {
                return;
            }

            // หมุนมุมกล้องใน LateUpdate หลัง CharacterController.Move เสร็จสิ้น เพื่อให้เฟรมภาพนิ่งสนิทไม่สั่นเหลื่อมเฟรม
            HandleMouseLook();
        }

        public void SetGameplayInputEnabled(bool enabled)
        {
            IsGameplayInputEnabled = enabled;
            smoothedMouseDelta = Vector2.zero;
            if (enabled)
            {
                targetYaw = transform.eulerAngles.y;
            }

            SetCursorLocked(enabled);

            if (equipmentManager != null)
            {
                equipmentManager.SetEquipmentInputEnabled(enabled);
            }

            if (!enabled && CurrentInteractable != null)
            {
                CurrentInteractable = null;
                lastHitCollider = null;
                lastResolvedInteractable = null;
                OnHoverInteractableChanged?.Invoke(null);
            }
        }

        public void SetCursorLocked(bool locked)
        {
            wantsCursorLocked = locked;
            if (locked)
            {
                LastCursorLockRequestTime = Time.unscaledTime;
                framesSincePointerLocked = 0;
            }

            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
            UpdatePointerHintOverlay();
        }

        public void SetSensitivityMultiplier(float multiplier, bool invertY)
        {
            sensitivityMultiplier = Mathf.Clamp(multiplier, 0.2f, 3.0f);
            invertMouseY = invertY;
        }

        private void HandleMouseLook()
        {
            if (playerCamera == null || Mouse.current == null)
            {
                return;
            }

            // กรอง Delta กระโดด 1-2 เฟรมแรกหลัง Browser เพิ่งล็อกเมาส์ (WebGL Pointer Lock API Spike)
            if (framesSincePointerLocked < 2)
            {
                smoothedMouseDelta = Vector2.zero;
                return;
            }

            Vector2 rawDelta = Mouse.current.delta.ReadValue() * (mouseSensitivity * sensitivityMultiplier);
            rawDelta.x = Mathf.Clamp(rawDelta.x, -45f, 45f);
            rawDelta.y = Mathf.Clamp(rawDelta.y, -45f, 45f);

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.0005f, 0.05f);
            float blend = 1f - Mathf.Exp(-mouseMicroSmoothSpeed * dt);
            smoothedMouseDelta = Vector2.Lerp(smoothedMouseDelta, rawDelta, blend);

            float pitchDelta = invertMouseY ? smoothedMouseDelta.y : -smoothedMouseDelta.y;
            cameraPitch = Mathf.Clamp(cameraPitch + pitchDelta, -maxLookAngle, maxLookAngle);
            targetYaw += smoothedMouseDelta.x;

            transform.rotation = Quaternion.Euler(0f, targetYaw, 0f);
            playerCamera.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }

        private void EnsureWebGLPointerHintOverlay()
        {
            if (pointerHintCanvasObj != null)
            {
                return;
            }

            pointerHintCanvasObj = new GameObject("Runtime_WebGLPointerHintCanvas");
            pointerHintCanvasObj.transform.SetParent(transform, false);
            Canvas canvas = pointerHintCanvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 940;

            CanvasScaler scaler = pointerHintCanvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            GameObject pillObj = new GameObject("PointerHintPill");
            pillObj.transform.SetParent(pointerHintCanvasObj.transform, false);
            Image bg = pillObj.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.05f, 0.085f, 0.88f);
            bg.raycastTarget = false;
            RectTransform pillRT = bg.rectTransform;
            pillRT.anchorMin = new Vector2(0.5f, 1f);
            pillRT.anchorMax = new Vector2(0.5f, 1f);
            pillRT.pivot = new Vector2(0.5f, 1f);
            pillRT.anchoredPosition = new Vector2(0f, -18f);
            pillRT.sizeDelta = new Vector2(490f, 36f);

            GameObject txtObj = new GameObject("HintText");
            txtObj.transform.SetParent(pillObj.transform, false);
            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = "Click screen to lock mouse  |  [P] Pause & Settings";
            tmp.fontSize = 15.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = new Color(1f, 0.88f, 0.42f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            RectTransform txtRT = tmp.rectTransform;
            txtRT.anchorMin = Vector2.zero;
            txtRT.anchorMax = Vector2.one;
            txtRT.offsetMin = new Vector2(10f, 2f);
            txtRT.offsetMax = new Vector2(-10f, -2f);

            pointerHintText = tmp;
            pointerHintCanvasObj.SetActive(false);
        }

        private void UpdatePointerHintOverlay()
        {
            if (pointerHintCanvasObj == null)
            {
                return;
            }

            bool onTitle = MainMenuUI.Instance != null && MainMenuUI.Instance.IsTitleActive;
            bool isGameOver = GameManager.Instance != null && GameManager.Instance.IsGameOver;
            bool shouldShow = !onTitle && !isGameOver &&
                              IsGameplayInputEnabled && wantsCursorLocked &&
                              Cursor.lockState != CursorLockMode.Locked;

            if (pointerHintCanvasObj.activeSelf != shouldShow)
            {
                pointerHintCanvasObj.SetActive(shouldShow);
            }
        }

        private void HandleMovement()
        {
            if (Keyboard.current == null)
            {
                return;
            }

            float horizontal = 0f;
            float vertical = 0f;

            if (Keyboard.current.aKey.isPressed) horizontal -= 1f;
            if (Keyboard.current.dKey.isPressed) horizontal += 1f;
            if (Keyboard.current.sKey.isPressed) vertical -= 1f;
            if (Keyboard.current.wKey.isPressed) vertical += 1f;

            Vector3 moveDirection = new Vector3(horizontal, 0f, vertical);
            if (moveDirection.sqrMagnitude > 1f)
            {
                moveDirection.Normalize();
            }
            moveDirection = transform.TransformDirection(moveDirection);

            float currentSpeed = Keyboard.current.leftShiftKey.isPressed ? sprintSpeed : moveSpeed;

            if (characterController.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = moveDirection * currentSpeed + Vector3.up * verticalVelocity;
            characterController.Move(velocity * Time.deltaTime);
        }

        private void PerformInteractionRaycast()
        {
            if (playerCamera == null)
            {
                return;
            }

            Ray ray = new Ray(playerCamera.position, playerCamera.forward);
            int hitCount = Physics.RaycastNonAlloc(
                ray,
                raycastHitBuffer,
                interactDistance,
                interactLayerMask,
                QueryTriggerInteraction.Collide
            );

            Collider closestCollider = null;
            float closestDist = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = raycastHitBuffer[i].collider;
                if (col == null || col == characterController || col.transform.IsChildOf(transform))
                {
                    continue;
                }

                float d = raycastHitBuffer[i].distance;
                if (d < closestDist)
                {
                    closestDist = d;
                    closestCollider = col;
                }
            }

            IInteractable hitInteractable = null;
            if (closestCollider != null)
            {
                if (ReferenceEquals(closestCollider, lastHitCollider))
                {
                    hitInteractable = lastResolvedInteractable;
                }
                else
                {
                    lastHitCollider = closestCollider;
                    lastResolvedInteractable = closestCollider.GetComponentInParent<IInteractable>();
                    hitInteractable = lastResolvedInteractable;
                }
            }
            else
            {
                lastHitCollider = null;
                lastResolvedInteractable = null;
            }

            if (!ReferenceEquals(hitInteractable, CurrentInteractable))
            {
                CurrentInteractable = hitInteractable;
                OnHoverInteractableChanged?.Invoke(CurrentInteractable);
            }
        }

        private void HandleInteractionInput()
        {
            bool pressedInteract = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
            bool clickedLeft = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                               IsCursorLocked && Time.frameCount != relockConsumedFrame;

            if (!pressedInteract && !clickedLeft)
            {
                return;
            }

            // อัปเดต Raycast ทันทีในเฟรมที่ผู้เล่นกดปุ่มเพื่อให้การกดแม่นยำระดับเฟรมต่อเฟรม
            PerformInteractionRaycast();

            if (pressedInteract && CurrentInteractable != null)
            {
                CurrentInteractable.Interact(gameObject);
                return;
            }

            if (clickedLeft)
            {
                if (equipmentManager != null && equipmentManager.TryUseCurrentItem())
                {
                    return;
                }

                if (CurrentInteractable != null)
                {
                    CurrentInteractable.Interact(gameObject);
                }
            }
        }
    }
}
