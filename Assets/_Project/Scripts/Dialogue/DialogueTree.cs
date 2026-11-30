using System.Collections.Generic;
using NightStand.Data;

namespace NightStand.Dialogue
{
    /// <summary>
    /// โหนดในโครงสร้างต้นไม้บทสนทนา (N-ary Tree Node) สำหรับการซักถาม NPC แบบแตกแขนงหลายระดับ
    /// </summary>
    public class DialogueNode
    {
        public string NodeId { get; }
        public string PromptLabel { get; }
        public string ResponseLine { get; }
        public bool IsSuspicionEscalation { get; }
        public DialogueNode Parent { get; private set; }

        // [Data Structure: List<DialogueNode> - Children Adjacency List in N-ary Tree]
        // Stores child branches for follow-up cross-examination questions.
        // Time Complexity: AddChild O(1) amortized, GetChild(index) O(1)
        public List<DialogueNode> Children { get; } = new List<DialogueNode>();

        public DialogueNode(string nodeId, string promptLabel, string responseLine, bool isSuspicionEscalation = false)
        {
            NodeId = nodeId;
            PromptLabel = promptLabel;
            ResponseLine = responseLine;
            IsSuspicionEscalation = isSuspicionEscalation;
        }

        public DialogueNode AddChild(DialogueNode child)
        {
            if (child != null)
            {
                child.Parent = this;
                Children.Add(child);
            }

            return child;
        }

        // [Operation: O(1) Direct Child Branch Access]
        public DialogueNode GetChild(int index)
        {
            return index >= 0 && index < Children.Count ? Children[index] : null;
        }
    }

    /// <summary>
    /// [Data Structure: N-ary Tree (DialogueTree) - Multi-Depth Branching NPC Interrogation Tree]
    /// Organizes NPC responses hierarchically from Root (Greeting) -> 4 Primary Topic Branches -> Deep Cross-Examination Subtrees.
    /// Time Complexity: Tree Construction O(k) where k = total dialogue nodes, Branch Traversal O(1) per choice
    /// </summary>
    public class DialogueTree
    {
        public DialogueNode Root { get; }

        public DialogueTree(DialogueNode root)
        {
            Root = root;
        }

        public static DialogueTree BuildFromNPC(NPCDataSO npc, string annoyedOpeningRemark = null)
        {
            if (npc == null)
            {
                return new DialogueTree(new DialogueNode("root", "Greeting", "..."));
            }

            string baseGreeting = npc.GetGreeting();
            string finalGreeting = baseGreeting;
            if (!string.IsNullOrWhiteSpace(annoyedOpeningRemark))
            {
                finalGreeting = annoyedOpeningRemark.StartsWith("*")
                    ? $"<color=#FF8866>{annoyedOpeningRemark}</color>\n{baseGreeting}"
                    : $"<color=#FF9F68>\"{annoyedOpeningRemark}\"</color>\n{baseGreeting}";
            }

            DialogueNode root = new DialogueNode("root", "Initial Greeting", finalGreeting);

            // Branch 0: Identity, Occupation & Household Subtree
            DialogueNode identityNode = root.AddChild(new DialogueNode(
                "identity",
                "1. Ask Name & House",
                npc.GetIdentityResponse()
            ));
            AttachFollowUpNodes(identityNode, "identity_sub", npc.IdentityFollowUps,
                defaultQ1: "Ask Occupation & Household",
                defaultA1: "I've lived at this address for years. Everything matches the village registry.",
                defaultQ2: "Verify Registered Vehicle",
                defaultA2: "This is my regular vehicle—you can verify the plate and color on my entry pass."
            );

            // Branch 1: Trip Origin, Timeline & Cargo Subtree
            DialogueNode purposeNode = root.AddChild(new DialogueNode(
                "purpose",
                "2. Ask Trip & Timeline",
                npc.GetPurposeResponse()
            ));
            AttachFollowUpNodes(purposeNode, "purpose_sub", npc.PurposeFollowUps,
                defaultQ1: "Question Exact Time & Route",
                defaultA1: "Took the main highway straight here. Traffic was dead quiet tonight.",
                defaultQ2: "Ask About Trunk / Passengers",
                defaultA2: "Just my personal bags in the back, nobody else riding with me tonight."
            );

            // Branch 2: Village Knowledge & Alibi Verification Subtree
            DialogueNode alibiNode = root.AddChild(new DialogueNode(
                "alibi",
                "3. Check Village Knowledge",
                npc.GetAlibiResponse()
            ));
            AttachFollowUpNodes(alibiNode, "alibi_sub", npc.AlibiFollowUps,
                defaultQ1: "Ask About Neighbors / Street",
                defaultA1: "Most of my neighbors already turned their lights off by 22:00.",
                defaultQ2: "Mention Tonight's Security Alert",
                defaultA2: "Heard on the radio there's been strange activity outside. Glad you're checking closely, officer."
            );

            // Branch 3: Confrontation / Press Suspicion Escalating Chain (Depth 1 -> 2 -> 3+)
            int stages = System.Math.Max(3, npc.SuspiciousStageCount);
            DialogueNode prevSusp = root;
            string[] stagePrompts =
            {
                "4. Confront / Point Out Doubt",
                "Press Harder: 'Your story doesn't add up!'",
                "Final Warning: 'Tell the truth NOW!'",
                "Keep Pressing: 'Stop lying!'"
            };

            for (int s = 1; s <= stages; s++)
            {
                string label = stagePrompts[System.Math.Min(s - 1, stagePrompts.Length - 1)];
                DialogueNode nextSusp = new DialogueNode(
                    $"suspicious_{s}",
                    label,
                    npc.GetSuspiciousResponse(s),
                    isSuspicionEscalation: true
                );
                prevSusp.AddChild(nextSusp);
                prevSusp = nextSusp;
            }

            return new DialogueTree(root);
        }

        private static void AttachFollowUpNodes(
            DialogueNode parentBranch,
            string idPrefix,
            IReadOnlyList<DialogueFollowUpQA> customFollowUps,
            string defaultQ1,
            string defaultA1,
            string defaultQ2,
            string defaultA2)
        {
            if (customFollowUps != null && customFollowUps.Count > 0)
            {
                for (int i = 0; i < customFollowUps.Count; i++)
                {
                    string q = string.IsNullOrWhiteSpace(customFollowUps[i].questionPrompt)
                        ? $"Follow-Up Question #{i + 1}"
                        : customFollowUps[i].questionPrompt;
                    string a = string.IsNullOrWhiteSpace(customFollowUps[i].npcAnswer)
                        ? "..."
                        : customFollowUps[i].npcAnswer;

                    parentBranch.AddChild(new DialogueNode($"{idPrefix}_{i}", q, a));
                }
            }
            else
            {
                parentBranch.AddChild(new DialogueNode($"{idPrefix}_0", defaultQ1, defaultA1));
                parentBranch.AddChild(new DialogueNode($"{idPrefix}_1", defaultQ2, defaultA2));
            }
        }
    }
}
