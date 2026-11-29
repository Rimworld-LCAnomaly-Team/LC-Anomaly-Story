using System.Collections.Generic;
using LCAnomalyCore.GameComponent;
using RimWorld;
using UnityEngine;
using Verse;

namespace LCAnomalyStory.Examinations
{
    /// <summary>考核期间周期性施加轻度精神压力脉冲（控制/情报/惩戒/研发核心抑制）。</summary>
    public sealed class ExaminationEffect_MentalStressPulse : ExaminationEffect
    {
        public int intervalTicks = 2500;
        public float severity = 0.04f;

        public override void Tick(ExaminationContext context)
        {
            if (intervalTicks <= 0 || severity <= 0f || Find.Maps == null) return;
            string key = "LCStory.stressPulse.next." + context.Definition.defName;
            long next = context.GetLong(key, -1L);
            if (next < 0)
            {
                context.SetLong(key, context.CurrentTick + intervalTicks);
                return;
            }
            if (context.CurrentTick < next) return;
            context.SetLong(key, context.CurrentTick + intervalTicks);

            HediffDef mentalDef = LCAnomalyCore.Defs.HediffDefOf.LC_MentalDamage;
            if (mentalDef == null) return;

            foreach (Map map in Find.Maps)
            {
                if (!map.IsPlayerHome) continue;
                foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
                {
                    if (pawn.Dead || pawn.Downed) continue;
                    Hediff h = pawn.health?.hediffSet?.GetFirstHediffOfDef(mentalDef) ?? pawn.health?.AddHediff(mentalDef);
                    if (h != null)
                    {
                        h.Severity = Mathf.Min(0.85f, h.Severity + severity);
                    }
                }
            }
        }
    }
}
