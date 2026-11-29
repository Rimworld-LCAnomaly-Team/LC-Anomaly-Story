using System.Collections.Generic;
using System.Linq;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using Verse;
using CoreComponents = LCAnomalyCore.Util.Components;

namespace LCAnomalyStory.Conditions
{
    public class DevelopmentCondition_DepartmentPrioritized : DevelopmentCondition
    {
        public CompanyDepartmentDef department;

        public override bool IsSatisfied(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return department != null && component.IsDepartmentPrioritized(department);
        }

        public override string ProgressText(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return Label("LCStory_Condition_DepartmentPriority") + ": " + (department == null ? "-" : department.LabelCap.ToString());
        }

        public override IEnumerable<string> ConfigErrors()
        {
            if (department == null)
            {
                yield return "department is required";
            }
        }
    }
}
