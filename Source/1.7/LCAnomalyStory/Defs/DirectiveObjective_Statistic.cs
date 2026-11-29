using System.Collections.Generic;
using LCAnomalyStory.Components;
using Verse;

namespace LCAnomalyStory.Defs
{
    public class DirectiveObjective_Statistic : DirectiveObjective
    {
        public string statistic;
        public long target;

        public override bool IsSatisfied(GameComponent_CompanyDevelopment component, DirectiveRuntime runtime)
        {
            return Current(component, runtime) >= target;
        }

        public override string ProgressText(GameComponent_CompanyDevelopment component, DirectiveRuntime runtime)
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

        private long Current(GameComponent_CompanyDevelopment component, DirectiveRuntime runtime)
        {
            long baseline;
            runtime.statisticBaselines.TryGetValue(statistic, out baseline);
            return System.Math.Max(0L, component.GetStatistic(statistic) - baseline);
        }
    }
}
