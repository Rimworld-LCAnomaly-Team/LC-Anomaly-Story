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
    public sealed class DevelopmentNodeRuntime : IExposable
    {
        public int activationTick = -1;
        public Dictionary<string, long> statisticBaselines = new Dictionary<string, long>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref activationTick, "activationTick", -1);
            Scribe_Collections.Look(ref statisticBaselines, "statisticBaselines", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && statisticBaselines == null)
            {
                statisticBaselines = new Dictionary<string, long>();
            }
        }
    }
}
