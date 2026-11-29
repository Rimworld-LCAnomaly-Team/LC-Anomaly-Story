using System.Collections.Generic;
using LCAnomalyCore.GameComponent;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using Verse;

namespace LCAnomalyStory.Conditions
{
    /// <summary>
    /// 要求殖民地至少完成指定数量的部门核心抑制考核。
    /// </summary>
    public class DevelopmentCondition_CoreSuppressionsAtLeast : DevelopmentCondition
    {
        public int count = 1;

        public override bool IsSatisfied(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return CurrentCount() >= count;
        }

        public override string ProgressText(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return Label("LCStory_Condition_CoreSuppressions") + ": " + CurrentCount() + " / " + count;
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
            return GameComponent_LC.Instance?.CompletedCoreSuppressionCount ?? 0;
        }
    }
}
