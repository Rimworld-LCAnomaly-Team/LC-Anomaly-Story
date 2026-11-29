using System.Collections.Generic;
using LCAnomalyCore.GameComponent;
using RimWorld;
using UnityEngine;
using Verse;

namespace LCAnomalyStory.Examinations
{
    public sealed class ExaminationEffect_WorkSuccessPenalty : ExaminationEffect
    {
        public float amount;

        public override IEnumerable<string> ConfigErrors()
        {
            if (amount <= 0f || amount > 1f)
            {
                yield return "amount must be greater than 0 and no greater than 1";
            }
        }

        public override void ModifyStudySuccessRate(ExaminationContext context, ref float value)
        {
            value = Mathf.Clamp01(value - amount);
        }
    }
}
