using HarmonyLib;
using LCAnomalyStory.Defs;
using Verse;

namespace LCAnomalyStory.Patches
{
    /// <summary>
    /// 在带有 <see cref="StoryHediffDefOf.LCStory_BranchDoomedStaff"/> 的废弃支部敌对人员死亡前销毁其武器、服装、背包与携带物，避免开局掉落超模装备。
    /// </summary>
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
    public static class Patch_Pawn_Kill_BranchDoomedStaff
    {
        internal static bool IsDoomedBranchStaff(Pawn pawn)
        {
            return pawn != null
                && !pawn.Dead
                && StoryHediffDefOf.LCStory_BranchDoomedStaff != null
                && pawn.health?.hediffSet?.HasHediff(StoryHediffDefOf.LCStory_BranchDoomedStaff) == true;
        }

        internal static void DestroyAllGear(Pawn pawn)
        {
            if (pawn == null)
            {
                return;
            }

            pawn.equipment?.DestroyAllEquipment();
            pawn.apparel?.DestroyAll();
            pawn.inventory?.DestroyAll();
            pawn.carryTracker?.DestroyCarriedThing();
        }

        private static void Prefix(Pawn __instance)
        {
            if (IsDoomedBranchStaff(__instance))
            {
                DestroyAllGear(__instance);
            }
        }
    }
}
