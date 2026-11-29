using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace LCAnomalyStory.Sites
{
    /// <summary>
    /// 殖民者破译废弃支部主控终端或回收 Cogito 暂存罐档案的工作驱动器。
    /// </summary>
    public class JobDriver_InspectBranchRelic : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            CompBranchIntelRelic comp = TargetA.Thing?.TryGetComp<CompBranchIntelRelic>();
            int duration = comp?.Props?.workTicks > 0 ? comp.Props.workTicks : 180;

            Toil wait = Toils_General.Wait(duration, TargetIndex.A)
                .WithProgressBarToilDelay(TargetIndex.A)
                .FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
            wait.WithEffect(EffecterDefOf.Research, TargetIndex.A);
            wait.PlaySustainerOrSound(() => DefDatabase<SoundDef>.GetNamedSilentFail("Interact_Research"));
            yield return wait;

            Toil finish = ToilMaker.MakeToil("CompleteBranchIntelExtraction");
            finish.initAction = delegate
            {
                CompBranchIntelRelic relic = TargetA.Thing?.TryGetComp<CompBranchIntelRelic>();
                relic?.CompleteExtraction(pawn);
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }
}
