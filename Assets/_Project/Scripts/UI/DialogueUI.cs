using System;
using System.Collections.Generic;
using NightStand.Core;
using NightStand.Data;
using NightStand.Dialogue;
using NightStand.Player;
using NightStand.Vehicle;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NightStand.UI
{
    /// <summary>
    /// หน้าต่างซักถามเชิงลึก (Multi-Branch Cross-Examination Dialogue UI)
    /// รองรับการแตกแขนงคำถามเจาะลึกตามคำตอบของ NPC (N-ary Tree Traversal), บันทึกคำพูดก่อนหน้าเพื่อเทียบจับโกหก และปุ่มรับ-คืนบัตรผ่าน
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        public static DialogueUI Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text npcNameText;
        [SerializeField] private TMP_Text topicBreadcrumbText;
        [SerializeField] private TMP_Text previousClaimText;
        [SerializeField] private Image portraitImage;
        [SerializeField] private TMP_Text dialogueText;

        [Header("Dynamic Branching Choice Container")]
        [SerializeField] private Transform choiceButtonsContainer;

        [Header("Action & Legacy Fallback Buttons")]
        [SerializeField] private Button backToTopicsButton;
        [SerializeField] private Button askIdentityButton;
        [SerializeField] private Button askPurposeButton;
        [SerializeField] private Button askSuspiciousButton;
        [SerializeField] private Button passActionButton;
        [SerializeField] private TMP_Text passActionButtonText;
        [SerializeField] private Button closeButton;

        [Header("Audio & Player (Optional)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField] private FirstPersonController playerController;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        private NPCDataSO currentNpc;
        private VehicleController currentVehicle;
        private NPCDialogueInteractable currentInteractable;

        // [Data Structure: N-ary Tree (DialogueTree) + HashSet<string> Visited Nodes]
        // Tracks branching interrogation depth and marks already-asked questions in O(1) time.
        private DialogueTree dialogueTree;
        private DialogueNode currentNode;
        private DialogueNode currentSuspicionChainNode;
        private readonly HashSet<string> visitedNodeIds = new HashSet<string>();
        private readonly List<Action> activeChoiceCallbacks = new List<Action>();

        private string lastRecordedClaim = string.Empty;
        private int questionsAskedCount;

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

            if (backToTopicsButton != null) backToTopicsButton.onClick.AddListener(ReturnToRootTopics);
            if (askIdentityButton != null) askIdentityButton.onClick.AddListener(OnLegacyAskIdentity);
            if (askPurposeButton != null) askPurposeButton.onClick.AddListener(OnLegacyAskPurpose);
            if (askSuspiciousButton != null) askSuspiciousButton.onClick.AddListener(OnLegacyAskSuspicious);
            if (passActionButton != null) passActionButton.onClick.AddListener(OnPassActionClicked);
            if (closeButton != null) closeButton.onClick.AddListener(CloseDialogue);

            // หากมี choiceButtonsContainer แบบไดนามิก ให้ซ่อนปุ่มคงที่แบบเก่าอัตโนมัติ
            if (choiceButtonsContainer != null)
            {
                if (askIdentityButton != null) askIdentityButton.gameObject.SetActive(false);
                if (askPurposeButton != null) askPurposeButton.gameObject.SetActive(false);
                if (askSuspiciousButton != null) askSuspiciousButton.gameObject.SetActive(false);
            }

            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (backToTopicsButton != null) backToTopicsButton.onClick.RemoveListener(ReturnToRootTopics);
            if (askIdentityButton != null) askIdentityButton.onClick.RemoveListener(OnLegacyAskIdentity);
            if (askPurposeButton != null) askPurposeButton.onClick.RemoveListener(OnLegacyAskPurpose);
            if (askSuspiciousButton != null) askSuspiciousButton.onClick.RemoveListener(OnLegacyAskSuspicious);
            if (passActionButton != null) passActionButton.onClick.RemoveListener(OnPassActionClicked);
            if (closeButton != null) closeButton.onClick.RemoveListener(CloseDialogue);
        }

        private void Update()
        {
            if (!IsOpen || Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseDialogue();
                return;
            }

            // คีย์ลัดกดตัวเลข 1-4 เพื่อเลือกช้อยส์คำถามอย่างรวดเร็ว
            if (Keyboard.current.digit1Key.wasPressedThisFrame) TriggerChoiceByIndex(0);
            else if (Keyboard.current.digit2Key.wasPressedThisFrame) TriggerChoiceByIndex(1);
            else if (Keyboard.current.digit3Key.wasPressedThisFrame) TriggerChoiceByIndex(2);
            else if (Keyboard.current.digit4Key.wasPressedThisFrame) TriggerChoiceByIndex(3);
        }

        private void TriggerChoiceByIndex(int index)
        {
            if (index >= 0 && index < activeChoiceCallbacks.Count)
            {
                activeChoiceCallbacks[index]?.Invoke();
            }
        }

        public void StartDialogue(VehicleController vehicle, NPCDialogueInteractable interactable)
        {
            if (vehicle == null || vehicle.VehicleData == null || vehicle.VehicleData.NpcData == null)
            {
                return;
            }

            currentNpc = vehicle.VehicleData.NpcData;
            currentVehicle = vehicle;
            currentInteractable = interactable;
            vehicle.MarkPlayerTalkedToDriver();

            string annoyedOpening = vehicle.GetAnnoyedOpeningLine();
            dialogueTree = DialogueTree.BuildFromNPC(currentNpc, annoyedOpening);
            currentNode = dialogueTree.Root;
            currentSuspicionChainNode = null;
            visitedNodeIds.Clear();
            lastRecordedClaim = string.Empty;
            questionsAskedCount = 0;

            RefreshPassButtonState();

            if (npcNameText != null)
            {
                AnomalyDataSO effAnom = vehicle.VehicleData.EffectiveAnomalyData;
                bool isGhostDriver = vehicle.VehicleData.IsAnomalyVehicle &&
                                     effAnom != null &&
                                     !string.IsNullOrEmpty(effAnom.AnomalyName) &&
                                     effAnom.AnomalyName.IndexOf("Ghost", StringComparison.OrdinalIgnoreCase) >= 0;

                string displayName = isGhostDriver
                    ? "[Car Radio Static] (Driver Seat Empty!)"
                    : (string.IsNullOrWhiteSpace(currentNpc.NpcName) ? "Driver" : currentNpc.NpcName);

                if (vehicle.IsDriverAnnoyedFromWaiting)
                {
                    displayName += "  <size=72%><color=#FF7B54>[IMPATIENT]</color></size>";
                }

                npcNameText.text = displayName;
            }

            if (portraitImage != null)
            {
                portraitImage.sprite = currentNpc.Portrait;
                portraitImage.gameObject.SetActive(currentNpc.Portrait != null);
            }

            DisplayNode(dialogueTree.Root, recordPrevious: false);

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            if (playerController != null)
            {
                playerController.SetGameplayInputEnabled(false);
            }
        }

        public void CloseDialogue()
        {
            currentNpc = null;
            currentVehicle = null;
            currentInteractable = null;

            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }

            if (playerController != null)
            {
                playerController.SetGameplayInputEnabled(true);
            }
        }

        public void ReturnToRootTopics()
        {
            if (dialogueTree == null || dialogueTree.Root == null)
            {
                return;
            }

            PlayClick();
            currentNode = dialogueTree.Root;
            UpdateBreadcrumb();
            RebuildChoiceButtons();
        }

        private void SelectBranchNode(DialogueNode targetNode)
        {
            if (targetNode == null)
            {
                return;
            }

            PlayClick();
            questionsAskedCount++;

            if (targetNode.IsSuspicionEscalation)
            {
                HandleSuspicionEscalation(targetNode);
                return;
            }

            visitedNodeIds.Add(targetNode.NodeId);
            DisplayNode(targetNode, recordPrevious: true);
        }

        private void HandleSuspicionEscalation(DialogueNode selectedNode)
        {
            int pressCount = currentInteractable != null ? currentInteractable.IncrementSuspiciousPress() : 1;

            if (currentSuspicionChainNode == null)
            {
                currentSuspicionChainNode = selectedNode;
            }
            else if (selectedNode != currentSuspicionChainNode)
            {
                currentSuspicionChainNode = selectedNode;
            }
            else if (currentSuspicionChainNode.Children.Count > 0)
            {
                currentSuspicionChainNode = currentSuspicionChainNode.GetChild(0);
            }

            visitedNodeIds.Add(currentSuspicionChainNode.NodeId);
            DisplayNode(currentSuspicionChainNode, recordPrevious: true);

            // ลด Jumpscare ตอนกดคาดคั้นลงอย่างมาก (เกิดเฉพาะขั้นที่ 3 ครั้งเดียว และมีโอกาสสุ่มเพียง 22% กับเคสที่มีคลิปหลอนเท่านั้น)
            // เพื่อป้องกันไม่ให้ผู้เล่นกดปุ่ม 4 รัวๆ เพื่อเช็ก Jumpscare แทนการอ่านจับผิดบทสนทนาจริง
            if (pressCount == 3 &&
                currentNpc != null &&
                currentNpc.SuspiciousJumpscareClip != null &&
                UnityEngine.Random.value < 0.22f)
            {
                if (JumpscareManager.Instance != null)
                {
                    JumpscareManager.Instance.TriggerJumpscare(currentNpc.SuspiciousJumpscareClip, 0.20f, 0.028f);
                }
                else if (audioSource != null)
                {
                    audioSource.PlayOneShot(currentNpc.SuspiciousJumpscareClip, 0.45f);
                }
            }
        }

        private void DisplayNode(DialogueNode node, bool recordPrevious)
        {
            if (node == null)
            {
                return;
            }

            if (recordPrevious && dialogueText != null && !string.IsNullOrWhiteSpace(dialogueText.text))
            {
                string prev = dialogueText.text.Replace("\n", " ");
                if (prev.Length > 92)
                {
                    prev = prev.Substring(0, 89) + "...";
                }
                lastRecordedClaim = prev;
            }

            currentNode = node;
            SetDialogueLine($"\"{node.ResponseLine}\"");
            UpdateBreadcrumb();
            UpdatePreviousClaimStrip();
            RebuildChoiceButtons();
        }

        private void UpdateBreadcrumb()
        {
            if (topicBreadcrumbText == null || dialogueTree == null)
            {
                return;
            }

            string path = currentNode == null || currentNode == dialogueTree.Root
                ? "MAIN INTERROGATION TOPICS (Choose 1-4 to question)"
                : $"TOPIC: {BuildNodePath(currentNode)}";

            topicBreadcrumbText.text = $"{path}   |   <color=#A8D0E6>Questions Asked: {questionsAskedCount}</color>";

            if (backToTopicsButton != null)
            {
                backToTopicsButton.interactable = currentNode != null && currentNode != dialogueTree.Root;
            }
        }

        private static string BuildNodePath(DialogueNode node)
        {
            if (node == null) return string.Empty;
            if (node.Parent == null || node.Parent.NodeId == "root")
            {
                return CleanPromptNumber(node.PromptLabel);
            }
            return $"{CleanPromptNumber(node.Parent.PromptLabel)} > {CleanPromptNumber(node.PromptLabel)}";
        }

        private static string CleanPromptNumber(string label)
        {
            if (string.IsNullOrEmpty(label)) return string.Empty;
            if (label.Length > 3 && char.IsDigit(label[0]) && label[1] == '.' && label[2] == ' ')
            {
                return label.Substring(3);
            }
            return label;
        }

        private void UpdatePreviousClaimStrip()
        {
            if (previousClaimText == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(lastRecordedClaim))
            {
                previousClaimText.text = "<color=#7E8FA6>Tip: Cross-check occupation, timeline & house details against the Resident List!</color>";
            }
            else
            {
                previousClaimText.text = $"<color=#FFD166>Previous Statement:</color> <color=#B8C4D4>{lastRecordedClaim}</color>";
            }
        }

        private void RebuildChoiceButtons()
        {
            activeChoiceCallbacks.Clear();
            if (choiceButtonsContainer == null || dialogueTree == null || dialogueTree.Root == null)
            {
                return;
            }

            foreach (Transform child in choiceButtonsContainer)
            {
                Destroy(child.gameObject);
            }

            List<DialogueNode> optionsToShow = new List<DialogueNode>();

            if (currentNode == null || currentNode == dialogueTree.Root)
            {
                // แสดง 4 หัวข้อหลักจาก Root (แต่ปุ่ม Confront ให้ชี้ไปยังขั้นถัดไปของ currentSuspicionChainNode ถ้าเคยกดแล้ว)
                for (int i = 0; i < dialogueTree.Root.Children.Count; i++)
                {
                    DialogueNode rootChild = dialogueTree.Root.Children[i];
                    if (rootChild.IsSuspicionEscalation && currentSuspicionChainNode != null)
                    {
                        DialogueNode nextEsc = currentSuspicionChainNode.Children.Count > 0
                            ? currentSuspicionChainNode.GetChild(0)
                            : currentSuspicionChainNode;
                        optionsToShow.Add(nextEsc);
                    }
                    else
                    {
                        optionsToShow.Add(rootChild);
                    }
                }
            }
            else if (currentNode.Children.Count > 0)
            {
                // มีคำถามเจาะลึกต่อยอดภายใต้หัวข้อนี้
                for (int i = 0; i < currentNode.Children.Count; i++)
                {
                    optionsToShow.Add(currentNode.Children[i]);
                }

                // หากไม่ใช่สาย Confront ให้เพิ่มปุ่มลัด "Confront Contradiction!" ไว้ด้วยเผื่อจับโกหกได้ทันที!
                if (!currentNode.IsSuspicionEscalation && optionsToShow.Count < 4)
                {
                    DialogueNode suspEntry = GetNextSuspicionOption();
                    if (suspEntry != null)
                    {
                        optionsToShow.Add(suspEntry);
                    }
                }
            }
            else
            {
                // อยู่ที่โหนดใบ (Leaf Follow-Up): แสดงคำถามพี่น้องในหมวดเดียวกันที่ยังเหลือ + ปุ่มจี้จับโกหก
                if (currentNode.Parent != null && currentNode.Parent != dialogueTree.Root)
                {
                    foreach (DialogueNode sibling in currentNode.Parent.Children)
                    {
                        if (sibling != currentNode && optionsToShow.Count < 2)
                        {
                            optionsToShow.Add(sibling);
                        }
                    }
                }

                DialogueNode suspEntry = GetNextSuspicionOption();
                if (suspEntry != null && optionsToShow.Count < 3)
                {
                    optionsToShow.Add(suspEntry);
                }
            }

            int slotNum = 1;
            for (int i = 0; i < optionsToShow.Count && slotNum <= 4; i++)
            {
                DialogueNode option = optionsToShow[i];
                bool visited = visitedNodeIds.Contains(option.NodeId);
                bool isConfront = option.IsSuspicionEscalation;
                string prefix = visited ? $"[{slotNum}] [Asked] " : $"[{slotNum}] ";
                string fullLabel = prefix + CleanPromptNumber(option.PromptLabel);

                DialogueNode captured = option;
                Action callback = () => SelectBranchNode(captured);
                activeChoiceCallbacks.Add(callback);
                CreateDynamicChoiceButton(fullLabel, isConfront, visited, callback);
                slotNum++;
            }

            // หากอยู่ในหมวดย่อยและยังมีช่องว่างใน Grid 4 ปุ่ม ให้เพิ่มปุ่มกลับไปหน้าหัวข้อหลักในช่องสุดท้ายด้วย
            if (currentNode != null && currentNode != dialogueTree.Root && slotNum <= 4)
            {
                Action backCb = ReturnToRootTopics;
                activeChoiceCallbacks.Add(backCb);
                CreateDynamicChoiceButton($"[{slotNum}] <- Back to All Topics", isConfront: false, visited: false, backCb, isBackBtn: true);
            }
        }

        private DialogueNode GetNextSuspicionOption()
        {
            if (dialogueTree == null || dialogueTree.Root == null) return null;

            if (currentSuspicionChainNode != null)
            {
                return currentSuspicionChainNode.Children.Count > 0
                    ? currentSuspicionChainNode.GetChild(0)
                    : currentSuspicionChainNode;
            }

            for (int i = 0; i < dialogueTree.Root.Children.Count; i++)
            {
                if (dialogueTree.Root.Children[i].IsSuspicionEscalation)
                {
                    return dialogueTree.Root.Children[i];
                }
            }
            return null;
        }

        private void CreateDynamicChoiceButton(string label, bool isConfront, bool visited, Action onClick, bool isBackBtn = false)
        {
            GameObject btnObj = new GameObject($"Choice_{label}");
            btnObj.transform.SetParent(choiceButtonsContainer, false);

            Image img = btnObj.AddComponent<Image>();
            if (isConfront)
            {
                img.color = new Color(0.46f, 0.16f, 0.16f, 0.96f);
            }
            else if (isBackBtn)
            {
                img.color = new Color(0.16f, 0.20f, 0.26f, 0.95f);
            }
            else if (visited)
            {
                img.color = new Color(0.14f, 0.22f, 0.28f, 0.85f);
            }
            else
            {
                img.color = new Color(0.16f, 0.30f, 0.42f, 0.96f);
            }

            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(btnObj.transform, false);
            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 15.5f;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = 16f;
            tmp.fontStyle = isConfront ? FontStyles.Bold : FontStyles.Normal;
            tmp.color = visited && !isConfront ? new Color(0.72f, 0.80f, 0.88f, 1f) : Color.white;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;

            RectTransform rt = tmp.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(12f, 4f);
            rt.offsetMax = new Vector2(-10f, -4f);
        }

        // Legacy button handlers (fallback if choiceButtonsContainer is not assigned)
        private void OnLegacyAskIdentity()
        {
            if (dialogueTree?.Root != null) SelectBranchNode(dialogueTree.Root.GetChild(0));
        }

        private void OnLegacyAskPurpose()
        {
            if (dialogueTree?.Root != null) SelectBranchNode(dialogueTree.Root.GetChild(1));
        }

        private void OnLegacyAskSuspicious()
        {
            DialogueNode susp = GetNextSuspicionOption();
            if (susp != null) SelectBranchNode(susp);
        }

        private void OnPassActionClicked()
        {
            if (currentVehicle == null)
            {
                return;
            }

            PlayClick();
            if (!currentVehicle.HasDriverHandedPass)
            {
                currentVehicle.TakePassFromDriver();
                SetDialogueLine("\"Here is my entry pass, officer. Check it carefully on your desk.\"");
            }
            else if (!currentVehicle.HasReturnedPassToDriver)
            {
                currentVehicle.ReturnPassToDriver();
                SetDialogueLine("\"Got my pass back, thanks. Waiting on the barrier gate, officer.\"");
            }

            RefreshPassButtonState();
        }

        private void RefreshPassButtonState()
        {
            if (passActionButton == null || currentVehicle == null)
            {
                return;
            }

            Image passBg = passActionButton.GetComponent<Image>();
            if (!currentVehicle.HasDriverHandedPass)
            {
                passActionButton.interactable = true;
                if (passActionButtonText != null) passActionButtonText.text = "Take Entry Pass";
                if (passBg != null) passBg.color = new Color(0.18f, 0.48f, 0.32f, 1f);
            }
            else if (!currentVehicle.HasReturnedPassToDriver)
            {
                passActionButton.interactable = true;
                if (passActionButtonText != null) passActionButtonText.text = "Return Pass";
                if (passBg != null) passBg.color = new Color(0.55f, 0.40f, 0.14f, 1f);
            }
            else
            {
                passActionButton.interactable = false;
                if (passActionButtonText != null) passActionButtonText.text = "Pass Returned";
                if (passBg != null) passBg.color = new Color(0.20f, 0.22f, 0.26f, 0.8f);
            }
        }

        private void SetDialogueLine(string line)
        {
            if (dialogueText != null)
            {
                dialogueText.text = line;
            }
        }

        private void PlayClick()
        {
            if (audioSource != null && uiClickClip != null)
            {
                audioSource.PlayOneShot(uiClickClip, 0.5f);
            }
        }
    }
}
