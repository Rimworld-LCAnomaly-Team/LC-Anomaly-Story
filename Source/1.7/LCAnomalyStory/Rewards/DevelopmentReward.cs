using System.Collections.Generic;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using RimWorld;
using Verse;

namespace LCAnomalyStory.Rewards
{
    public abstract class DevelopmentReward
    {
        public string labelKey;

        public virtual IEnumerable<string> ConfigErrors()
        {
            yield break;
        }

        public abstract bool TryApply(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node);

        public virtual string Description
        {
            get { return (labelKey.NullOrEmpty() ? "LCStory_Reward_Generic" : labelKey).Translate(); }
        }
    }
}
