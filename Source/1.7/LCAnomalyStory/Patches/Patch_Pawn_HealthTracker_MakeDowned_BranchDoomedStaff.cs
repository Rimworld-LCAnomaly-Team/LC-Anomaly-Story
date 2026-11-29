using HarmonyLib;
using LCAnomalyStory.Defs;
using Verse;

namespace LCAnomalyStory.Patches
{
    /// <summary>
    /// 强制带有 <see cref="StoryHediffDefOf.LCStory_BranchDoomedStaff"/> 的废弃支部敌对员工与文职在倒地时立即死亡（避免活捉剥削或留装备）。
    /// </summary>
    [HarmonyPatch(typeof(Pawn_HealthTracker), "MakeDowned")]
    public static class Patch_Pawn_HealthTracker_MakeDowned_BranchDoomedStaff
    {
        private static readonly AccessTools.FieldRef<Pawn_HealthTracker, Pawn> PawnField =
            AccessTools.FieldRefAccess<Pawn_HealthTracker, Pawn>("pawn");

        private static void Prefix(Pawn_HealthTracker __instance)
        {
            Pawn pawn = __instance != null ? PawnField(__instance) : null;
            if (Patch_Pawn_Kill_BranchDoomedStaff.IsDoomedBranchStaff(pawn))
            {
                // Destroy gear before vanilla MakeDowned calls DropAndForbidEverything().
                Patch_Pawn_Kill_BranchDoomedStaff.DestroyAllGear(pawn);
            }
        }

        private static void Postfix(Pawn_HealthTracker __instance, DamageInfo? dinfo, Hediff hediff)
        {
            Pawn pawn = __instance != null ? PawnField(__instance) : null;
            if (Patch_Pawn_Kill_BranchDoomedStaff.IsDoomedBranchStaff(pawn))
            {
                pawn.Kill(dinfo, hediff);
            }
        }
    }
}
