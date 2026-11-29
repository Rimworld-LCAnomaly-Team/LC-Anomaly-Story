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
    public sealed class DirectiveRuntime : IExposable
    {
        public string defName;
        public int startTick;
        public int deadlineTick;
        public Dictionary<string, long> statisticBaselines = new Dictionary<string, long>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref defName, "defName");
            Scribe_Values.Look(ref startTick, "startTick", 0);
            Scribe_Values.Look(ref deadlineTick, "deadlineTick", 0);
            Scribe_Collections.Look(ref statisticBaselines, "statisticBaselines", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && statisticBaselines == null)
            {
                statisticBaselines = new Dictionary<string, long>();
            }
        }
    }
}
