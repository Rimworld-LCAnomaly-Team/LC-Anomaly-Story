using System;
using System.Collections.Generic;
using LCAnomalyStory.Components;
using LCAnomalyStory.Examinations;
using Verse;

namespace LCAnomalyStory.Defs
{
    public abstract class ExaminationObjective
    {
        public string labelKey;

        public abstract bool IsSatisfied(GameComponent_CompanyDevelopment component, ExaminationRuntime runtime);

        public abstract string ProgressText(GameComponent_CompanyDevelopment component, ExaminationRuntime runtime);

        public virtual IEnumerable<string> ConfigErrors()
        {
            yield break;
        }

        protected string Label
        {
            get { return (labelKey.NullOrEmpty() ? "LCStory_ExamObjective" : labelKey).Translate(); }
        }
    }
}
