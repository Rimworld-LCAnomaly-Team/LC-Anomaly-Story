using System.Collections.Generic;
using System.Linq;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using Verse;
using CoreComponents = LCAnomalyCore.Util.Components;

namespace LCAnomalyStory.Conditions
{
    public abstract class DevelopmentCondition
    {
        public string labelKey;

        public virtual IEnumerable<string> ConfigErrors()
        {
            yield break;
        }

        public abstract bool IsSatisfied(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node);

        public abstract string ProgressText(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node);

        protected string Label(string fallbackKey)
        {
            return (labelKey.NullOrEmpty() ? fallbackKey : labelKey).Translate();
        }
    }
}
