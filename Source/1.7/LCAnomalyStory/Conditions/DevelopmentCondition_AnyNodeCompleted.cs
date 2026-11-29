using System.Collections.Generic;
using System.Linq;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using Verse;
using CoreComponents = LCAnomalyCore.Util.Components;

namespace LCAnomalyStory.Conditions
{
    public class DevelopmentCondition_AnyNodeCompleted : DevelopmentCondition
    {
        public List<CompanyDevelopmentDef> nodes = new List<CompanyDevelopmentDef>();

        public override bool IsSatisfied(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return nodes != null && nodes.Any(component.IsCompleted);
        }

        public override string ProgressText(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            int complete = nodes == null ? 0 : nodes.Count(component.IsCompleted);
            return Label("LCStory_Condition_AnyNode") + ": " + complete + " / 1";
        }

        public override IEnumerable<string> ConfigErrors()
        {
            if (nodes == null || nodes.Count == 0)
            {
                yield return "at least one node is required";
            }
        }
    }
}
