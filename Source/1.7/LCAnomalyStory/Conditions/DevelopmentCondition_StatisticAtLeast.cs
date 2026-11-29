using System.Collections.Generic;
using System.Linq;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using Verse;
using CoreComponents = LCAnomalyCore.Util.Components;

namespace LCAnomalyStory.Conditions
{
    public class DevelopmentCondition_StatisticAtLeast : DevelopmentCondition
    {
        public string statistic;
        public long target;
        public bool sinceNodeActivation = true;

        public override bool IsSatisfied(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return Current(component, node) >= target;
        }

        public override string ProgressText(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return Label("LCStory_Condition_Statistic") + ": " + Current(component, node) + " / " + target;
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

        private long Current(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            long value = component.GetStatistic(statistic);
            if (sinceNodeActivation)
            {
                value -= component.GetActivationBaseline(node, statistic);
            }
            return System.Math.Max(0L, value);
        }
    }
}
