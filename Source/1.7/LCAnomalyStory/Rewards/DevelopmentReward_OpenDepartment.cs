using System.Collections.Generic;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using RimWorld;
using Verse;

namespace LCAnomalyStory.Rewards
{
    public class DevelopmentReward_OpenDepartment : DevelopmentReward
    {
        public CompanyDepartmentDef department;

        public override bool TryApply(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return component.OpenDepartment(department);
        }

        public override string Description
        {
            get { return "LCStory_Reward_Department".Translate(department == null ? string.Empty : department.LabelCap); }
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
