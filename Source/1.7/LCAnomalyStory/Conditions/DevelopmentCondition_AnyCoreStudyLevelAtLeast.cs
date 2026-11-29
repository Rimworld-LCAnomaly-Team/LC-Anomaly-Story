using System.Collections.Generic;
using System.Linq;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using Verse;
using CoreComponents = LCAnomalyCore.Util.Components;

namespace LCAnomalyStory.Conditions
{
    public class DevelopmentCondition_AnyCoreStudyLevelAtLeast : DevelopmentCondition
    {
        public int level = 1;

        public override bool IsSatisfied(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return CurrentLevel() >= level;
        }

        public override string ProgressText(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return Label("LCStory_Condition_StudyLevel") + ": " + CurrentLevel() + " / " + level;
        }

        public override IEnumerable<string> ConfigErrors()
        {
            if (level < 1)
            {
                yield return "level must be at least 1";
            }
        }

        private static int CurrentLevel()
        {
            return CoreComponents.LC == null || CoreComponents.LC.AnomalyStatusSavedDict.Count == 0
                ? 0
                : CoreComponents.LC.AnomalyStatusSavedDict.Values.Max(saved => saved.StudyProgress);
        }
    }
}
