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
        private static void Prefix(Pawn __instance)
        {
            if (__instance == null
                || __instance.Dead
                || StoryHediffDefOf.LCStory_BranchDoomedStaff == null
                || __instance.health?.hediffSet?.HasHediff(StoryHediffDefOf.LCStory_BranchDoomedStaff) != true)
            {
                return;
            }

            __instance.equipment?.DestroyAllEquipment();
            __instance.apparel?.DestroyAll();
            __instance.inventory?.DestroyAll();
            __instance.carryTracker?.DestroyCarriedThing();
        }
    }
}
