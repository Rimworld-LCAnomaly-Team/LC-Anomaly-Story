using System.Collections.Generic;
using LCAnomalyStory.Components;
using Verse;

namespace LCAnomalyStory.Defs
{
    public abstract class DirectiveObjective
    {
        public string labelKey;

        public abstract bool IsSatisfied(GameComponent_CompanyDevelopment component, DirectiveRuntime runtime);

        public abstract string ProgressText(GameComponent_CompanyDevelopment component, DirectiveRuntime runtime);

        public virtual IEnumerable<string> ConfigErrors()
        {
            yield break;
        }

        protected string Label
        {
            get { return (labelKey.NullOrEmpty() ? "LCStory_DirectiveObjective" : labelKey).Translate(); }
        }
    }
}
