using System.Collections.Generic;
using RimWorld;
using Verse;

namespace LCAnomalyStory.Sites
{
    /// <summary>
    /// T1–T4 废弃支部可阅读残存日志终端组件：右键读取各阶支部遗留日志，并首次奖励 PE-Box 与智识经验。
    /// </summary>
    public class CompBranchFieldLog : ThingComp
    {
        private int tier = 1;
        private bool hasRead;

        public CompProperties_BranchFieldLog Props => (CompProperties_BranchFieldLog)props;

        public int Tier => tier > 0 ? tier : (Props != null ? Props.defaultTier : 1);

        public void SetTier(int branchTier)
        {
            tier = branchTier < 1 ? 1 : (branchTier > 4 ? 4 : branchTier);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref tier, "tier", 1);
            Scribe_Values.Look(ref hasRead, "hasRead", false);
        }

        public override string CompInspectStringExtra()
        {
            return hasRead
                ? "LCStory_FieldLog_InspectDone".Translate(Tier)
                : "LCStory_FieldLog_InspectReady".Translate(Tier);
        }

        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            foreach (FloatMenuOption opt in base.CompFloatMenuOptions(selPawn))
            {
                yield return opt;
            }

            if (selPawn == null || !selPawn.IsColonistPlayerControlled || selPawn.Dead)
            {
                yield break;
            }

            string label = hasRead
                ? "LCStory_Action_RereadFieldLog".Translate(Tier)
                : "LCStory_Action_ReadFieldLog".Translate(Tier);

            if (!selPawn.CanReach(parent, Verse.AI.PathEndMode.Touch, Danger.Some))
            {
                yield return new FloatMenuOption(label + " (" + "NoPath".Translate() + ")", null);
                yield break;
            }

            yield return FloatMenuUtility.DecoratePrioritizedTask(
                new FloatMenuOption(label, () => ReadLog(selPawn)),
                selPawn,
                parent);
        }

        private void ReadLog(Pawn reader)
        {
            int effectiveTier = Tier;
            string titleKey = "LCStory_FieldLog_T" + effectiveTier + "Title";
            string textKey = "LCStory_FieldLog_T" + effectiveTier + "Text";
            Find.LetterStack.ReceiveLetter(
                titleKey.Translate(),
                textKey.Translate(),
                LetterDefOf.NeutralEvent,
                parent);

            if (!hasRead)
            {
                hasRead = true;
                reader?.skills?.Learn(SkillDefOf.Intellectual, 300f, direct: true);
                ThingDef peDef = DefDatabase<ThingDef>.GetNamedSilentFail("EnkephalinBox");
                if (peDef != null && parent.MapHeld != null && parent.PositionHeld.InBounds(parent.MapHeld))
                {
                    Thing pe = ThingMaker.MakeThing(peDef);
                    pe.stackCount = 5;
                    GenPlace.TryPlaceThing(pe, parent.PositionHeld, parent.MapHeld, ThingPlaceMode.Near);
                }
            }
        }
    }
}
