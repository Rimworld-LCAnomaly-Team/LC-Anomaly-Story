using RimWorld;
using Verse;

namespace LCAnomalyStory.Sites
{
    /// <summary>
    /// 驱动废弃支部发疯员工进入并维持永久狂暴互殴（BerserkPermanent）或恐慌逃窜（PanicFlee）状态。
    /// </summary>
    public class HediffComp_BranchMadness : HediffComp
    {
        public bool fleeMode;

        public HediffCompProperties_BranchMadness Props => (HediffCompProperties_BranchMadness)props;

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref fleeMode, "fleeMode", false);
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            if (Pawn != null && !Pawn.Dead && Pawn.Spawned && Pawn.IsHashIntervalTick(120) && !Pawn.InMentalState)
            {
                ApplyMadnessNow();
            }
        }

        public void ApplyMadnessNow()
        {
            if (Pawn == null || Pawn.Dead || !Pawn.Spawned || Pawn.Downed || Pawn.mindState?.mentalStateHandler == null)
            {
                return;
            }

            MentalStateDef targetState = fleeMode
                ? MentalStateDefOf.PanicFlee
                : (MentalStateDefOf.BerserkPermanent ?? MentalStateDefOf.Berserk);

            if (targetState == null || Pawn.MentalStateDef == targetState)
            {
                return;
            }

            Pawn.mindState.mentalStateHandler.TryStartMentalState(
                targetState,
                reason: null,
                forced: true,
                forceWake: true,
                causedByMood: false,
                otherPawn: null,
                transitionSilently: true);
        }
    }
}
