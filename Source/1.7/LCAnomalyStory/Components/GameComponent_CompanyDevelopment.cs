using System;
using System.Collections.Generic;
using System.Linq;
using LCAnomalyStory.Compatibility;
using LCAnomalyStory.Defs;
using LCAnomalyStory.Examinations;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace LCAnomalyStory.Components
{
    public class GameComponent_CompanyDevelopment : GameComponent
    {
        public const int CurrentDataVersion = 4;
        public const int ExaminationFrameworkApiVersion = CompanyExaminationDef.FrameworkApiVersion;
        public const string StatisticValidWorks = "validWorks";
        public const string StatisticGoodWorks = "goodWorks";
        public const string StatisticPeBoxProduced = "peBoxProduced";
        public const string StatisticEgoExtracted = "egoExtracted";
        public const string StatisticExaminationsPassed = "examinationsPassed";
        public const string StatisticMeltdownWaves = "meltdownWaves";
        public const string StatisticMeltdownsResolved = "meltdownsResolved";
        public const string StatisticMeltdownsBreached = "meltdownsBreached";
        public const string StatisticAbnormalitiesExtracted = "abnormalitiesExtracted";
        public const string StatisticBranchTerminalHacked = "branchTerminalHacked";
        public const string StatisticBranchCogitoRecovered = "branchCogitoRecovered";
        public const string StatisticBranchDeepCoreRecovered = "branchDeepCoreRecovered";
        public const string StatisticBranchSunkenVaultRecovered = "branchSunkenVaultRecovered";
        public const string StatisticBranchAbyssalOriginRecovered = "branchAbyssalOriginRecovered";

        public const string NodeOriginContainment = "LCStory_OriginBranchContainment";
        public const string NodeOriginCogito = "LCStory_OriginBranchCogito";
        public const string NodeCompanyCharter = "LCStory_CompanyCharter";
        public const string NodeOrganizationalIntegration = "LCStory_OrganizationalIntegration";
        public const string NodeDeepBranchExpedition = "LCStory_DeepBranchExpedition";
        public const string NodeInstitutionalCrisis = "LCStory_InstitutionalCrisis";
        public const string NodeSunkenVaultExpedition = "LCStory_SunkenVaultExpedition";
        public const string NodeCorporateEndgame = "LCStory_CorporateEndgame";
        public const string NodeAbyssalOriginExpedition = "LCStory_AbyssalOriginExpedition";

        private int dataVersion = CurrentDataVersion;
        private int nextEvaluationTick;
        private HashSet<string> completedNodes = new HashSet<string>();
        private HashSet<string> appliedRewards = new HashSet<string>();
        private HashSet<string> sentCompletionLetters = new HashSet<string>();
        private HashSet<string> openDepartments = new HashSet<string>();
        private Dictionary<string, long> statistics = new Dictionary<string, long>();
        private Dictionary<string, DevelopmentNodeRuntime> nodeRuntime = new Dictionary<string, DevelopmentNodeRuntime>();
        private Dictionary<string, ExaminationRuntime> examinations = new Dictionary<string, ExaminationRuntime>();
        private CompanyExaminationDef activeExaminationCache;
        private DirectiveRuntime activeDirective;
        private int nextDirectiveTick;
        private string prioritizedDepartment;
        private bool originBranchSpawned;
        private int originBranchScheduledTick;
        private int nextOriginRescanTick;
        private Site activeOriginBranchSite;
        private bool deepBranchSpawned;
        private int nextDeepBranchScanTick;
        private Site activeDeepBranchSite;
        private bool sunkenVaultSpawned;
        private int nextSunkenVaultScanTick;
        private Site activeSunkenVaultSite;
        private bool abyssalOriginSpawned;
        private int nextAbyssalOriginScanTick;
        private Site activeAbyssalOriginSite;
        private bool evaluating;
        private TimeSpeed? lastObservedTimeSpeed;
        private float lastHokmaPausePenaltyTime = -10f;

        public GameComponent_CompanyDevelopment(Game game)
        {
        }

        public int CurrentPhase
        {
            get
            {
                return DefDatabase<CompanyDevelopmentDef>.AllDefsListForReading
                    .Where(IsCompleted)
                    .Select(def => def.phase)
                    .DefaultIfEmpty(0)
                    .Max();
            }
        }

        public IEnumerable<string> OpenDepartments
        {
            get { return openDepartments; }
        }

        public CompanyExaminationDef ActiveExamination
        {
            get
            {
                ExaminationRuntime cachedRuntime;
                if (activeExaminationCache != null
                    && examinations.TryGetValue(activeExaminationCache.defName, out cachedRuntime)
                    && cachedRuntime != null
                    && cachedRuntime.status == ExaminationStatus.Active)
                {
                    return activeExaminationCache;
                }

                // 空闲时只读已有考验的状态，避免每个游戏刻构建捕获委托并遍历全部 Def。
                activeExaminationCache = null;
                foreach (var entry in examinations)
                {
                    if (entry.Value?.status != ExaminationStatus.Active) continue;
                    activeExaminationCache = DefDatabase<CompanyExaminationDef>.GetNamedSilentFail(entry.Key);
                    if (activeExaminationCache != null) break;
                }
                return activeExaminationCache;
            }
        }

        public ExaminationRuntime ActiveExaminationRuntime
        {
            get
            {
                CompanyExaminationDef examination = ActiveExamination;
                return examination == null ? null : GetExaminationRuntime(examination);
            }
        }

        public CompanyDirectiveDef ActiveDirective
        {
            get
            {
                return activeDirective == null || activeDirective.defName.NullOrEmpty()
                    ? null
                    : DefDatabase<CompanyDirectiveDef>.GetNamedSilentFail(activeDirective.defName);
            }
        }

        public DirectiveRuntime ActiveDirectiveRuntime
        {
            get { return activeDirective; }
        }

        public CompanyDepartmentDef PrioritizedDepartment
        {
            get { return prioritizedDepartment.NullOrEmpty() ? null : DefDatabase<CompanyDepartmentDef>.GetNamedSilentFail(prioritizedDepartment); }
        }

        public Site ActiveOriginBranchSite
        {
            get
            {
                if (activeOriginBranchSite == null || activeOriginBranchSite.Destroyed || !activeOriginBranchSite.Spawned)
                {
                    return null;
                }
                return activeOriginBranchSite;
            }
        }

        public bool IsOriginDiscoveryPending
        {
            get
            {
                return !completedNodes.Contains(NodeCompanyCharter);
            }
        }

        public Site ActiveDeepBranchSite
        {
            get
            {
                if (activeDeepBranchSite == null || activeDeepBranchSite.Destroyed || !activeDeepBranchSite.Spawned)
                {
                    return null;
                }
                return activeDeepBranchSite;
            }
        }

        public bool IsDeepBranchExpeditionUnlocked
        {
            get
            {
                return completedNodes.Contains(NodeOrganizationalIntegration);
            }
        }

        public bool IsDeepBranchExpeditionCompleted
        {
            get
            {
                return completedNodes.Contains(NodeDeepBranchExpedition);
            }
        }

        public Site ActiveSunkenVaultSite
        {
            get
            {
                if (activeSunkenVaultSite == null || activeSunkenVaultSite.Destroyed || !activeSunkenVaultSite.Spawned)
                {
                    return null;
                }
                return activeSunkenVaultSite;
            }
        }

        public bool IsSunkenVaultExpeditionUnlocked
        {
            get
            {
                return completedNodes.Contains(NodeInstitutionalCrisis);
            }
        }

        public bool IsSunkenVaultExpeditionCompleted
        {
            get
            {
                return completedNodes.Contains(NodeSunkenVaultExpedition);
            }
        }

        public Site ActiveAbyssalOriginSite
        {
            get
            {
                if (activeAbyssalOriginSite == null || activeAbyssalOriginSite.Destroyed || !activeAbyssalOriginSite.Spawned)
                {
                    return null;
                }
                return activeAbyssalOriginSite;
            }
        }

        public bool IsAbyssalOriginExpeditionUnlocked
        {
            get
            {
                return completedNodes.Contains(NodeCorporateEndgame);
            }
        }

        public bool IsAbyssalOriginExpeditionCompleted
        {
            get
            {
                return completedNodes.Contains(NodeAbyssalOriginExpedition);
            }
        }

        public IEnumerable<CompanyDevelopmentDef> GetUnlockedChronicles()
        {
            return OrderedNodes()
                .Where(def => IsCompleted(def)
                    && !def.completionLetterLabel.NullOrEmpty()
                    && !def.completionLetterText.NullOrEmpty());
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref dataVersion, "dataVersion", 0);
            Scribe_Values.Look(ref nextEvaluationTick, "nextEvaluationTick", 0);
            Scribe_Collections.Look(ref completedNodes, "completedNodes", LookMode.Value);
            Scribe_Collections.Look(ref appliedRewards, "appliedRewards", LookMode.Value);
            Scribe_Collections.Look(ref sentCompletionLetters, "sentCompletionLetters", LookMode.Value);
            Scribe_Collections.Look(ref openDepartments, "openDepartments", LookMode.Value);
            Scribe_Collections.Look(ref statistics, "statistics", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref nodeRuntime, "nodeRuntime", LookMode.Value, LookMode.Deep);
            Scribe_Collections.Look(ref examinations, "examinations", LookMode.Value, LookMode.Deep);
            Scribe_Deep.Look(ref activeDirective, "activeDirective");
            Scribe_Values.Look(ref nextDirectiveTick, "nextDirectiveTick", 0);
            Scribe_Values.Look(ref prioritizedDepartment, "prioritizedDepartment");
            Scribe_Values.Look(ref originBranchSpawned, "originBranchSpawned", false);
            Scribe_Values.Look(ref originBranchScheduledTick, "originBranchScheduledTick", 0);
            Scribe_Values.Look(ref nextOriginRescanTick, "nextOriginRescanTick", 0);
            Scribe_References.Look(ref activeOriginBranchSite, "activeOriginBranchSite");
            Scribe_Values.Look(ref deepBranchSpawned, "deepBranchSpawned", false);
            Scribe_Values.Look(ref nextDeepBranchScanTick, "nextDeepBranchScanTick", 0);
            Scribe_References.Look(ref activeDeepBranchSite, "activeDeepBranchSite");
            Scribe_Values.Look(ref sunkenVaultSpawned, "sunkenVaultSpawned", false);
            Scribe_Values.Look(ref nextSunkenVaultScanTick, "nextSunkenVaultScanTick", 0);
            Scribe_References.Look(ref activeSunkenVaultSite, "activeSunkenVaultSite");
            Scribe_Values.Look(ref abyssalOriginSpawned, "abyssalOriginSpawned", false);
            Scribe_Values.Look(ref nextAbyssalOriginScanTick, "nextAbyssalOriginScanTick", 0);
            Scribe_References.Look(ref activeAbyssalOriginSite, "activeAbyssalOriginSite");

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                EnsureCollections();
            }
        }

        public override void StartedNewGame()
        {
            base.StartedNewGame();
            lastObservedTimeSpeed = null;
            InitializeRuntime(false);
        }

        public override void LoadedGame()
        {
            base.LoadedGame();
            lastObservedTimeSpeed = null;
            InitializeRuntime(true);
        }

        public override void GameComponentOnGUI()
        {
            base.GameComponentOnGUI();
            UI.CoreSuppressionOverlayDrawer.DrawOnGUI();
        }

        public override void GameComponentUpdate()
        {
            base.GameComponentUpdate();
            if (Current.ProgramState != ProgramState.Playing || Find.TickManager == null)
            {
                lastObservedTimeSpeed = null;
                return;
            }

            TimeSpeed curSpeed = Find.TickManager.CurTimeSpeed;
            if (LCAnomalyCore.GameComponent.GameComponent_LC.Instance?.SuppressionTimeLockActive == true
                && lastObservedTimeSpeed.HasValue
                && lastObservedTimeSpeed.Value != TimeSpeed.Paused
                && curSpeed == TimeSpeed.Paused)
            {
                ApplyHokmaPauseRecoil();
            }

            lastObservedTimeSpeed = curSpeed;
        }

        private void ApplyHokmaPauseRecoil()
        {
            float nowRealtime = UnityEngine.Time.realtimeSinceStartup;
            if (nowRealtime - lastHokmaPausePenaltyTime < 3.0f)
            {
                return;
            }

            lastHokmaPausePenaltyTime = nowRealtime;
            Map home = Find.AnyPlayerHomeMap ?? Find.CurrentMap;
            var pawns = home?.mapPawns?.FreeColonistsSpawned;
            if (pawns != null)
            {
                for (int i = 0; i < pawns.Count; i++)
                {
                    Pawn p = pawns[i];
                    if (p != null && !p.Dead && LCAnomalyCore.Util.DamageUtils.CanTakeMentalDamage(p))
                    {
                        LCAnomalyCore.Util.DamageUtils.ApplyMentalDamage(
                            p,
                            6f,
                            new DamageInfo(LCAnomalyCore.Defs.DamageDefOf.LC_WhiteDamage ?? DamageDefOf.Burn, 6f));
                    }
                }
            }

            Messages.Message("LCStory_HokmaPausePenaltyMsg".Translate(), MessageTypeDefOf.NegativeEvent, false);
        }

        public override void GameComponentTick()
        {
            TickActiveExamination();
            if (Find.TickManager.TicksGame < nextEvaluationTick)
            {
                return;
            }
            nextEvaluationTick = Find.TickManager.TicksGame + 250;
            EvaluateOriginBranchTrigger();
            EvaluateAvailableNodes();
            EvaluateDirective();
        }

        public bool IsCompleted(CompanyDevelopmentDef node)
        {
            return node != null && completedNodes.Contains(node.defName);
        }

        public bool IsAvailable(CompanyDevelopmentDef node)
        {
            return node != null && !node.hidden && !IsCompleted(node) && node.PrerequisitesCompleted(this);
        }

        public bool CanComplete(CompanyDevelopmentDef node)
        {
            return IsAvailable(node) && node.ConditionsSatisfied(this);
        }

        public bool TryCompleteNode(CompanyDevelopmentDef node, bool force = false)
        {
            if (node == null || IsCompleted(node))
            {
                return false;
            }
            if (!force && !CanComplete(node))
            {
                return false;
            }

            completedNodes.Add(node.defName);
            ApplyRewards(node);
            SendCompletionLetter(node);
            ActivateAvailableNodes();
            return true;
        }

        public void RecordStatistic(string statistic, long amount)
        {
            if (statistic.NullOrEmpty() || amount <= 0)
            {
                return;
            }
            statistics[statistic] = GetStatistic(statistic) + amount;
            EvaluateAvailableNodes();
        }

        public long GetStatistic(string statistic)
        {
            long value;
            return !statistic.NullOrEmpty() && statistics.TryGetValue(statistic, out value) ? value : 0L;
        }

        public long GetActivationBaseline(CompanyDevelopmentDef node, string statistic)
        {
            DevelopmentNodeRuntime runtime = EnsureNodeRuntime(node);
            long value;
            return runtime.statisticBaselines.TryGetValue(statistic, out value) ? value : 0L;
        }

        public bool IsDepartmentOpen(CompanyDepartmentDef department)
        {
            return department != null && openDepartments.Contains(department.defName);
        }

        public bool OpenDepartment(CompanyDepartmentDef department)
        {
            if (department == null)
            {
                return false;
            }
            openDepartments.Add(department.defName);
            return true;
        }

        public bool IsDepartmentPrioritized(CompanyDepartmentDef department)
        {
            return department != null && prioritizedDepartment == department.defName;
        }

        public bool CanPrioritizeDepartment(CompanyDepartmentDef department)
        {
            return department != null
                && !IsDepartmentOpen(department)
                && department.minimumPhase <= CurrentPhase + 1;
        }

        public bool PrioritizeDepartment(CompanyDepartmentDef department)
        {
            if (!CanPrioritizeDepartment(department))
            {
                return false;
            }
            prioritizedDepartment = department.defName;
            EvaluateAvailableNodes();
            return true;
        }

        public bool IsExaminationPassed(CompanyExaminationDef examination)
        {
            if (examination == null)
            {
                return false;
            }
            ExaminationRuntime runtime = GetExaminationRuntime(examination);
            return runtime.everPassed || runtime.status == ExaminationStatus.Passed;
        }

        public bool IsExaminationNodePrerequisitesMet(CompanyExaminationDef examination)
        {
            if (examination == null)
            {
                return false;
            }
            foreach (CompanyDevelopmentDef node in DefDatabase<CompanyDevelopmentDef>.AllDefsListForReading)
            {
                if (node.conditions != null
                    && node.conditions.OfType<Conditions.DevelopmentCondition_ExaminationPassed>().Any(condition => condition.examination == examination)
                    && (IsCompleted(node) || node.PrerequisitesCompleted(this)))
                {
                    return true;
                }
            }
            return false;
        }

        public bool CanStartExamination(CompanyExaminationDef examination)
        {
            string unused;
            return CanStartExamination(examination, out unused);
        }

        public bool CanStartExamination(CompanyExaminationDef examination, out string rejectionReason)
        {
            return CanStartExaminationInternal(examination, allowRepeatable: false, out rejectionReason);
        }

        public bool CanStartRepeatableExamination(CompanyExaminationDef examination, out string rejectionReason)
        {
            return CanStartExaminationInternal(examination, allowRepeatable: true, out rejectionReason);
        }

        private bool CanStartExaminationInternal(CompanyExaminationDef examination, bool allowRepeatable, out string rejectionReason)
        {
            rejectionReason = null;
            if (examination == null)
            {
                rejectionReason = "LCStory_ExamStartUnavailable".Translate();
                return false;
            }
            if (ActiveExamination != null)
            {
                rejectionReason = "LCStory_ExamStartAnotherActive".Translate();
                return false;
            }
            ExaminationRuntime runtime = GetExaminationRuntime(examination);
            if (!allowRepeatable && (runtime.everPassed || runtime.status == ExaminationStatus.Passed))
            {
                rejectionReason = "LCStory_ExamStartAlreadyPassed".Translate();
                return false;
            }
            if (Find.TickManager == null)
            {
                rejectionReason = "LCStory_ExamStartUnavailable".Translate();
                return false;
            }
            if (Find.TickManager.TicksGame < runtime.retryAvailableTick)
            {
                rejectionReason = "LCStory_ExamStartCooldown".Translate();
                return false;
            }

            ExaminationContext context = GetExaminationContext(examination);
            try
            {
                return examination.Worker.CanStart(context, out rejectionReason);
            }
            catch (Exception exception)
            {
                rejectionReason = "LCStory_ExamStartWorkerError".Translate();
                Log.Error("[LC Anomaly Story] Examination worker CanStart failed for " + examination.defName + ": " + exception);
                return false;
            }
        }

        public bool StartExamination(CompanyExaminationDef examination)
        {
            return StartExaminationInternal(examination, allowRepeatable: false);
        }

        public bool StartRepeatableExamination(CompanyExaminationDef examination)
        {
            return StartExaminationInternal(examination, allowRepeatable: true);
        }

        private bool StartExaminationInternal(CompanyExaminationDef examination, bool allowRepeatable)
        {
            string rejectionReason;
            if (!CanStartExaminationInternal(examination, allowRepeatable, out rejectionReason))
            {
                return false;
            }
            ExaminationRuntime runtime = GetExaminationRuntime(examination);
            int now = Find.TickManager.TicksGame;
            runtime.status = ExaminationStatus.Active;
            activeExaminationCache = examination;
            runtime.startTick = now;
            runtime.deadlineTick = examination.HasDeadline ? now + examination.durationTicks : -1;
            runtime.retryAvailableTick = -1;
            runtime.nextWorkerTick = now;
            runtime.attempts++;
            runtime.statisticBaselines = new Dictionary<string, long>(statistics);
            runtime.ResetAttemptState();

            ExaminationContext context = GetExaminationContext(examination);
            try
            {
                examination.Worker.OnStarted(context);
            }
            catch (Exception exception)
            {
                Log.Error("[LC Anomaly Story] Examination worker OnStarted failed for " + examination.defName + ": " + exception);
                if (runtime.status == ExaminationStatus.Active)
                {
                    runtime.status = runtime.everPassed ? ExaminationStatus.Passed : ExaminationStatus.Inactive;
                    activeExaminationCache = null;
                    runtime.nextWorkerTick = -1;
                    runtime.lastOutcomeReason = "LCStory_ExamStartWorkerError".Translate();
                    TryNotifyCancelled(examination, context);
                    runtime.startTick = -1;
                    runtime.deadlineTick = -1;
                }
                return runtime.status == ExaminationStatus.Active;
            }

            if (runtime.status != ExaminationStatus.Active)
            {
                return true;
            }

            Find.LetterStack.ReceiveLetter(
                "LCStory_ExamStartedTitle".Translate(examination.LabelCap),
                examination.description,
                LetterDefOf.NeutralEvent);
            return true;
        }

        public bool PassExamination(CompanyExaminationDef examination, string reason = null)
        {
            if (!IsActiveExamination(examination))
            {
                return false;
            }

            ExaminationRuntime runtime = GetExaminationRuntime(examination);
            runtime.status = ExaminationStatus.Passed;
            runtime.everPassed = true;
            activeExaminationCache = null;
            runtime.retryAvailableTick = -1;
            runtime.nextWorkerTick = -1;
            runtime.lastOutcomeReason = reason;
            ExaminationContext context = GetExaminationContext(examination);
            TryInvokeLifecycle(examination, "OnPassed", () => examination.Worker.OnPassed(context));
            RecordStatistic("examinationsPassed", 1L);
            Find.LetterStack.ReceiveLetter(
                "LCStory_ExamPassedTitle".Translate(examination.LabelCap),
                WithOutcomeReason("LCStory_ExamPassedText".Translate(examination.LabelCap), reason),
                LetterDefOf.PositiveEvent);
            return true;
        }

        public bool FailExamination(CompanyExaminationDef examination, string reason = null)
        {
            if (!IsActiveExamination(examination))
            {
                return false;
            }

            ExaminationRuntime runtime = GetExaminationRuntime(examination);
            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            runtime.status = ExaminationStatus.Cooldown;
            activeExaminationCache = null;
            runtime.retryAvailableTick = now + examination.retryCooldownTicks;
            runtime.nextWorkerTick = -1;
            runtime.lastOutcomeReason = reason;
            ExaminationContext context = GetExaminationContext(examination);
            TryInvokeLifecycle(examination, "OnFailed", () => examination.Worker.OnFailed(context));
            Find.LetterStack.ReceiveLetter(
                "LCStory_ExamFailedTitle".Translate(examination.LabelCap),
                WithOutcomeReason("LCStory_ExamFailedText".Translate(examination.LabelCap), reason),
                LetterDefOf.NegativeEvent);
            return true;
        }

        public bool CancelExamination(CompanyExaminationDef examination, string reason = null)
        {
            if (!IsActiveExamination(examination))
            {
                return false;
            }

            ExaminationRuntime runtime = GetExaminationRuntime(examination);
            runtime.status = ExaminationStatus.Inactive;
            activeExaminationCache = null;
            runtime.startTick = -1;
            runtime.deadlineTick = -1;
            runtime.retryAvailableTick = -1;
            runtime.nextWorkerTick = -1;
            runtime.lastOutcomeReason = reason;
            ExaminationContext context = GetExaminationContext(examination);
            TryNotifyCancelled(examination, context);
            return true;
        }

        public ExaminationRuntime GetExaminationRuntime(CompanyExaminationDef examination)
        {
            if (examination == null)
            {
                throw new ArgumentNullException(nameof(examination));
            }
            ExaminationRuntime runtime;
            if (examinations.TryGetValue(examination.defName, out runtime) && runtime != null)
            {
                runtime.EnsureCollections();
                return runtime;
            }
            runtime = new ExaminationRuntime();
            examinations[examination.defName] = runtime;
            return runtime;
        }

        public ExaminationContext GetExaminationContext(CompanyExaminationDef examination)
        {
            return new ExaminationContext(this, examination, GetExaminationRuntime(examination));
        }

        public bool TryGetActiveExaminationContext(out ExaminationContext context)
        {
            CompanyExaminationDef examination = ActiveExamination;
            context = examination == null ? null : GetExaminationContext(examination);
            return context != null;
        }

        public void ModifyActiveExaminationStudySuccessRate(ref float value)
        {
            ExaminationContext context;
            if (!TryGetActiveExaminationContext(out context))
            {
                return;
            }
            try
            {
                context.Definition.Worker.ModifyStudySuccessRate(context, ref value);
            }
            catch (Exception exception)
            {
                Log.ErrorOnce(
                    "[LC Anomaly Story] Examination worker ModifyStudySuccessRate failed for "
                    + context.Definition.defName + ": " + exception,
                    (context.Definition.defName + ":ModifyStudySuccessRate").GetHashCode());
            }
        }

        public IEnumerable<string> GetExaminationProgressLines(CompanyExaminationDef examination)
        {
            if (examination == null)
            {
                return Enumerable.Empty<string>();
            }
            try
            {
                return examination.Worker.ProgressLines(GetExaminationContext(examination)).ToList();
            }
            catch (Exception exception)
            {
                Log.ErrorOnce(
                    "[LC Anomaly Story] Examination worker ProgressLines failed for "
                    + examination.defName + ": " + exception,
                    (examination.defName + ":ProgressLines").GetHashCode());
                return new[] { "LCStory_ExamProgressWorkerError".Translate().ToString() };
            }
        }

        public string GetExaminationStateLabel(CompanyExaminationDef examination)
        {
            ExaminationRuntime runtime = GetExaminationRuntime(examination);
            switch (runtime.status)
            {
                case ExaminationStatus.Active:
                    return "LCStory_ExamState_Active".Translate();
                case ExaminationStatus.Cooldown:
                    return Find.TickManager != null && Find.TickManager.TicksGame >= runtime.retryAvailableTick
                        ? "LCStory_ExamState_Ready".Translate()
                        : "LCStory_ExamState_Cooldown".Translate();
                case ExaminationStatus.Passed:
                    return "LCStory_ExamState_Passed".Translate();
                default:
                    return "LCStory_ExamState_Ready".Translate();
            }
        }

        public int ExaminationTicksRemaining(CompanyExaminationDef examination)
        {
            ExaminationRuntime runtime = GetExaminationRuntime(examination);
            return runtime.status == ExaminationStatus.Active && runtime.deadlineTick >= 0 && Find.TickManager != null
                ? Math.Max(0, runtime.deadlineTick - Find.TickManager.TicksGame)
                : -1;
        }

        public int ExaminationCooldownRemaining(CompanyExaminationDef examination)
        {
            ExaminationRuntime runtime = GetExaminationRuntime(examination);
            return runtime.status == ExaminationStatus.Cooldown && Find.TickManager != null
                ? Math.Max(0, runtime.retryAvailableTick - Find.TickManager.TicksGame)
                : 0;
        }

        public void EvaluateAvailableNodes()
        {
            if (evaluating || Current.Game == null)
            {
                return;
            }

            evaluating = true;
            try
            {
                ActivateAvailableNodes();
                bool completedAny;
                do
                {
                    completedAny = false;
                    foreach (CompanyDevelopmentDef node in OrderedNodes())
                    {
                        if (IsAvailable(node) && !node.manualCompletion && node.ConditionsSatisfied(this))
                        {
                            completedAny |= TryCompleteNode(node);
                        }
                    }
                }
                while (completedAny);

                ApplyMissingRewards();
            }
            finally
            {
                evaluating = false;
            }
        }

        public void ResetForDebug()
        {
            CompanyExaminationDef activeExamination = ActiveExamination;
            if (activeExamination != null)
            {
                CancelExamination(activeExamination, "debug reset");
            }
            completedNodes.Clear();
            appliedRewards.Clear();
            sentCompletionLetters.Clear();
            openDepartments.Clear();
            statistics.Clear();
            nodeRuntime.Clear();
            examinations.Clear();
            activeExaminationCache = null;
            activeDirective = null;
            nextDirectiveTick = 0;
            prioritizedDepartment = null;
            originBranchSpawned = false;
            originBranchScheduledTick = 0;
            nextOriginRescanTick = 0;
            activeOriginBranchSite = null;
            deepBranchSpawned = false;
            nextDeepBranchScanTick = 0;
            activeDeepBranchSite = null;
            sunkenVaultSpawned = false;
            nextSunkenVaultScanTick = 0;
            activeSunkenVaultSite = null;
            abyssalOriginSpawned = false;
            nextAbyssalOriginScanTick = 0;
            activeAbyssalOriginSite = null;
            LCAnomalyCore.GameComponent.GameComponent_LC.Instance?.ClearSuppressionRuntimeEffects();
            InitializeRuntime(false);
        }

        public string DiagnosticSummary()
        {
            return "phase=" + CurrentPhase
                + ", completed=" + completedNodes.Count
                + ", available=" + OrderedNodes().Count(IsAvailable)
                + ", works=" + GetStatistic(StatisticValidWorks)
                + ", peBox=" + GetStatistic(StatisticPeBoxProduced)
                + ", directive=" + (ActiveDirective == null ? "none" : ActiveDirective.defName);
        }

        private void InitializeRuntime(bool notifyLoadedExamination)
        {
            EnsureCollections();
            MigrateIfNeeded();
            activeExaminationCache = null;
            ManagedResearchUtility.StopManagedCurrentProject();
            ActivateAvailableNodes();
            ApplyMissingRewards();
            if (!completedNodes.Contains(NodeCompanyCharter)
                && !originBranchSpawned
                && originBranchScheduledTick <= 0
                && Find.TickManager != null)
            {
                originBranchScheduledTick = Find.TickManager.TicksGame + 120000;
            }
            nextEvaluationTick = Find.TickManager == null ? 0 : Find.TickManager.TicksGame + 60;
            if (nextDirectiveTick <= 0 && Find.TickManager != null)
            {
                nextDirectiveTick = Find.TickManager.TicksGame + 2500;
            }
            if (notifyLoadedExamination)
            {
                NotifyActiveExaminationLoaded();
            }
        }

        private void EnsureCollections()
        {
            completedNodes = completedNodes ?? new HashSet<string>();
            appliedRewards = appliedRewards ?? new HashSet<string>();
            sentCompletionLetters = sentCompletionLetters ?? new HashSet<string>();
            openDepartments = openDepartments ?? new HashSet<string>();
            statistics = statistics ?? new Dictionary<string, long>();
            nodeRuntime = nodeRuntime ?? new Dictionary<string, DevelopmentNodeRuntime>();
            examinations = examinations ?? new Dictionary<string, ExaminationRuntime>();
        }

        private void MigrateIfNeeded()
        {
            if (dataVersion < 1)
            {
                dataVersion = 1;
            }
            if (dataVersion < 2)
            {
                examinations = examinations ?? new Dictionary<string, ExaminationRuntime>();
                if (nextDirectiveTick < 0)
                {
                    nextDirectiveTick = 0;
                }
                dataVersion = 2;
            }
            if (dataVersion < 3)
            {
                foreach (ExaminationRuntime runtime in examinations.Values.Where(runtime => runtime != null))
                {
                    runtime.EnsureCollections();
                }
                dataVersion = 3;
            }
            if (dataVersion < 4)
            {
                if (completedNodes.Contains(NodeCompanyCharter))
                {
                    completedNodes.Add(NodeOriginContainment);
                    completedNodes.Add(NodeOriginCogito);
                    originBranchSpawned = true;
                }
                dataVersion = 4;
            }
            dataVersion = CurrentDataVersion;
        }

        public bool CanRescanOriginBranch(out string reason)
        {
            if (completedNodes.Contains(NodeOriginContainment) && completedNodes.Contains(NodeOriginCogito))
            {
                reason = "LCStory_OriginBranchArchivesComplete".Translate();
                return false;
            }

            if (ActiveOriginBranchSite != null)
            {
                reason = null;
                return true;
            }

            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            if (now < nextOriginRescanTick)
            {
                int hours = Math.Max(1, (nextOriginRescanTick - now) / 2500);
                reason = "LCStory_OriginBranchRescanCooldown".Translate(hours);
                return false;
            }

            if ((Find.AnyPlayerHomeMap ?? Find.CurrentMap) == null)
            {
                reason = "LCStory_OriginBranchNoHomeMap".Translate();
                return false;
            }

            reason = null;
            return StorySitePartDefOf.LCStory_AbandonedBranchEntry != null;
        }

        public bool TrySpawnAbandonedBranchSite(bool manual)
        {
            if (ActiveOriginBranchSite != null)
            {
                if (manual)
                {
                    CameraJumper.TryJumpAndSelect(ActiveOriginBranchSite);
                }
                return true;
            }

            Site site = SpawnBranchSiteCore(
                StorySitePartDefOf.LCStory_AbandonedBranchEntry,
                3,
                6,
                2,
                14,
                LetterDefOf.NeutralEvent,
                "LCStory_LetterOriginBranchDiscoveredTitle",
                "LCStory_LetterOriginBranchDiscoveredText",
                manual);
            if (site == null)
            {
                return false;
            }

            activeOriginBranchSite = site;
            originBranchSpawned = true;
            nextOriginRescanTick = (Find.TickManager?.TicksGame ?? 0) + 15000;
            return true;
        }

        public bool CanScanDeepBranchRuin(out string reason)
        {
            return CanScanBranchSite(
                IsDeepBranchExpeditionUnlocked,
                IsDeepBranchExpeditionCompleted,
                ActiveDeepBranchSite,
                nextDeepBranchScanTick,
                "LCStory_DeepBranchLocked",
                "LCStory_DeepBranchComplete",
                StorySitePartDefOf.LCStory_DeepBranchRuin,
                out reason);
        }

        public bool TrySpawnDeepBranchRuinSite(bool manual)
        {
            return TrySpawnTieredBranchSite(
                ref activeDeepBranchSite,
                ref deepBranchSpawned,
                ref nextDeepBranchScanTick,
                ActiveDeepBranchSite,
                StorySitePartDefOf.LCStory_DeepBranchRuin,
                4,
                8,
                3,
                16,
                LetterDefOf.ThreatSmall,
                "LCStory_LetterDeepBranchDiscoveredTitle",
                "LCStory_LetterDeepBranchDiscoveredText",
                manual);
        }

        public bool CanScanSunkenVaultBranch(out string reason)
        {
            return CanScanBranchSite(
                IsSunkenVaultExpeditionUnlocked,
                IsSunkenVaultExpeditionCompleted,
                ActiveSunkenVaultSite,
                nextSunkenVaultScanTick,
                "LCStory_SunkenVaultLocked",
                "LCStory_SunkenVaultComplete",
                StorySitePartDefOf.LCStory_SunkenVaultBranch,
                out reason);
        }

        public bool TrySpawnSunkenVaultBranchSite(bool manual)
        {
            return TrySpawnTieredBranchSite(
                ref activeSunkenVaultSite,
                ref sunkenVaultSpawned,
                ref nextSunkenVaultScanTick,
                ActiveSunkenVaultSite,
                StorySitePartDefOf.LCStory_SunkenVaultBranch,
                5,
                10,
                3,
                18,
                LetterDefOf.ThreatBig,
                "LCStory_LetterSunkenVaultDiscoveredTitle",
                "LCStory_LetterSunkenVaultDiscoveredText",
                manual);
        }

        public bool CanScanAbyssalOriginBranch(out string reason)
        {
            return CanScanBranchSite(
                IsAbyssalOriginExpeditionUnlocked,
                IsAbyssalOriginExpeditionCompleted,
                ActiveAbyssalOriginSite,
                nextAbyssalOriginScanTick,
                "LCStory_AbyssalOriginLocked",
                "LCStory_AbyssalOriginComplete",
                StorySitePartDefOf.LCStory_AbyssalOriginBranch,
                out reason);
        }

        public bool TrySpawnAbyssalOriginBranchSite(bool manual)
        {
            return TrySpawnTieredBranchSite(
                ref activeAbyssalOriginSite,
                ref abyssalOriginSpawned,
                ref nextAbyssalOriginScanTick,
                ActiveAbyssalOriginSite,
                StorySitePartDefOf.LCStory_AbyssalOriginBranch,
                6,
                12,
                4,
                20,
                LetterDefOf.ThreatBig,
                "LCStory_LetterAbyssalOriginDiscoveredTitle",
                "LCStory_LetterAbyssalOriginDiscoveredText",
                manual);
        }

        private static bool CanScanBranchSite(
            bool unlocked,
            bool completed,
            Site activeSite,
            int nextScanTick,
            string lockedKey,
            string completeKey,
            SitePartDef sitePart,
            out string reason)
        {
            if (!unlocked)
            {
                reason = lockedKey.Translate();
                return false;
            }

            if (completed)
            {
                reason = completeKey.Translate();
                return false;
            }

            if (activeSite != null)
            {
                reason = null;
                return true;
            }

            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            if (now < nextScanTick)
            {
                int hours = Math.Max(1, (nextScanTick - now) / 2500);
                reason = "LCStory_OriginBranchRescanCooldown".Translate(hours);
                return false;
            }

            if ((Find.AnyPlayerHomeMap ?? Find.CurrentMap) == null)
            {
                reason = "LCStory_OriginBranchNoHomeMap".Translate();
                return false;
            }

            reason = null;
            return sitePart != null;
        }

        private static bool TrySpawnTieredBranchSite(
            ref Site siteField,
            ref bool spawnedFlag,
            ref int nextScanTick,
            Site currentActiveSite,
            SitePartDef sitePart,
            int minDistPrimary,
            int maxDistPrimary,
            int minDistFallback,
            int maxDistFallback,
            LetterDef letterDef,
            string titleKey,
            string textKey,
            bool manual)
        {
            if (currentActiveSite != null)
            {
                if (manual)
                {
                    CameraJumper.TryJumpAndSelect(currentActiveSite);
                }
                return true;
            }

            Site site = SpawnBranchSiteCore(
                sitePart,
                minDistPrimary,
                maxDistPrimary,
                minDistFallback,
                maxDistFallback,
                letterDef,
                titleKey,
                textKey,
                manual);
            if (site == null)
            {
                return false;
            }

            siteField = site;
            spawnedFlag = true;
            nextScanTick = (Find.TickManager?.TicksGame ?? 0) + 15000;
            return true;
        }

        private static Site SpawnBranchSiteCore(
            SitePartDef sitePart,
            int minDistPrimary,
            int maxDistPrimary,
            int minDistFallback,
            int maxDistFallback,
            LetterDef letterDef,
            string titleKey,
            string textKey,
            bool manual)
        {
            if (sitePart == null)
            {
                return null;
            }

            Map homeMap = Find.AnyPlayerHomeMap ?? Find.CurrentMap;
            if (homeMap == null || !homeMap.Tile.Valid)
            {
                return null;
            }

            if (!TileFinder.TryFindNewSiteTile(out PlanetTile tile, homeMap.Tile, minDistPrimary, maxDistPrimary)
                && !TileFinder.TryFindNewSiteTile(out tile, homeMap.Tile, minDistFallback, maxDistFallback))
            {
                return null;
            }

            Site site = SiteMaker.MakeSite(sitePart, tile, null, ifHostileThenMustRemainHostile: false);
            if (site == null)
            {
                return null;
            }

            Find.WorldObjects.Add(site);
            Find.LetterStack.ReceiveLetter(
                titleKey.Translate(),
                textKey.Translate(),
                letterDef,
                site);

            if (manual)
            {
                CameraJumper.TryJumpAndSelect(site);
            }

            return site;
        }

        private void EvaluateOriginBranchTrigger()
        {
            if (Find.AnyPlayerHomeMap != null
                && !originBranchSpawned
                && !completedNodes.Contains(NodeCompanyCharter)
                && !(completedNodes.Contains(NodeOriginContainment) && completedNodes.Contains(NodeOriginCogito))
                && originBranchScheduledTick > 0
                && Find.TickManager != null
                && Find.TickManager.TicksGame >= originBranchScheduledTick)
            {
                if (!TrySpawnAbandonedBranchSite(manual: false))
                {
                    originBranchScheduledTick = Find.TickManager.TicksGame + 15000;
                }
            }

            if (Find.AnyPlayerHomeMap != null
                && IsDeepBranchExpeditionUnlocked
                && !IsDeepBranchExpeditionCompleted
                && !deepBranchSpawned
                && ActiveDeepBranchSite == null)
            {
                TrySpawnDeepBranchRuinSite(manual: false);
            }

            if (Find.AnyPlayerHomeMap != null
                && IsSunkenVaultExpeditionUnlocked
                && !IsSunkenVaultExpeditionCompleted
                && !sunkenVaultSpawned
                && ActiveSunkenVaultSite == null)
            {
                TrySpawnSunkenVaultBranchSite(manual: false);
            }

            if (Find.AnyPlayerHomeMap != null
                && IsAbyssalOriginExpeditionUnlocked
                && !IsAbyssalOriginExpeditionCompleted
                && !abyssalOriginSpawned
                && ActiveAbyssalOriginSite == null)
            {
                TrySpawnAbyssalOriginBranchSite(manual: false);
            }
        }

        private IEnumerable<CompanyDevelopmentDef> OrderedNodes()
        {
            return DefDatabase<CompanyDevelopmentDef>.AllDefsListForReading
                .OrderBy(def => def.phase)
                .ThenBy(def => def.displayOrder)
                .ThenBy(def => def.defName);
        }

        private void ActivateAvailableNodes()
        {
            foreach (CompanyDevelopmentDef node in OrderedNodes())
            {
                if (IsAvailable(node) && !nodeRuntime.ContainsKey(node.defName))
                {
                    EnsureNodeRuntime(node);
                }
            }
        }

        private DevelopmentNodeRuntime EnsureNodeRuntime(CompanyDevelopmentDef node)
        {
            DevelopmentNodeRuntime runtime;
            if (nodeRuntime.TryGetValue(node.defName, out runtime) && runtime != null)
            {
                return runtime;
            }

            runtime = new DevelopmentNodeRuntime
            {
                activationTick = Find.TickManager == null ? 0 : Find.TickManager.TicksGame,
                statisticBaselines = new Dictionary<string, long>(statistics)
            };
            nodeRuntime[node.defName] = runtime;
            return runtime;
        }

        private void ApplyRewards(CompanyDevelopmentDef node)
        {
            if (node.rewards == null)
            {
                return;
            }
            for (int i = 0; i < node.rewards.Count; i++)
            {
                string rewardId = node.defName + ":" + i;
                if (appliedRewards.Contains(rewardId))
                {
                    continue;
                }
                try
                {
                    if (node.rewards[i] != null && node.rewards[i].TryApply(this, node))
                    {
                        appliedRewards.Add(rewardId);
                    }
                    else
                    {
                        Log.Error("[LC Anomaly Story] Failed to apply reward " + rewardId + "; it will be retried.");
                    }
                }
                catch (Exception exception)
                {
                    Log.Error("[LC Anomaly Story] Reward " + rewardId + " threw an exception and will be retried: " + exception);
                }
            }
        }

        private void TickActiveExamination()
        {
            CompanyExaminationDef examination = ActiveExamination;
            if (examination == null || Find.TickManager == null)
            {
                return;
            }

            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            ExaminationRuntime runtime = GetExaminationRuntime(examination);
            if (runtime.nextWorkerTick > now)
            {
                return;
            }
            runtime.nextWorkerTick = now + Math.Max(1, examination.workerTickInterval);

            ExaminationContext context = GetExaminationContext(examination);
            try
            {
                examination.Worker.Tick(context);
                if (!context.IsActive)
                {
                    return;
                }
                ExaminationOutcome outcome = examination.Worker.Evaluate(context);
                if (outcome == ExaminationOutcome.Passed)
                {
                    PassExamination(examination);
                }
                else if (outcome == ExaminationOutcome.Failed)
                {
                    FailExamination(examination);
                }
            }
            catch (Exception exception)
            {
                Log.Error("[LC Anomaly Story] Examination worker tick failed for " + examination.defName + ": " + exception);
                FailExamination(examination, "LCStory_ExamWorkerFailure".Translate());
            }
        }

        private bool IsActiveExamination(CompanyExaminationDef examination)
        {
            return examination != null && GetExaminationRuntime(examination).status == ExaminationStatus.Active;
        }

        private void NotifyActiveExaminationLoaded()
        {
            CompanyExaminationDef examination = ActiveExamination;
            if (examination == null)
            {
                return;
            }
            ExaminationRuntime runtime = GetExaminationRuntime(examination);
            runtime.nextWorkerTick = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            ExaminationContext context = GetExaminationContext(examination);
            TryInvokeLifecycle(examination, "OnLoaded", () => examination.Worker.OnLoaded(context));
        }

        private void TryNotifyCancelled(CompanyExaminationDef examination, ExaminationContext context)
        {
            TryInvokeLifecycle(examination, "OnCancelled", () => examination.Worker.OnCancelled(context));
        }

        private static void TryInvokeLifecycle(CompanyExaminationDef examination, string lifecycle, Action action)
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                Log.Error("[LC Anomaly Story] Examination worker " + lifecycle + " failed for " + examination.defName + ": " + exception);
            }
        }

        private static TaggedString WithOutcomeReason(TaggedString baseText, string reason)
        {
            return reason.NullOrEmpty() ? baseText : baseText + "\n\n" + reason;
        }

        private void EvaluateDirective()
        {
            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            CompanyDirectiveDef directive = ActiveDirective;
            if (activeDirective != null && directive == null)
            {
                Log.Warning("[LC Anomaly Story] Active directive Def is missing: " + activeDirective.defName);
                activeDirective = null;
                nextDirectiveTick = now + 2500;
                return;
            }

            if (directive != null)
            {
                if (directive.objectives.All(objective => objective.IsSatisfied(this, activeDirective)))
                {
                    RecordStatistic("directivesCompleted", 1L);
                    if (directive.department != null && directive.departmentExperience > 0)
                    {
                        RecordStatistic("departmentExperience." + directive.department.defName, directive.departmentExperience);
                    }
                    Messages.Message("LCStory_DirectiveCompleted".Translate(directive.LabelCap), MessageTypeDefOf.TaskCompletion, false);
                    activeDirective = null;
                    nextDirectiveTick = now + directive.cooldownTicks;
                }
                else if (now >= activeDirective.deadlineTick)
                {
                    Messages.Message("LCStory_DirectiveFailed".Translate(directive.LabelCap), MessageTypeDefOf.NegativeEvent, false);
                    activeDirective = null;
                    nextDirectiveTick = now + directive.cooldownTicks;
                }
                return;
            }

            if (CurrentPhase < 1 || now < nextDirectiveTick)
            {
                return;
            }

            List<CompanyDirectiveDef> candidates = DefDatabase<CompanyDirectiveDef>.AllDefsListForReading
                .Where(def => def.minimumPhase <= CurrentPhase && (def.department == null || IsDepartmentOpen(def.department)))
                .ToList();
            if (candidates.Count == 0)
            {
                nextDirectiveTick = now + 2500;
                return;
            }

            CompanyDirectiveDef selected = candidates.RandomElementByWeight(def => def.selectionWeight);
            activeDirective = new DirectiveRuntime
            {
                defName = selected.defName,
                startTick = now,
                deadlineTick = now + selected.durationTicks,
                statisticBaselines = new Dictionary<string, long>(statistics)
            };
            Messages.Message("LCStory_DirectiveReceived".Translate(selected.LabelCap), MessageTypeDefOf.NeutralEvent, false);
        }

        private void ApplyMissingRewards()
        {
            foreach (CompanyDevelopmentDef node in OrderedNodes().Where(IsCompleted))
            {
                ApplyRewards(node);
            }
        }

        private void SendCompletionLetter(CompanyDevelopmentDef node)
        {
            if (sentCompletionLetters.Contains(node.defName))
            {
                return;
            }
            sentCompletionLetters.Add(node.defName);

            TaggedString title = node.completionLetterLabel.NullOrEmpty()
                ? "LCStory_NodeCompletedTitle".Translate(node.LabelCap)
                : node.completionLetterLabel.Translate();
            TaggedString text = node.completionLetterText.NullOrEmpty()
                ? "LCStory_NodeCompletedText".Translate(node.LabelCap)
                : node.completionLetterText.Translate();
            Find.LetterStack.ReceiveLetter(title, text, node.completionLetterDef ?? LetterDefOf.PositiveEvent);
        }
    }
}
