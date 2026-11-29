using System.Collections.Generic;
using System.Linq;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using Verse;
using CoreComponents = LCAnomalyCore.Util.Components;

namespace LCAnomalyStory.Conditions
{
    public class DevelopmentCondition_ExaminationPassed : DevelopmentCondition
    {
        public CompanyExaminationDef examination;

        public override bool IsSatisfied(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return examination != null && component.IsExaminationPassed(examination);
        }

        public override string ProgressText(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            string state = examination == null
                ? "LCStory_ExamState_Unavailable".Translate()
                : component.GetExaminationStateLabel(examination);
            return Label("LCStory_Condition_Examination") + ": " + state;
        }

        public override IEnumerable<string> ConfigErrors()
        {
            if (examination == null)
            {
                yield return "examination is required";
            }
        }
    }
}
