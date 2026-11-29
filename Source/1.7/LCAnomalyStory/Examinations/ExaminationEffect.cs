using System.Collections.Generic;
using LCAnomalyCore.GameComponent;
using RimWorld;
using UnityEngine;
using Verse;

namespace LCAnomalyStory.Examinations
{
    public abstract class ExaminationEffect
    {
        public virtual IEnumerable<string> ConfigErrors()
        {
            yield break;
        }

        public virtual bool CanStart(ExaminationContext context, out string rejectionReason)
        {
            rejectionReason = null;
            return true;
        }

        public virtual void OnStarted(ExaminationContext context)
        {
        }

        public virtual void OnLoaded(ExaminationContext context)
        {
        }

        public virtual void Tick(ExaminationContext context)
        {
        }

        public virtual void OnPassed(ExaminationContext context)
        {
        }

        public virtual void OnFailed(ExaminationContext context)
        {
        }

        public virtual void OnCancelled(ExaminationContext context)
        {
        }

        public virtual void ModifyStudySuccessRate(ExaminationContext context, ref float value)
        {
        }
    }
}
