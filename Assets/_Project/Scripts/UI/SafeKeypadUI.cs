using NightStand.Items;
using NightStand.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NightStand.UI
{
    /// <summary>
    /// หน้าต่าง UI กดรหัสตู้เซฟ 4 หลัก (รองรับทั้งการคลิกปุ่มบนจอและการกดปุ่มตัวเลขบนคีย์บอร์ด)
    /// </summary>
    public class SafeKeypadUI : MonoBehaviour
    {
        public static SafeKeypadUI Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text displayCodeText;
        [SerializeField] private TMP_Text statusMessageText;
        [SerializeField] private Transform keypadGridContainer;
        [SerializeField] private Button closeButton;

        [Header("Player Reference")]
        [SerializeField] private FirstPersonController playerController;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        private SafeBoxInteractable currentSafe;
        private string currentInput = string.Empty;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (playerController == null)
            {
                playerController = FindFirstObjectByType<FirstPersonController>();
            }

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(CloseKeypad);
            }

            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void Start()
        {
            BuildKeypadButtons();
        }

        private void Update()
        {
            if (!IsOpen || Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseKeypad();
                return;
            }

            if (Keyboard.current.backspaceKey.wasPressedThisFrame)
            {
                ClearInput();
                return;
            }

            if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)
            {
                SubmitInput();
                return;
            }

            CheckDigitKey(Keyboard.current.digit0Key, "0");
            CheckDigitKey(Keyboard.current.digit1Key, "1");
            CheckDigitKey(Keyboard.current.digit2Key, "2");
            CheckDigitKey(Keyboard.current.digit3Key, "3");
            CheckDigitKey(Keyboard.current.digit4Key, "4");
            CheckDigitKey(Keyboard.current.digit5Key, "5");
            CheckDigitKey(Keyboard.current.digit6Key, "6");
            CheckDigitKey(Keyboard.current.digit7Key, "7");
            CheckDigitKey(Keyboard.current.digit8Key, "8");
            CheckDigitKey(Keyboard.current.digit9Key, "9");
        }

        public void OpenKeypad(SafeBoxInteractable safe)
        {
            currentSafe = safe;
            currentInput = string.Empty;
            UpdateDisplay("ENTER 4-DIGIT CODE");

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            if (playerController != null)
            {
                playerController.SetGameplayInputEnabled(false);
            }
        }

        public void CloseKeypad()
        {
            currentSafe = null;
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }

            if (playerController != null)
            {
                playerController.SetGameplayInputEnabled(true);
            }
        }

        private void CheckDigitKey(UnityEngine.InputSystem.Controls.KeyControl key, string digit)
        {
            if (key != null && key.wasPressedThisFrame)
            {
                AppendDigit(digit);
            }
        }

        private void AppendDigit(string digit)
        {
            if (currentInput.Length >= 4)
            {
                return;
            }

            currentInput += digit;
            UpdateDisplay("READY");
        }

        private void ClearInput()
        {
            currentInput = string.Empty;
            UpdateDisplay("CLEARED");
        }

        private void SubmitInput()
        {
            if (currentSafe == null)
            {
                return;
            }

            if (currentSafe.TrySubmitCode(currentInput))
            {
                UpdateDisplay("UNLOCKED!");
                CloseKeypad();
            }
            else
            {
                currentInput = string.Empty;
                UpdateDisplay("ACCESS DENIED - WRONG CODE");
            }
        }

        private void UpdateDisplay(string status)
        {
            if (displayCodeText != null)
            {
                displayCodeText.text = string.IsNullOrEmpty(currentInput) ? "_ _ _ _" : currentInput;
            }

            if (statusMessageText != null)
            {
                statusMessageText.text = status;
            }
        }

        private void BuildKeypadButtons()
        {
            if (keypadGridContainer == null)
            {
                return;
            }

            foreach (Transform child in keypadGridContainer)
            {
                Destroy(child.gameObject);
            }

            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "CLR", "0", "OK" };
            foreach (string k in keys)
            {
                string keyLabel = k;
                GameObject btnObj = new GameObject($"Key_{keyLabel}");
                btnObj.transform.SetParent(keypadGridContainer, false);

                Image img = btnObj.AddComponent<Image>();
                img.color = keyLabel == "OK"
                    ? new Color(0.15f, 0.55f, 0.25f, 1f)
                    : (keyLabel == "CLR" ? new Color(0.6f, 0.2f, 0.2f, 1f) : new Color(0.22f, 0.26f, 0.32f, 1f));

                Button btn = btnObj.AddComponent<Button>();
                btn.onClick.AddListener(() =>
                {
                    if (keyLabel == "CLR") ClearInput();
                    else if (keyLabel == "OK") SubmitInput();
                    else AppendDigit(keyLabel);
                });

                GameObject txtObj = new GameObject("Text");
                txtObj.transform.SetParent(btnObj.transform, false);
                TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
                tmp.text = keyLabel;
                tmp.fontSize = 22f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Color.white;

                RectTransform rt = tmp.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
        }
    }
}
