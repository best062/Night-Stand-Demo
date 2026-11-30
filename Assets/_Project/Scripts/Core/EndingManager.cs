using NightStand.Data;
using NightStand.Player;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NightStand.Core
{
    /// <summary>
    /// จัดการหน้าจอฉากจบทั้ง 3 รูปแบบ เชื่อมต่อกับ GameManager.OnGameEnded
    /// </summary>
    public class EndingManager : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private FirstPersonController playerController;

        [Header("Unified Ending UI")]
        [SerializeField] private GameObject endingPanelRoot;
        [SerializeField] private TMP_Text endingTitleText;
        [SerializeField] private TMP_Text endingDescriptionText;
        [SerializeField] private TMP_Text statsSummaryText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Optional Dedicated Sub-Panels")]
        [SerializeField] private GameObject instantArrestPanel;
        [SerializeField] private GameObject badEndingInfiltratedPanel;
        [SerializeField] private GameObject goodEndingPanel;

        [Header("Ending Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip arrestSirenClip;
        [SerializeField] private AudioClip badEndingClip;
        [SerializeField] private AudioClip goodEndingClip;

        private void Awake()
        {
            if (gameManager == null) gameManager = GameManager.Instance != null ? GameManager.Instance : FindFirstObjectByType<GameManager>();
            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();

            if (restartButton != null)
            {
                restartButton.onClick.AddListener(RestartShift);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.AddListener(ReturnToMainMenu);
            }

            HideAllPanels();
        }

        private void OnEnable()
        {
            if (gameManager == null)
            {
                gameManager = GameManager.Instance != null ? GameManager.Instance : FindFirstObjectByType<GameManager>();
            }

            if (gameManager != null)
            {
                gameManager.OnGameEnded += HandleGameEnded;
            }
        }

        private void OnDisable()
        {
            if (gameManager != null)
            {
                gameManager.OnGameEnded -= HandleGameEnded;
            }
        }

        private void OnDestroy()
        {
            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(RestartShift);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
            }
        }

        public void RestartShift()
        {
            Time.timeScale = 1f;
            TimeWaveManager.SkipTitleScreenOnce = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            TimeWaveManager.SkipTitleScreenOnce = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void HandleGameEnded(GameEndResult result)
        {
            if (playerController != null)
            {
                playerController.SetGameplayInputEnabled(false);
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            HideAllPanels();

            if (endingPanelRoot != null)
            {
                endingPanelRoot.SetActive(true);
            }

            ApplyCleanLayoutPositions();

            switch (result)
            {
                case GameEndResult.Lose_KilledInnocent:
                    ShowInstantArrestEnding();
                    break;
                case GameEndResult.Lose_DerelictionOfDuty:
                    ShowDerelictionArrestEnding();
                    break;
                case GameEndResult.Lose_Infiltrated:
                    ShowBadEnding();
                    break;
                case GameEndResult.Win_ShiftComplete:
                    ShowGoodEnding();
                    break;
                case GameEndResult.Secret_FiredForLaziness:
                    ShowSecretFiredEnding();
                    break;
            }

            UpdateStatsSummary(result);
        }

        private void ShowInstantArrestEnding()
        {
            if (instantArrestPanel != null) instantArrestPanel.SetActive(true);

            if (endingTitleText != null)
            {
                endingTitleText.text = "GAME OVER: ARRESTED";
                endingTitleText.color = Color.red;
            }

            if (endingDescriptionText != null)
            {
                endingDescriptionText.text =
                    "You used the Eliminator on an innocent civilian!\n" +
                    "State authorities raided the checkpoint and arrested you immediately.";
            }

            PlayEndingClip(arrestSirenClip);
        }

        private void ShowDerelictionArrestEnding()
        {
            if (instantArrestPanel != null) instantArrestPanel.SetActive(true);

            if (endingTitleText != null)
            {
                endingTitleText.text = "GAME OVER: ARRESTED (DERELICTION OF DUTY)";
                endingTitleText.color = Color.red;
            }

            if (endingDescriptionText != null)
            {
                endingDescriptionText.text =
                    "You repeatedly discarded classified State Intel documents after an official warning!\n" +
                    "State Internal Affairs arrested you immediately for Dereliction of Duty.";
            }

            PlayEndingClip(arrestSirenClip);
        }

        private void ShowBadEnding()
        {
            if (badEndingInfiltratedPanel != null) badEndingInfiltratedPanel.SetActive(true);

            if (endingTitleText != null)
            {
                endingTitleText.text = "BAD ENDING: VILLAGE INFILTRATED";
                endingTitleText.color = new Color(1f, 0.45f, 0.2f);
            }

            if (endingDescriptionText != null)
            {
                int infiltrated = gameManager != null ? gameManager.AnomaliesInfiltratedCount : 0;
                endingDescriptionText.text =
                    $"Shift ended at 06:00 AM... but you allowed {infiltrated} Anomaly(s) into the village!\n" +
                    "The village has been infiltrated. Mission Failed.";
            }

            PlayEndingClip(badEndingClip);
        }

        private void ShowGoodEnding()
        {
            if (goodEndingPanel != null) goodEndingPanel.SetActive(true);

            if (endingTitleText != null)
            {
                endingTitleText.text = "SHIFT COMPLETE: VILLAGE SECURED";
                endingTitleText.color = Color.green;
            }

            if (endingDescriptionText != null)
            {
                string grade = CalculateGrade(gameManager != null ? gameManager.MistakeCount : 0);
                endingDescriptionText.text =
                    "You completed the 06:00 AM shift with zero Anomalies infiltrated!\n" +
                    $"Performance Evaluation Grade: {grade}";
            }

            PlayEndingClip(goodEndingClip);
        }

        private void ShowSecretFiredEnding()
        {
            if (badEndingInfiltratedPanel != null) badEndingInfiltratedPanel.SetActive(true);

            if (endingTitleText != null)
            {
                endingTitleText.text = "SECRET ENDING: FIRED FOR EXTREME LAZINESS";
                endingTitleText.color = new Color(1f, 0.82f, 0.15f);
            }

            if (endingDescriptionText != null)
            {
                endingDescriptionText.text =
                    "You clocked in, sat in the booth all night, and didn't process a single vehicle (0 Cars Checked)!\n" +
                    "The Village Committee reviewed the CCTV at 06:00 AM and FIRED you on the spot for being way too lazy.";
            }

            PlayEndingClip(badEndingClip);
        }

        private void UpdateStatsSummary(GameEndResult result)
        {
            if (statsSummaryText == null || gameManager == null)
            {
                return;
            }

            statsSummaryText.text =
                $"<b><color=#A8B8D0>— SHIFT INSPECTION SUMMARY —</color></b>\n" +
                $"Allowed: <b>{gameManager.VehiclesAllowedCount}</b>   |   Denied: <b>{gameManager.VehiclesDeniedCount}</b>   |   Eliminated: <b>{gameManager.VehiclesEliminatedCount}</b>\n" +
                $"Document Mistakes: <b><color=#FFD166>{gameManager.MistakeCount}</color></b>\n" +
                $"Anomalies Infiltrated: <b><color=#FF6B6B>{gameManager.AnomaliesInfiltratedCount}</color></b>";
        }

        private void ApplyCleanLayoutPositions()
        {
            if (endingPanelRoot != null)
            {
                RectTransform panelRT = endingPanelRoot.GetComponent<RectTransform>();
                if (panelRT != null && panelRT.sizeDelta.y < 540f)
                {
                    panelRT.sizeDelta = new Vector2(880f, 560f);
                }
            }

            if (endingTitleText != null)
            {
                endingTitleText.enableAutoSizing = true;
                endingTitleText.fontSizeMin = 22f;
                endingTitleText.fontSizeMax = 33f;
                endingTitleText.fontStyle = FontStyles.Bold;
                RectTransform rt = endingTitleText.rectTransform;
                rt.anchoredPosition = new Vector2(0f, -52f);
                rt.sizeDelta = new Vector2(800f, 64f);
            }

            if (endingDescriptionText != null)
            {
                endingDescriptionText.fontSize = 20f;
                RectTransform rt = endingDescriptionText.rectTransform;
                rt.anchoredPosition = new Vector2(0f, 95f);
                rt.sizeDelta = new Vector2(760f, 115f);
            }

            if (statsSummaryText != null)
            {
                statsSummaryText.fontSize = 19f;
                statsSummaryText.lineSpacing = 12f;
                RectTransform rt = statsSummaryText.rectTransform;
                rt.anchoredPosition = new Vector2(0f, -55f);
                rt.sizeDelta = new Vector2(720f, 145f);
            }

            if (restartButton != null)
            {
                RectTransform rt = restartButton.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchoredPosition = mainMenuButton != null ? new Vector2(-130f, -210f) : new Vector2(0f, -210f);
                    rt.sizeDelta = new Vector2(230f, 50f);
                }
            }

            if (mainMenuButton != null)
            {
                RectTransform rt = mainMenuButton.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchoredPosition = new Vector2(130f, -210f);
                    rt.sizeDelta = new Vector2(230f, 50f);
                }
            }
        }

        private string CalculateGrade(int mistakes)
        {
            if (mistakes == 0) return "S";
            if (mistakes <= 2) return "A";
            if (mistakes <= 4) return "B";
            return "C";
        }

        private void HideAllPanels()
        {
            if (endingPanelRoot != null) endingPanelRoot.SetActive(false);
            if (instantArrestPanel != null) instantArrestPanel.SetActive(false);
            if (badEndingInfiltratedPanel != null) badEndingInfiltratedPanel.SetActive(false);
            if (goodEndingPanel != null) goodEndingPanel.SetActive(false);
        }

        private void PlayEndingClip(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
