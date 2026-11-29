using System.Collections.Generic;
using System.Linq;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using Verse;
using CoreComponents = LCAnomalyCore.Util.Components;

namespace LCAnomalyStory.Conditions
{
    public class DevelopmentCondition_CoreAnomalyCountAtLeast : DevelopmentCondition
    {
        public int count = 1;

        public override bool IsSatisfied(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return CurrentCount() >= count;
        }

        public override string ProgressText(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return Label("LCStory_Condition_AnomalyCount") + ": " + CurrentCount() + " / " + count;
        }

        public override IEnumerable<string> ConfigErrors()
        {
            if (count < 1)
            {
                yield return "count must be at least 1";
            }
        }

        private static int CurrentCount()
        {
            return CoreComponents.LC == null ? 0 : CoreComponents.LC.AnomalyStatusSavedDict.Keys.Count(def => def != null);
        }
    }
}
