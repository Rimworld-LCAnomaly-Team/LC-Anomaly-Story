using System.Collections.Generic;
using System.Linq;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using Verse;
using CoreComponents = LCAnomalyCore.Util.Components;

namespace LCAnomalyStory.Conditions
{
    public class DevelopmentCondition_ThingCountAtLeast : DevelopmentCondition
    {
        public ThingDef thingDef;
        public int count = 1;

        public override bool IsSatisfied(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return CurrentCount() >= count;
        }

        public override string ProgressText(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return Label("LCStory_Condition_ThingCount") + ": " + CurrentCount() + " / " + count;
        }

        public override IEnumerable<string> ConfigErrors()
        {
            if (thingDef == null)
            {
                yield return "thingDef is required";
            }
            if (count < 1)
            {
                yield return "count must be at least 1";
            }
        }

        private int CurrentCount()
        {
            if (thingDef == null || Find.Maps == null)
            {
                return 0;
            }
            return Find.Maps.Sum(map => map.listerThings.ThingsOfDef(thingDef).Count(thing => !thing.Destroyed));
        }
    }
}
