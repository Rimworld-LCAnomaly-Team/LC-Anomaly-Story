using System;
using System.Collections.Generic;
using HarmonyLib;
using LCAnomalyStory.Sites;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace LCAnomalyStory.Patches
{
    /// <summary>
    /// 对废弃支部遗址隐藏原版空投/穿梭机的“边缘降落 / 中心降落”二选一菜单，仅提供支部入口外围固定降落点。
    /// </summary>
    [HarmonyPatch(typeof(TransportersArrivalAction_VisitSite), nameof(TransportersArrivalAction_VisitSite.GetFloatMenuOptions))]
    public static class Patch_TransportersArrivalAction_VisitSite_GetFloatMenuOptions_AbandonedBranch
    {
        private static bool Prefix(
            Action<PlanetTile, TransportersArrivalAction> launchAction,
            IEnumerable<IThingHolder> pods,
            Site site,
            ref IEnumerable<FloatMenuOption> __result)
        {
            if (!MapComponent_AbandonedBranchSite.IsAbandonedBranchSite(site))
            {
                return true;
            }

            __result = TransportersArrivalActionUtility.GetFloatMenuOptions(
                () => TransportersArrivalAction_VisitSite.CanVisit(pods, site),
                () => new TransportersArrivalAction_VisitSite(site, PawnsArrivalModeDefOf.EdgeDrop),
                "LCStory_LandAtBranchEntrance".Translate(),
                launchAction,
                site.Tile);
            return false;
        }
    }
}
