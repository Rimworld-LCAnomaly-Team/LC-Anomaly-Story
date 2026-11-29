using System;
using System.Collections.Generic;
using System.Linq;
using LCAnomalyStory.Compatibility;
using LCAnomalyStory.Defs;
using LCAnomalyStory.Examinations;
using RimWorld;
using Verse;

namespace LCAnomalyStory.Components
{
    public sealed class ExaminationRuntime : IExposable
    {
        public ExaminationStatus status;
        public bool everPassed;
        public int startTick = -1;
        public int deadlineTick = -1;
        public int retryAvailableTick = -1;
        public int nextWorkerTick = -1;
        public int attempts;
        public string lastOutcomeReason;
        public Dictionary<string, long> statisticBaselines = new Dictionary<string, long>();
        public Dictionary<string, long> longState = new Dictionary<string, long>();
        public Dictionary<string, float> floatState = new Dictionary<string, float>();
        public Dictionary<string, string> stringState = new Dictionary<string, string>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref status, "status", ExaminationStatus.Inactive);
            Scribe_Values.Look(ref everPassed, "everPassed", false);
            Scribe_Values.Look(ref startTick, "startTick", -1);
            Scribe_Values.Look(ref deadlineTick, "deadlineTick", -1);
            Scribe_Values.Look(ref retryAvailableTick, "retryAvailableTick", -1);
            Scribe_Values.Look(ref nextWorkerTick, "nextWorkerTick", -1);
            Scribe_Values.Look(ref attempts, "attempts", 0);
            Scribe_Values.Look(ref lastOutcomeReason, "lastOutcomeReason");
            Scribe_Collections.Look(ref statisticBaselines, "statisticBaselines", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref longState, "longState", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref floatState, "floatState", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref stringState, "stringState", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (status == ExaminationStatus.Passed)
                {
                    everPassed = true;
                }
                EnsureCollections();
            }
        }

        public void ResetAttemptState()
        {
            longState.Clear();
            floatState.Clear();
            stringState.Clear();
            lastOutcomeReason = null;
        }

        public void EnsureCollections()
        {
            statisticBaselines = statisticBaselines ?? new Dictionary<string, long>();
            longState = longState ?? new Dictionary<string, long>();
            floatState = floatState ?? new Dictionary<string, float>();
            stringState = stringState ?? new Dictionary<string, string>();
        }
    }
}
