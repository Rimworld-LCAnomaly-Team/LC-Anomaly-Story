using System.Collections.Generic;
using LCAnomalyCore.GameComponent;
using RimWorld;
using UnityEngine;
using Verse;

namespace LCAnomalyStory.Examinations
{
    /// <summary>考核期间为全设施殖民者施加临时压制 Hediff（如培训部核心抑制）。</summary>
    public sealed class ExaminationEffect_ColonistHediff : ExaminationEffect
    {
        public HediffDef hediff;

        public override IEnumerable<string> ConfigErrors()
        {
            if (hediff == null)
            {
                yield return "hediff is required";
            }
        }

        public override void OnStarted(ExaminationContext context) => ApplyToAllColonists();
        public override void OnLoaded(ExaminationContext context) => ApplyToAllColonists();
        public override void Tick(ExaminationContext context) => ApplyToAllColonists();
        public override void OnPassed(ExaminationContext context) => RemoveFromAllColonists();
        public override void OnFailed(ExaminationContext context) => RemoveFromAllColonists();
        public override void OnCancelled(ExaminationContext context) => RemoveFromAllColonists();

        private void ApplyToAllColonists()
        {
            if (hediff == null || Find.Maps == null) return;
            foreach (Map map in Find.Maps)
            {
                foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
                {
                    if (pawn.health?.hediffSet?.GetFirstHediffOfDef(hediff) == null)
                    {
                        pawn.health?.AddHediff(hediff);
                    }
                }
            }
        }

        private void RemoveFromAllColonists()
        {
            if (hediff == null || Find.Maps == null) return;
            foreach (Map map in Find.Maps)
            {
                foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
                {
                    Hediff existing = pawn.health?.hediffSet?.GetFirstHediffOfDef(hediff);
                    if (existing != null)
                    {
                        pawn.health.RemoveHediff(existing);
                    }
                }
            }
        }
    }
}
