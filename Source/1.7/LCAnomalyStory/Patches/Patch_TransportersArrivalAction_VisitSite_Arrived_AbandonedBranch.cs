using System.Collections.Generic;
using HarmonyLib;
using LCAnomalyStory.Sites;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace LCAnomalyStory.Patches
{
    /// <summary>
    /// 空投仓或穿梭机抵达废弃支部遗址时，统一降落在南侧主入口外接驳区，避免在地图边缘或建筑物内部强制空投。
    /// </summary>
    [HarmonyPatch(typeof(TransportersArrivalAction_VisitSite), nameof(TransportersArrivalAction_VisitSite.Arrived))]
    public static class Patch_TransportersArrivalAction_VisitSite_Arrived_AbandonedBranch
    {
        private static readonly AccessTools.FieldRef<TransportersArrivalAction_VisitSite, Site> SiteField =
            AccessTools.FieldRefAccess<TransportersArrivalAction_VisitSite, Site>("site");

        private static bool Prefix(
            TransportersArrivalAction_VisitSite __instance,
            List<ActiveTransporterInfo> transporters,
            PlanetTile tile)
        {
            Site site = __instance != null ? SiteField(__instance) : null;
            if (!MapComponent_AbandonedBranchSite.IsAbandonedBranchSite(site))
            {
                return true;
            }

            Thing lookTarget = TransportersArrivalActionUtility.GetLookTarget(transporters);
            bool firstTime = !site.HasMap;
            Map orGenerateMap = GetOrGenerateMapUtility.GetOrGenerateMap(site.Tile, site.PreferredMapSize, null);
            if (firstTime)
            {
                Find.TickManager.Notify_GeneratedPotentiallyHostileMap();
                PawnRelationUtility.Notify_PawnsSeenByPlayer_Letter_Send(
                    orGenerateMap.mapPawns.AllPawns,
                    "LetterRelatedPawnsInMapWherePlayerLanded".Translate(Faction.OfPlayer.def.pawnsPlural),
                    LetterDefOf.NeutralEvent,
                    informEvenIfSeenBefore: true);
            }

            if (site.Faction != null && site.Faction != Faction.OfPlayer && site.MainSitePartDef.considerEnteringAsAttack)
            {
                Faction.OfPlayer.TryAffectGoodwillWith(
                    site.Faction,
                    Faction.OfPlayer.GoodwillToMakeHostile(site.Faction),
                    canSendMessage: true,
                    canSendHostilityLetter: true,
                    HistoryEventDefOf.AttackedSettlement);
            }

            if (transporters.IsShuttle())
            {
                Messages.Message("MessageShuttleArrived".Translate(), lookTarget, MessageTypeDefOf.TaskCompletion);
            }
            else
            {
                Messages.Message("MessageTransportPodsArrived".Translate(), lookTarget, MessageTypeDefOf.TaskCompletion);
            }

            MapComponent_AbandonedBranchSite branchComp = orGenerateMap.GetComponent<MapComponent_AbandonedBranchSite>();
            IntVec3 near = branchComp != null && branchComp.isAbandonedBranchSite
                ? branchComp.GetValidEntranceSpawnCell()
                : orGenerateMap.Center;

            if (transporters.IsShuttle())
            {
                TransportersArrivalActionUtility.DropShuttle(transporters[0], orGenerateMap, near);
            }
            else
            {
                TransportersArrivalActionUtility.RemovePawnsFromWorldPawns(transporters);
                for (int i = 0; i < transporters.Count; i++)
                {
                    if (!DropCellFinder.TryFindDropSpotNear(near, orGenerateMap, out IntVec3 spot, allowFogged: false, canRoofPunch: false))
                    {
                        spot = near;
                    }
                    DropPodUtility.MakeDropPodAt(spot, orGenerateMap, transporters[i]);
                }
            }

            return false;
        }
    }
}
