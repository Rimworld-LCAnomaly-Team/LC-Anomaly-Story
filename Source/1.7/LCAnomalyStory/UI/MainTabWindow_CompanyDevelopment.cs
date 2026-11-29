using System;
using System.Collections.Generic;
using System.Linq;
using LCAnomalyStory.Components;
using LCAnomalyStory.Conditions;
using LCAnomalyStory.Defs;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace LCAnomalyStory.UI
{
    [StaticConstructorOnStartup]
    public class MainTabWindow_CompanyDevelopment : MainTabWindow
    {
        private enum ConsoleTab
        {
            Tree,
            Departments,
            Chronicles
        }

        private static readonly Texture2D TexWindowBg = ContentFinder<Texture2D>.Get("UI/Codex/Codex_WindowBg", false);
        private static readonly Texture2D TexHeaderBanner = ContentFinder<Texture2D>.Get("UI/Codex/Codex_HeaderBanner", false);
        private static readonly Texture2D TexPanelFrame = ContentFinder<Texture2D>.Get("UI/Codex/Codex_PanelFrame", false);
        private static readonly Texture2D TexSectionBar = ContentFinder<Texture2D>.Get("UI/Codex/Codex_SectionBar", false);
        private static readonly Texture2D TexTabNormal = ContentFinder<Texture2D>.Get("UI/Codex/Codex_TabNormal", false);
        private static readonly Texture2D TexTabActive = ContentFinder<Texture2D>.Get("UI/Codex/Codex_TabActive", false);
        private static readonly Texture2D TexHazardDivider = ContentFinder<Texture2D>.Get("UI/Codex/Codex_HazardDivider", false);

        private static readonly Color PanelBgFallback = new Color(0.06f, 0.07f, 0.09f, 0.94f);
        private static readonly Color GoldAccentColor = new Color(0.95f, 0.84f, 0.44f, 1f);
        private static readonly Color CrimsonAccentColor = new Color(0.90f, 0.22f, 0.22f, 1f);
        private static readonly Color CompletedGreenColor = new Color(0.35f, 0.88f, 0.56f, 1f);
        private static readonly Color BorderSubtleColor = new Color(0.35f, 0.32f, 0.24f, 0.72f);

        private ConsoleTab activeTab = ConsoleTab.Tree;
        private int selectedPhaseFilter = -1; // -1 = All
        private Vector2 nodeScrollPosition;
        private Vector2 detailScrollPosition;
        private Vector2 departmentScrollPosition;
        private Vector2 chronicleListScrollPosition;
        private Vector2 chronicleBodyScrollPosition;
        private CompanyDevelopmentDef selectedNode;
        private CompanyDevelopmentDef selectedChronicle;
        private float lastDetailContentHeight = 680f;
        private float lastChronicleContentHeight = 520f;

        public override Vector2 InitialSize
        {
            get { return new Vector2(1080f, 740f); }
        }

        protected override float Margin => 0f;

        public MainTabWindow_CompanyDevelopment()
        {
            doWindowBackground = false;
            drawShadow = true;
        }

        public override void PreOpen()
        {
            base.PreOpen();
            GameComponent_CompanyDevelopment component = StoryComponents.Development;
            component?.EvaluateAvailableNodes();
            if (selectedNode == null)
            {
                selectedNode = DefDatabase<CompanyDevelopmentDef>.AllDefsListForReading
                    .Where(def => !def.hidden)
                    .OrderBy(def => def.phase)
                    .ThenBy(def => def.displayOrder)
                    .FirstOrDefault();
            }
            if (selectedChronicle == null && component != null)
            {
                selectedChronicle = component.GetUnlockedChronicles().FirstOrDefault()
                    ?? AllChronicleNodes().FirstOrDefault();
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            Color oldColor = GUI.color;

            try
            {
                if (TexWindowBg != null)
                {
                    GUI.DrawTexture(inRect, TexWindowBg, ScaleMode.StretchToFill);
                }
                else
                {
                    Widgets.DrawBoxSolidWithOutline(inRect, new Color(0.05f, 0.06f, 0.08f, 0.98f), GoldAccentColor);
                }

                Rect workRect = inRect.ContractedBy(14f);
                GameComponent_CompanyDevelopment component = StoryComponents.Development;
                if (component == null)
                {
                    DrawLobCorpPanel(workRect);
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = ColoredText.SubtleGrayColor;
                    Widgets.Label(workRect, "LCStory_NoGameComponent".Translate());
                    return;
                }

                Rect headerRect = new Rect(workRect.x, workRect.y, workRect.width, 48f);
                DrawHeader(headerRect, component);

                if (TexHazardDivider != null)
                {
                    GUI.DrawTexture(new Rect(workRect.x, headerRect.yMax + 3f, workRect.width, 6f), TexHazardDivider, ScaleMode.StretchToFill);
                }

                float contentTop = headerRect.yMax + 12f;
                if (activeTab == ConsoleTab.Tree)
                {
                    Rect stepperRect = new Rect(workRect.x, contentTop, workRect.width, 30f);
                    DrawPhaseStepper(stepperRect, component);
                    contentTop = stepperRect.yMax + 8f;
                }

                Rect body = new Rect(workRect.x, contentTop, workRect.width, workRect.yMax - contentTop);
                switch (activeTab)
                {
                    case ConsoleTab.Tree:
                        DrawTreeView(body, component);
                        break;
                    case ConsoleTab.Departments:
                        DrawDepartmentsView(body, component);
                        break;
                    case ConsoleTab.Chronicles:
                        DrawChroniclesView(body, component);
                        break;
                }
            }
            finally
            {
                Text.Font = oldFont;
                Text.Anchor = oldAnchor;
                GUI.color = oldColor;
            }
        }

        private void DrawHeader(Rect headerRect, GameComponent_CompanyDevelopment component)
        {
            if (TexHeaderBanner != null)
            {
                GUI.DrawTexture(headerRect, TexHeaderBanner, ScaleMode.StretchToFill);
            }
            else
            {
                Widgets.DrawBoxSolidWithOutline(headerRect, new Color(0.08f, 0.10f, 0.13f, 0.96f), CrimsonAccentColor);
            }

            List<CompanyDevelopmentDef> visibleNodes = DefDatabase<CompanyDevelopmentDef>.AllDefsListForReading
                .Where(def => !def.hidden)
                .ToList();
            int completedCount = visibleNodes.Count(component.IsCompleted);
            int totalCount = Math.Max(1, visibleNodes.Count);

            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = GoldAccentColor;
            Widgets.Label(
                new Rect(headerRect.x + 14f, headerRect.y + 4f, 360f, 38f),
                "LCStory_WindowTitle".Translate(component.CurrentPhase));

            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.78f, 0.82f, 0.88f);
            Widgets.Label(
                new Rect(headerRect.x + 372f, headerRect.y + 12f, 118f, 24f),
                completedCount + " / " + totalCount + " (" + Mathf.RoundToInt((float)completedCount / totalCount * 100f) + "%)");
            GUI.color = Color.white;

            // Sub-view tabs (center-right)
            float tabW = 104f;
            float tabStartX = headerRect.xMax - 208f - (tabW * 3 + 18f);
            if (DrawLobCorpButton(new Rect(tabStartX, headerRect.y + 9f, tabW, 30f), "LCStory_Tab_Tree".Translate(), activeTab == ConsoleTab.Tree))
            {
                activeTab = ConsoleTab.Tree;
            }
            if (DrawLobCorpButton(new Rect(tabStartX + tabW + 6f, headerRect.y + 9f, tabW, 30f), "LCStory_Tab_Departments".Translate(), activeTab == ConsoleTab.Departments))
            {
                activeTab = ConsoleTab.Departments;
            }
            if (DrawLobCorpButton(new Rect(tabStartX + (tabW + 6f) * 2f, headerRect.y + 9f, tabW, 30f), "LCStory_Tab_Chronicles".Translate(), activeTab == ConsoleTab.Chronicles))
            {
                activeTab = ConsoleTab.Chronicles;
                if (selectedChronicle == null)
                {
                    selectedChronicle = component.GetUnlockedChronicles().FirstOrDefault() ?? AllChronicleNodes().FirstOrDefault();
                }
            }

            DrawExpeditionHeaderButton(headerRect, component);
        }

        private void DrawPhaseStepper(Rect rect, GameComponent_CompanyDevelopment component)
        {
            List<CompanyDevelopmentDef> allVisible = DefDatabase<CompanyDevelopmentDef>.AllDefsListForReading
                .Where(d => !d.hidden)
                .ToList();

            int buttonCount = 7; // All + P0..P5
            float gap = 6f;
            float w = (rect.width - gap * (buttonCount - 1)) / buttonCount;

            for (int i = -1; i <= 5; i++)
            {
                int slot = i + 1;
                Rect btnRect = new Rect(rect.x + slot * (w + gap), rect.y, w, rect.height);
                string label;
                if (i == -1)
                {
                    int done = allVisible.Count(component.IsCompleted);
                    label = "LCStory_PhaseFilterAll".Translate(done, allVisible.Count);
                }
                else
                {
                    int phaseIdx = i;
                    var inPhase = allVisible.Where(d => d.phase == phaseIdx).ToList();
                    int done = inPhase.Count(component.IsCompleted);
                    label = ("LCStory_PhaseShort_" + phaseIdx).Translate(done, inPhase.Count);
                }

                if (DrawLobCorpButton(btnRect, label, selectedPhaseFilter == i))
                {
                    selectedPhaseFilter = i;
                    nodeScrollPosition = Vector2.zero;
                    CompanyDevelopmentDef firstMatch = FilteredNodes().FirstOrDefault();
                    if (firstMatch != null && (selectedNode == null || (i >= 0 && selectedNode.phase != i)))
                    {
                        selectedNode = firstMatch;
                        detailScrollPosition = Vector2.zero;
                    }
                }
            }
        }

        private IEnumerable<CompanyDevelopmentDef> FilteredNodes()
        {
            return DefDatabase<CompanyDevelopmentDef>.AllDefsListForReading
                .Where(def => !def.hidden && (selectedPhaseFilter < 0 || def.phase == selectedPhaseFilter))
                .OrderBy(def => def.phase)
                .ThenBy(def => def.displayOrder)
                .ThenBy(def => def.defName);
        }

        private static IEnumerable<CompanyDevelopmentDef> AllChronicleNodes()
        {
            return DefDatabase<CompanyDevelopmentDef>.AllDefsListForReading
                .Where(def => !def.hidden
                    && !def.completionLetterLabel.NullOrEmpty()
                    && !def.completionLetterText.NullOrEmpty())
                .OrderBy(def => def.phase)
                .ThenBy(def => def.displayOrder)
                .ThenBy(def => def.defName);
        }

        private void DrawTreeView(Rect body, GameComponent_CompanyDevelopment component)
        {
            Rect left = new Rect(body.x, body.y, 326f, body.height);
            Rect right = new Rect(left.xMax + 12f, body.y, body.width - left.width - 12f, body.height);

            DrawLobCorpPanel(left);
            DrawNodeList(left.ContractedBy(10f), component);

            Rect directiveRect = new Rect(right.x, right.y, right.width, 196f);
            Rect detailRect = new Rect(right.x, directiveRect.yMax + 10f, right.width, right.height - directiveRect.height - 10f);
            DrawLobCorpPanel(directiveRect);
            DrawLobCorpPanel(detailRect);
            DrawDirectivePanel(directiveRect.ContractedBy(12f), component);
            DrawNodeDetails(detailRect.ContractedBy(12f), component);
        }

        private void DrawNodeList(Rect rect, GameComponent_CompanyDevelopment component)
        {
            CompanyDevelopmentDef[] nodes = FilteredNodes().ToArray();
            float totalHeight = 8f;
            int prevPhase = -999;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i].phase != prevPhase)
                {
                    prevPhase = nodes[i].phase;
                    totalHeight += 24f;
                }
                totalHeight += 52f;
            }

            Rect view = new Rect(0f, 0f, rect.width - 16f, Math.Max(rect.height, totalHeight));
            Widgets.BeginScrollView(rect, ref nodeScrollPosition, view);
            float y = 0f;
            int currentHeaderPhase = -999;
            foreach (CompanyDevelopmentDef node in nodes)
            {
                if (node.phase != currentHeaderPhase)
                {
                    currentHeaderPhase = node.phase;
                    DrawSectionBar(new Rect(0f, y, view.width, 20f), "LCStory_PhaseBanner".Translate(currentHeaderPhase));
                    y += 24f;
                }

                bool completed = component.IsCompleted(node);
                bool available = component.IsAvailable(node);
                bool isSelected = selectedNode == node;
                bool isCoreSuppression = node.rewards != null && node.rewards.Any(r => r is Rewards.DevelopmentReward_CoreSuppression);

                Rect row = new Rect(0f, y, view.width, 46f);
                Color accent = completed
                    ? CompletedGreenColor
                    : (available
                        ? (isCoreSuppression ? CrimsonAccentColor : GoldAccentColor)
                        : new Color(0.55f, 0.58f, 0.64f));
                Color bg = isSelected
                    ? new Color(0.18f, 0.13f, 0.11f, 0.96f)
                    : (Mouse.IsOver(row) ? new Color(0.11f, 0.13f, 0.17f, 0.94f) : new Color(0.08f, 0.09f, 0.12f, 0.90f));
                Widgets.DrawBoxSolidWithOutline(row, bg, isSelected ? GoldAccentColor : new Color(accent.r * 0.55f, accent.g * 0.55f, accent.b * 0.55f, 0.8f));
                Widgets.DrawBoxSolid(new Rect(row.x + 2f, row.y + 4f, 4f, row.height - 8f), accent);

                string status = completed
                    ? "LCStory_Status_Completed".Translate()
                    : available
                        ? "LCStory_Status_Available".Translate()
                        : "LCStory_Status_Locked".Translate();
                string kindText = ("LCStory_NodeKind_" + node.kind).Translate();

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = isSelected ? GoldAccentColor : Color.white;
                Widgets.LabelEllipses(new Rect(row.x + 12f, row.y + 3f, row.width - 18f, 22f), node.LabelCap);

                Text.Font = GameFont.Tiny;
                GUI.color = accent;
                Widgets.LabelFit(new Rect(row.x + 12f, row.y + 24f, row.width - 18f, 18f), status + " · " + kindText);
                GUI.color = Color.white;

                if (Widgets.ButtonInvisible(row))
                {
                    selectedNode = node;
                    detailScrollPosition = Vector2.zero;
                    SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
                }
                y += 52f;
            }
            Widgets.EndScrollView();
        }

        private void DrawNodeDetails(Rect rect, GameComponent_CompanyDevelopment component)
        {
            if (selectedNode == null)
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = ColoredText.SubtleGrayColor;
                Widgets.Label(rect, "LCStory_SelectNode".Translate());
                return;
            }

            float contentHeight = Math.Max(rect.height - 4f, lastDetailContentHeight + 24f);
            Rect view = new Rect(0f, 0f, rect.width - 16f, contentHeight);
            Widgets.BeginScrollView(rect, ref detailScrollPosition, view);
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(view);

            DrawSectionBar(listing.GetRect(28f), selectedNode.LabelCap);
            listing.Gap(4f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = new Color(0.84f, 0.86f, 0.90f);
            listing.Label("LCStory_PhaseDepartmentAndKind".Translate(
                selectedNode.phase,
                selectedNode.department == null ? "-" : selectedNode.department.LabelCap,
                ("LCStory_NodeKind_" + selectedNode.kind).Translate()));
            GUI.color = Color.white;
            listing.GapLine(8f);
            listing.Label(selectedNode.description);
            listing.Gap();

            GUI.color = GoldAccentColor;
            listing.Label("LCStory_Prerequisites".Translate());
            GUI.color = Color.white;
            if (selectedNode.prerequisites == null || selectedNode.prerequisites.Count == 0)
            {
                listing.Label("  " + "LCStory_None".Translate());
            }
            else
            {
                foreach (CompanyDevelopmentDef prerequisite in selectedNode.prerequisites)
                {
                    bool done = component.IsCompleted(prerequisite);
                    GUI.color = done ? CompletedGreenColor : Color.white;
                    listing.Label("  " + (done ? "✓ " : "○ ") + prerequisite.LabelCap);
                }
                GUI.color = Color.white;
            }

            listing.Gap();
            GUI.color = GoldAccentColor;
            listing.Label("LCStory_Conditions".Translate());
            GUI.color = Color.white;
            if (selectedNode.conditions == null || selectedNode.conditions.Count == 0)
            {
                listing.Label("  " + "LCStory_None".Translate());
            }
            else
            {
                foreach (DevelopmentCondition condition in selectedNode.conditions)
                {
                    bool satisfied = condition.IsSatisfied(component, selectedNode);
                    GUI.color = satisfied ? CompletedGreenColor : Color.white;
                    listing.Label("  " + (satisfied ? "✓ " : "○ ") + condition.ProgressText(component, selectedNode));
                }
                GUI.color = Color.white;
            }

            DevelopmentCondition_ExaminationPassed examinationCondition = selectedNode.conditions?
                .OfType<DevelopmentCondition_ExaminationPassed>()
                .FirstOrDefault();
            if (examinationCondition?.examination != null)
            {
                bool prerequisitesMet = selectedNode.PrerequisitesCompleted(component)
                    && selectedNode.conditions.Where(condition => condition != examinationCondition)
                        .All(condition => condition.IsSatisfied(component, selectedNode));
                DrawExaminationControls(listing, component, examinationCondition.examination, prerequisitesMet);
            }

            listing.Gap();
            GUI.color = GoldAccentColor;
            listing.Label("LCStory_Rewards".Translate());
            GUI.color = Color.white;
            if (selectedNode.rewards == null || selectedNode.rewards.Count == 0)
            {
                listing.Label("  " + "LCStory_None".Translate());
            }
            else
            {
                foreach (Rewards.DevelopmentReward reward in selectedNode.rewards)
                {
                    listing.Label("  • " + reward.Description);
                }
            }

            listing.GapLine();
            if (component.IsCompleted(selectedNode))
            {
                GUI.color = CompletedGreenColor;
                listing.Label("LCStory_NodeAlreadyCompleted".Translate());
                GUI.color = Color.white;
            }
            else if (selectedNode.manualCompletion)
            {
                bool canComplete = component.CanComplete(selectedNode);
                if (canComplete && DrawLobCorpButton(listing.GetRect(32f), "LCStory_ApproveNode".Translate(), activeLook: true))
                {
                    component.TryCompleteNode(selectedNode);
                }
                else if (!canComplete)
                {
                    listing.Label("LCStory_ApproveNodeLocked".Translate());
                }
            }
            else
            {
                listing.Label("LCStory_NodeCompletesAutomatically".Translate());
            }

            lastDetailContentHeight = listing.CurHeight;
            listing.End();
            Widgets.EndScrollView();
        }

        private void DrawDepartmentsView(Rect body, GameComponent_CompanyDevelopment component)
        {
            DrawLobCorpPanel(body);
            Rect inner = body.ContractedBy(12f);
            CompanyDepartmentDef[] departments = DefDatabase<CompanyDepartmentDef>.AllDefsListForReading
                .OrderBy(d => d.displayOrder)
                .ToArray();

            int columns = 2;
            float cardGap = 12f;
            float cardHeight = 162f;
            int rows = (departments.Length + columns - 1) / columns;
            float totalHeight = Math.Max(inner.height, rows * (cardHeight + cardGap) + 8f);

            Rect view = new Rect(0f, 0f, inner.width - 16f, totalHeight);
            float cardWidth = (view.width - cardGap) / columns;

            Widgets.BeginScrollView(inner, ref departmentScrollPosition, view);
            for (int i = 0; i < departments.Length; i++)
            {
                CompanyDepartmentDef dept = departments[i];
                int col = i % columns;
                int row = i / columns;
                Rect card = new Rect(col * (cardWidth + cardGap), row * (cardHeight + cardGap), cardWidth, cardHeight);

                bool isOpen = component.IsDepartmentOpen(dept);
                bool isPrioritized = component.IsDepartmentPrioritized(dept);
                bool canPrioritize = component.CanPrioritizeDepartment(dept);

                Color accent = isOpen
                    ? CompletedGreenColor
                    : (isPrioritized ? GoldAccentColor : (canPrioritize ? new Color(0.75f, 0.78f, 0.85f) : new Color(0.45f, 0.48f, 0.54f)));
                Widgets.DrawBoxSolidWithOutline(card, new Color(0.08f, 0.09f, 0.12f, 0.94f), isOpen || isPrioritized ? accent : BorderSubtleColor);
                Widgets.DrawBoxSolid(new Rect(card.x + 2f, card.y + 4f, 4f, card.height - 8f), accent);

                Rect cardInner = card.ContractedBy(10f);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = GoldAccentColor;
                Widgets.LabelEllipses(new Rect(cardInner.x + 4f, cardInner.y, cardInner.width - 120f, 24f), dept.LabelCap);

                string statusPill = isOpen
                    ? "LCStory_DeptStatus_Open".Translate()
                    : (isPrioritized
                        ? "LCStory_DeptStatus_Prioritized".Translate()
                        : (canPrioritize ? "LCStory_DeptStatus_Pending".Translate() : "LCStory_DeptStatus_Locked".Translate(dept.minimumPhase)));
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleRight;
                GUI.color = accent;
                Widgets.LabelFit(new Rect(cardInner.xMax - 116f, cardInner.y + 2f, 114f, 20f), statusPill);

                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = new Color(0.84f, 0.86f, 0.90f);
                Widgets.Label(new Rect(cardInner.x + 4f, cardInner.y + 28f, cardInner.width - 6f, 42f), dept.description);

                // Find linked Core Suppression node for this department
                CompanyDevelopmentDef suppressionNode = DefDatabase<CompanyDevelopmentDef>.AllDefsListForReading
                    .FirstOrDefault(n => n.department == dept
                        && n.rewards != null
                        && n.rewards.Any(r => r is Rewards.DevelopmentReward_CoreSuppression));
                CompanyExaminationDef suppressionExam = suppressionNode?.conditions?
                    .OfType<DevelopmentCondition_ExaminationPassed>()
                    .FirstOrDefault()?.examination;

                Rect suppressionLineRect = new Rect(cardInner.x + 4f, cardInner.y + 74f, cardInner.width - 6f, 22f);
                if (suppressionNode != null && suppressionExam != null)
                {
                    bool supDone = component.IsCompleted(suppressionNode);
                    ExaminationRuntime supRuntime = component.GetExaminationRuntime(suppressionExam);
                    string supText = supDone
                        ? "LCStory_DeptSuppression_Done".Translate(suppressionNode.LabelCap)
                        : (supRuntime.status == ExaminationStatus.Active
                            ? "LCStory_DeptSuppression_Active".Translate(FormatTicks(component.ExaminationTicksRemaining(suppressionExam)))
                            : "LCStory_DeptSuppression_Ready".Translate(suppressionNode.LabelCap));
                    GUI.color = supDone ? CompletedGreenColor : (supRuntime.status == ExaminationStatus.Active ? CrimsonAccentColor : ColoredText.SubtleGrayColor);
                    Widgets.LabelEllipses(suppressionLineRect, supText);
                }
                else
                {
                    GUI.color = ColoredText.SubtleGrayColor;
                    Widgets.LabelFit(suppressionLineRect, "LCStory_DeptSuppression_None".Translate());
                }

                GUI.color = Color.white;
                Rect actionRect = new Rect(cardInner.x + 4f, cardInner.yMax - 30f, 165f, 28f);
                if (!isOpen && canPrioritize)
                {
                    string btnLabel = isPrioritized
                        ? "LCStory_DeptAction_Prioritized".Translate()
                        : "LCStory_DeptAction_SetPriority".Translate();
                    if (DrawLobCorpButton(actionRect, btnLabel, isPrioritized) && !isPrioritized)
                    {
                        component.PrioritizeDepartment(dept);
                    }
                }
                else if (suppressionNode != null && suppressionExam != null)
                {
                    bool prereqMet = suppressionNode.PrerequisitesCompleted(component);
                    if (component.CanStartExamination(suppressionExam, out _) && prereqMet)
                    {
                        if (DrawLobCorpButton(actionRect, "LCStory_StartExam".Translate(), true))
                        {
                            component.StartExamination(suppressionExam);
                        }
                    }
                    else
                    {
                        if (DrawLobCorpButton(actionRect, "LCStory_DeptAction_InspectNode".Translate(), false))
                        {
                            selectedNode = suppressionNode;
                            selectedPhaseFilter = -1;
                            activeTab = ConsoleTab.Tree;
                            detailScrollPosition = Vector2.zero;
                        }
                    }
                }
            }
            GUI.color = Color.white;
            Widgets.EndScrollView();
        }

        private void DrawChroniclesView(Rect body, GameComponent_CompanyDevelopment component)
        {
            Rect left = new Rect(body.x, body.y, 330f, body.height);
            Rect right = new Rect(left.xMax + 12f, body.y, body.width - left.width - 12f, body.height);
            DrawLobCorpPanel(left);
            DrawLobCorpPanel(right);

            CompanyDevelopmentDef[] chronicleNodes = AllChronicleNodes().ToArray();
            Rect leftInner = left.ContractedBy(10f);
            Rect leftView = new Rect(0f, 0f, leftInner.width - 16f, Math.Max(leftInner.height, chronicleNodes.Length * 52f + 8f));
            Widgets.BeginScrollView(leftInner, ref chronicleListScrollPosition, leftView);
            float y = 0f;
            foreach (CompanyDevelopmentDef node in chronicleNodes)
            {
                bool unlocked = component.IsCompleted(node);
                bool isSelected = selectedChronicle == node;
                Rect row = new Rect(0f, y, leftView.width, 46f);

                Color accent = unlocked ? CompletedGreenColor : new Color(0.45f, 0.48f, 0.54f);
                Color bg = isSelected
                    ? new Color(0.18f, 0.13f, 0.11f, 0.96f)
                    : (Mouse.IsOver(row) ? new Color(0.11f, 0.13f, 0.17f, 0.94f) : new Color(0.08f, 0.09f, 0.12f, 0.90f));
                Widgets.DrawBoxSolidWithOutline(row, bg, isSelected ? GoldAccentColor : BorderSubtleColor);
                Widgets.DrawBoxSolid(new Rect(row.x + 2f, row.y + 4f, 4f, row.height - 8f), accent);

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = unlocked ? (isSelected ? GoldAccentColor : Color.white) : ColoredText.SubtleGrayColor;
                string title = unlocked
                    ? node.completionLetterLabel.Translate().ToString()
                    : "LCStory_Chronicle_LockedEntry".Translate(node.phase).ToString();
                Widgets.LabelEllipses(new Rect(row.x + 12f, row.y + 4f, row.width - 18f, 22f), title);

                Text.Font = GameFont.Tiny;
                GUI.color = accent;
                Widgets.LabelFit(new Rect(row.x + 12f, row.y + 24f, row.width - 18f, 18f),
                    "LCStory_PhaseBanner".Translate(node.phase) + " · " + node.LabelCap);
                GUI.color = Color.white;

                if (Widgets.ButtonInvisible(row))
                {
                    selectedChronicle = node;
                    chronicleBodyScrollPosition = Vector2.zero;
                    SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
                }
                y += 52f;
            }
            Widgets.EndScrollView();

            Rect rightInner = right.ContractedBy(14f);
            if (selectedChronicle == null)
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = ColoredText.SubtleGrayColor;
                Widgets.Label(rightInner, "LCStory_Chronicle_SelectPrompt".Translate());
                return;
            }

            bool selectedUnlocked = component.IsCompleted(selectedChronicle);
            Rect rightView = new Rect(0f, 0f, rightInner.width - 16f, Math.Max(rightInner.height, lastChronicleContentHeight + 24f));
            Widgets.BeginScrollView(rightInner, ref chronicleBodyScrollPosition, rightView);
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(rightView);

            string heading = selectedUnlocked
                ? selectedChronicle.completionLetterLabel.Translate().ToString()
                : "LCStory_Chronicle_LockedEntry".Translate(selectedChronicle.phase).ToString();
            DrawSectionBar(listing.GetRect(30f), heading);
            listing.Gap(6f);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = GoldAccentColor;
            listing.Label("LCStory_PhaseDepartmentAndKind".Translate(
                selectedChronicle.phase,
                selectedChronicle.department == null ? "-" : selectedChronicle.department.LabelCap,
                ("LCStory_NodeKind_" + selectedChronicle.kind).Translate()));
            listing.GapLine(8f);

            GUI.color = selectedUnlocked ? Color.white : ColoredText.SubtleGrayColor;
            string bodyText = selectedUnlocked
                ? selectedChronicle.completionLetterText.Translate().ToString()
                : "LCStory_Chronicle_LockedHint".Translate(selectedChronicle.LabelCap).ToString();
            listing.Label(bodyText);
            GUI.color = Color.white;

            lastChronicleContentHeight = listing.CurHeight;
            listing.End();
            Widgets.EndScrollView();
        }

        private static void DrawLobCorpPanel(Rect rect)
        {
            if (TexPanelFrame != null)
            {
                GUI.DrawTexture(rect, TexPanelFrame, ScaleMode.StretchToFill);
            }
            else
            {
                Widgets.DrawBoxSolidWithOutline(rect, PanelBgFallback, BorderSubtleColor);
            }
        }

        private static void DrawSectionBar(Rect rect, string label)
        {
            if (TexSectionBar != null)
            {
                GUI.DrawTexture(rect, TexSectionBar, ScaleMode.StretchToFill);
            }
            else
            {
                Widgets.DrawBoxSolid(rect, new Color(0.10f, 0.12f, 0.16f, 0.95f));
            }

            GUI.color = GoldAccentColor;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.LabelFit(new Rect(rect.x + 10f, rect.y, rect.width - 14f, rect.height), label);
            GUI.color = Color.white;
        }

        private static bool DrawLobCorpButton(Rect rect, string label, bool activeLook)
        {
            bool hovered = Mouse.IsOver(rect);
            Texture2D tex = (activeLook || hovered) ? TexTabActive : TexTabNormal;
            if (tex != null)
            {
                GUI.color = hovered && !activeLook ? new Color(1.10f, 1.06f, 1.0f) : Color.white;
                GUI.DrawTexture(rect, tex, ScaleMode.StretchToFill);
            }
            else
            {
                Widgets.DrawBoxSolidWithOutline(
                    rect,
                    activeLook ? new Color(0.22f, 0.10f, 0.12f, 0.95f) : new Color(0.09f, 0.11f, 0.14f, 0.94f),
                    (activeLook || hovered) ? GoldAccentColor : BorderSubtleColor);
            }

            GUI.color = (activeLook || hovered) ? GoldAccentColor : Color.white;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.LabelFit(rect.ContractedBy(6f, 0f), label);
            GUI.color = Color.white;

            if (Widgets.ButtonInvisible(rect))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                return true;
            }
            return false;
        }

        private static void DrawExaminationControls(Listing_Standard listing, GameComponent_CompanyDevelopment component, CompanyExaminationDef examination, bool prerequisitesMet)
        {
            ExaminationRuntime runtime = component.GetExaminationRuntime(examination);
            listing.Gap();
            GUI.color = GoldAccentColor;
            listing.Label(examination.LabelCap);
            GUI.color = Color.white;
            listing.Label(examination.description);
            if (runtime.status == ExaminationStatus.Active)
            {
                int ticksRemaining = component.ExaminationTicksRemaining(examination);
                if (ticksRemaining >= 0)
                {
                    listing.Label("LCStory_ExamTimeRemaining".Translate(FormatTicks(ticksRemaining)));
                }
                foreach (string progressLine in component.GetExaminationProgressLines(examination))
                {
                    listing.Label("  - " + progressLine);
                }
            }
            else if (runtime.status == ExaminationStatus.Cooldown && component.ExaminationCooldownRemaining(examination) > 0)
            {
                listing.Label("LCStory_ExamCooldownRemaining".Translate(FormatTicks(component.ExaminationCooldownRemaining(examination))));
            }
            else if (!prerequisitesMet)
            {
                listing.Label("LCStory_ExamPrerequisitesMissing".Translate());
            }
            else if (runtime.status != ExaminationStatus.Passed)
            {
                string rejectionReason;
                if (component.CanStartExamination(examination, out rejectionReason))
                {
                    if (DrawLobCorpButton(listing.GetRect(30f), "LCStory_StartExam".Translate(), activeLook: true))
                    {
                        component.StartExamination(examination);
                    }
                }
                else if (!rejectionReason.NullOrEmpty())
                {
                    listing.Label(rejectionReason);
                }
            }
        }

        private static string FormatTicks(int ticks)
        {
            return ((float)ticks / 2500f).ToString("0.0") + " " + "LCStory_GameHours".Translate();
        }

        private static void DrawDirectivePanel(Rect rect, GameComponent_CompanyDevelopment component)
        {
            CompanyDirectiveDef directive = component.ActiveDirective;
            DirectiveRuntime runtime = component.ActiveDirectiveRuntime;
            DrawSectionBar(new Rect(rect.x, rect.y, rect.width, 26f), "LCStory_DirectivePanel".Translate());
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            if (directive == null || runtime == null)
            {
                GUI.color = ColoredText.SubtleGrayColor;
                Widgets.Label(new Rect(rect.x, rect.y + 32f, rect.width, 44f), "LCStory_NoActiveDirective".Translate());
                GUI.color = Color.white;
                DrawDepartmentPriority(new Rect(rect.x, rect.yMax - 55f, rect.width, 52f), component);
                return;
            }

            GUI.color = GoldAccentColor;
            Widgets.Label(new Rect(rect.x, rect.y + 30f, rect.width, 24f), directive.LabelCap);
            GUI.color = Color.white;
            float y = rect.y + 54f;
            foreach (DirectiveObjective objective in directive.objectives)
            {
                bool done = objective.IsSatisfied(component, runtime);
                GUI.color = done ? CompletedGreenColor : Color.white;
                Widgets.Label(new Rect(rect.x, y, rect.width, 20f), (done ? "✓ " : "○ ") + objective.ProgressText(component, runtime));
                y += 20f;
            }
            GUI.color = Color.white;
            int remaining = Find.TickManager == null ? 0 : Math.Max(0, runtime.deadlineTick - Find.TickManager.TicksGame);
            Widgets.Label(new Rect(rect.x, y, rect.width, 20f), "LCStory_ExamTimeRemaining".Translate(FormatTicks(remaining)));
            DrawDepartmentPriority(new Rect(rect.x, rect.yMax - 55f, rect.width, 52f), component);
        }

        private static void DrawDepartmentPriority(Rect rect, GameComponent_CompanyDevelopment component)
        {
            CompanyDepartmentDef[] candidates = DefDatabase<CompanyDepartmentDef>.AllDefsListForReading
                .Where(component.CanPrioritizeDepartment)
                .OrderBy(def => def.displayOrder)
                .Take(3)
                .ToArray();
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.84f, 0.86f, 0.90f);
            Widgets.Label(new Rect(rect.x, rect.y, rect.width, 20f), "LCStory_DepartmentPriority".Translate(
                component.PrioritizedDepartment == null ? "-" : component.PrioritizedDepartment.LabelCap));
            GUI.color = Color.white;
            if (candidates.Length == 0)
            {
                return;
            }
            float width = rect.width / candidates.Length;
            for (int i = 0; i < candidates.Length; i++)
            {
                CompanyDepartmentDef candidate = candidates[i];
                bool active = component.PrioritizedDepartment == candidate;
                if (DrawLobCorpButton(new Rect(rect.x + width * i, rect.y + 23f, width - 6f, 28f), candidate.LabelCap, activeLook: active))
                {
                    component.PrioritizeDepartment(candidate);
                }
            }
        }

        private static void DrawExpeditionHeaderButton(Rect headerRect, GameComponent_CompanyDevelopment component)
        {
            if (component == null)
            {
                return;
            }

            Rect btnRect = new Rect(headerRect.xMax - 208f, headerRect.y + 9f, 196f, 30f);

            // Show T1 Origin Branch while Phase 0 is open/active
            if (DrawTierButton(
                    btnRect,
                    component.ActiveOriginBranchSite,
                    component.CanRescanOriginBranch(out string originReason),
                    originReason,
                    component.IsOriginDiscoveryPending,
                    "LCStory_LocateOriginBranch",
                    "LCStory_RescanOriginBranch",
                    () => component.TrySpawnAbandonedBranchSite(manual: true)))
            {
                return;
            }

            // Show T2 Deep Branch once Organizational Integration is complete
            if (DrawTierButton(
                    btnRect,
                    component.ActiveDeepBranchSite,
                    component.CanScanDeepBranchRuin(out string deepReason),
                    deepReason,
                    component.IsDeepBranchExpeditionUnlocked && !component.IsDeepBranchExpeditionCompleted,
                    "LCStory_LocateDeepBranch",
                    "LCStory_ScanDeepBranch",
                    () => component.TrySpawnDeepBranchRuinSite(manual: true)))
            {
                return;
            }

            // Show T3 Sunken Vault once Institutional Crisis is complete
            if (DrawTierButton(
                    btnRect,
                    component.ActiveSunkenVaultSite,
                    component.CanScanSunkenVaultBranch(out string sunkenReason),
                    sunkenReason,
                    component.IsSunkenVaultExpeditionUnlocked && !component.IsSunkenVaultExpeditionCompleted,
                    "LCStory_LocateSunkenVault",
                    "LCStory_ScanSunkenVault",
                    () => component.TrySpawnSunkenVaultBranchSite(manual: true)))
            {
                return;
            }

            // Show T4 Abyssal Origin Sanctuary once Corporate Endgame is complete
            DrawTierButton(
                btnRect,
                component.ActiveAbyssalOriginSite,
                component.CanScanAbyssalOriginBranch(out string abyssalReason),
                abyssalReason,
                component.IsAbyssalOriginExpeditionUnlocked && !component.IsAbyssalOriginExpeditionCompleted,
                "LCStory_LocateAbyssalOrigin",
                "LCStory_ScanAbyssalOrigin",
                () => component.TrySpawnAbyssalOriginBranchSite(manual: true));
        }

        private static bool DrawTierButton(
            Rect btnRect,
            RimWorld.Planet.Site activeSite,
            bool canScan,
            string disabledReason,
            bool shouldShow,
            string locateKey,
            string scanKey,
            System.Action onClick)
        {
            if (activeSite == null && !canScan && !shouldShow)
            {
                return false;
            }

            string label = activeSite != null
                ? locateKey.Translate().ToString()
                : scanKey.Translate().ToString();
            bool enabled = activeSite != null || canScan;
            if (!enabled && !disabledReason.NullOrEmpty())
            {
                TooltipHandler.TipRegion(btnRect, disabledReason);
            }
            if (DrawLobCorpButton(btnRect, label, activeLook: activeSite != null) && enabled)
            {
                onClick?.Invoke();
            }
            return true;
        }
    }
}
