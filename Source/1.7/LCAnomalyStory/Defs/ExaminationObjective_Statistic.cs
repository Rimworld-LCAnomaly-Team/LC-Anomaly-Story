using System;
using System.Collections.Generic;
using LCAnomalyStory.Components;
using LCAnomalyStory.Examinations;
using Verse;

namespace LCAnomalyStory.Defs
{
    public class ExaminationObjective_Statistic : ExaminationObjective
    {
        public string statistic;
        public long target;

        public override bool IsSatisfied(GameComponent_CompanyDevelopment component, ExaminationRuntime runtime)
        {
            return Current(component, runtime) >= target;
        }

        public override string ProgressText(GameComponent_CompanyDevelopment component, ExaminationRuntime runtime)
        {
            return Label + ": " + Current(component, runtime) + " / " + target;
        }

        public override IEnumerable<string> ConfigErrors()
        {
            if (statistic.NullOrEmpty())
            {
                yield return "statistic is required";
            }
            if (target < 1)
            {
                yield return "target must be at least 1";
            }
        }

        private long Current(GameComponent_CompanyDevelopment component, ExaminationRuntime runtime)
        {
            long baseline;
            runtime.statisticBaselines.TryGetValue(statistic, out baseline);
            return Math.Max(0L, component.GetStatistic(statistic) - baseline);
        }
    }
}
