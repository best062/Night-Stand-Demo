using System.Collections;
using NightStand.Core;
using NightStand.Data;
using TMPro;
using UnityEngine;

namespace NightStand.UI
{
    /// <summary>
    /// แสดงผลภารกิจ Main Quest / Side Quest และข้อความวิทยุจากเพื่อนร่วมงาน AI
    /// </summary>
    public class AIPartnerUI : MonoBehaviour
    {
        [Header("Quest HUD")]
        [SerializeField] private TMP_Text mainQuestText;
        [SerializeField] private TMP_Text sideQuestText;

        [Header("AI Partner Radio Banner")]
        [SerializeField] private GameObject radioBannerRoot;
        [SerializeField] private TMP_Text radioMessageText;
        [SerializeField] private float bannerDisplayDuration = 6f;

        [Header("Dependencies")]
        [SerializeField] private AIPartnerManager aiPartnerManager;

        private Coroutine hideBannerCoroutine;

        private void Awake()
        {
            if (aiPartnerManager == null)
            {
                aiPartnerManager = FindFirstObjectByType<AIPartnerManager>();
            }

            if (radioBannerRoot != null)
            {
                radioBannerRoot.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (aiPartnerManager != null)
            {
                aiPartnerManager.OnQuestStarted += HandleQuestUpdated;
                aiPartnerManager.OnQuestCompleted += HandleQuestUpdated;
                aiPartnerManager.OnPartnerMessage += HandlePartnerMessage;
            }
        }

        private void OnDisable()
        {
            if (aiPartnerManager != null)
            {
                aiPartnerManager.OnQuestStarted -= HandleQuestUpdated;
                aiPartnerManager.OnQuestCompleted -= HandleQuestUpdated;
                aiPartnerManager.OnPartnerMessage -= HandlePartnerMessage;
            }
        }

        private void Start()
        {
            RefreshQuestHUD();
        }

        private void HandleQuestUpdated(QuestDataSO _)
        {
            RefreshQuestHUD();
        }

        private void RefreshQuestHUD()
        {
            if (aiPartnerManager == null)
            {
                return;
            }

            if (mainQuestText != null)
            {
                QuestDataSO main = aiPartnerManager.ActiveMainQuest;
                if (main != null)
                {
                    string status = aiPartnerManager.IsMainQuestCompleted ? "[COMPLETED]" : "[IN PROGRESS]";
                    mainQuestText.text = $"<b>Main Quest {status}:</b> {main.QuestTitle}\n<size=85%>{main.Description}</size>";
                }
                else
                {
                    mainQuestText.text = string.Empty;
                }
            }

            if (sideQuestText != null)
            {
                QuestDataSO side = aiPartnerManager.ActiveSideQuest;
                QuestDataSO pending = aiPartnerManager.PendingTerminalQuest;
                if (side != null)
                {
                    sideQuestText.gameObject.SetActive(true);
                    sideQuestText.text = $"<b>Side Quest [ACTIVE]:</b> {side.QuestTitle}\n<size=85%>{side.Description}</size>";
                }
                else if (pending != null)
                {
                    sideQuestText.gameObject.SetActive(true);
                    sideQuestText.text = $"<b>Side Quest [WAITING AT TERMINAL]:</b> {pending.QuestTitle}\n<size=85%>Go to the Terminal Box in the booth and press [E] to receive intel.</size>";
                }
                else
                {
                    sideQuestText.text = "<b>Side Quest:</b> No active side quest.";
                }

                // จัดตำแหน่ง SideQuestText ให้อยู่ใต้ MainQuestText อัตโนมัติตามความสูงข้อความจริง เพื่อป้องกันข้อความทับกัน 100%
                if (mainQuestText != null)
                {
                    mainQuestText.ForceMeshUpdate();
                    RectTransform mainRT = mainQuestText.rectTransform;
                    RectTransform sideRT = sideQuestText.rectTransform;
                    float mainHeight = Mathf.Max(55f, mainQuestText.preferredHeight + 16f);
                    sideRT.anchoredPosition = new Vector2(mainRT.anchoredPosition.x, mainRT.anchoredPosition.y - mainHeight);
                }
            }
        }

        public void HideBannerImmediate()
        {
            if (hideBannerCoroutine != null)
            {
                StopCoroutine(hideBannerCoroutine);
                hideBannerCoroutine = null;
            }

            if (radioBannerRoot != null)
            {
                radioBannerRoot.SetActive(false);
            }
        }

        private void Update()
        {
            if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsTitleActive &&
                radioBannerRoot != null && radioBannerRoot.activeSelf)
            {
                HideBannerImmediate();
            }
        }

        private void HandlePartnerMessage(string message)
        {
            if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsTitleActive)
            {
                if (radioBannerRoot != null) radioBannerRoot.SetActive(false);
                return;
            }

            if (radioMessageText != null)
            {
                radioMessageText.text = $"[AI Partner]: {message}";
            }

            if (radioBannerRoot != null)
            {
                radioBannerRoot.SetActive(true);
            }

            if (hideBannerCoroutine != null)
            {
                StopCoroutine(hideBannerCoroutine);
            }

            hideBannerCoroutine = StartCoroutine(HideBannerAfterDelay());
        }

        private IEnumerator HideBannerAfterDelay()
        {
            yield return new WaitForSeconds(bannerDisplayDuration);

            if (radioBannerRoot != null)
            {
                radioBannerRoot.SetActive(false);
            }

            hideBannerCoroutine = null;
        }
    }
}
