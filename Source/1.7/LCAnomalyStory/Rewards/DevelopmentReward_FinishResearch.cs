using System.Collections.Generic;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using RimWorld;
using Verse;

namespace LCAnomalyStory.Rewards
{
    public class DevelopmentReward_FinishResearch : DevelopmentReward
    {
        public ResearchProjectDef project;

        public override bool TryApply(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            if (project == null || Find.ResearchManager == null)
            {
                return false;
            }
            if (!project.IsFinished)
            {
                Find.ResearchManager.FinishProject(project, false, null, false);
            }
            return project.IsFinished;
        }

        public override string Description
        {
            get { return project == null ? base.Description : "LCStory_Reward_Research".Translate(project.LabelCap); }
        }

        public override IEnumerable<string> ConfigErrors()
        {
            if (project == null)
            {
                yield return "project is required";
            }
        }
    }
}
