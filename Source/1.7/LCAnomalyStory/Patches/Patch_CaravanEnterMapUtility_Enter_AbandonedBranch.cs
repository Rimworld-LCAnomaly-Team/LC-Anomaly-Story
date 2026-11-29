using System;
using HarmonyLib;
using LCAnomalyStory.Sites;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace LCAnomalyStory.Patches
{
    /// <summary>
    /// 远行队进入废弃支部遗址时，统一落位在南侧主入口气闸外接驳区，跳过地图边缘/中心散落。
    /// </summary>
    [HarmonyPatch(typeof(CaravanEnterMapUtility), nameof(CaravanEnterMapUtility.Enter), new[] { typeof(Caravan), typeof(Map), typeof(CaravanEnterMode), typeof(CaravanDropInventoryMode), typeof(bool), typeof(Predicate<IntVec3>) })]
    public static class Patch_CaravanEnterMapUtility_Enter_AbandonedBranch
    {
        private static bool Prefix(
            Caravan caravan,
            Map map,
            CaravanDropInventoryMode dropInventoryMode,
            bool draftColonists)
        {
            if (caravan == null || map == null)
            {
                return true;
            }

            MapComponent_AbandonedBranchSite branchComp = map.GetComponent<MapComponent_AbandonedBranchSite>();
            if (branchComp == null || !branchComp.isAbandonedBranchSite)
            {
                return true;
            }

            IntVec3 entryCell = branchComp.GetValidEntranceSpawnCell();
            CaravanEnterMapUtility.Enter(
                caravan,
                map,
                p => ResolveSpawnCell(entryCell, map, branchComp),
                dropInventoryMode,
                draftColonists);
            return false;
        }

        private static IntVec3 ResolveSpawnCell(IntVec3 entryCell, Map map, MapComponent_AbandonedBranchSite branchComp)
        {
            if (CellFinder.TryFindRandomCellNear(
                entryCell,
                map,
                4,
                c => c.InBounds(map) && c.Standable(map) && !c.Fogged(map) && !branchComp.facilityRect.Contains(c),
                out IntVec3 found))
            {
                return found;
            }

            return CellFinder.RandomSpawnCellForPawnNear(entryCell, map, 5);
        }
    }
}
