using System.Collections.Generic;
using System.Linq;
using LCAnomalyCore.Comp;
using LCAnomalyCore.Comp.Pawns;
using LCAnomalyCore.Util;
using LCAnomalyStory.Defs;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace LCAnomalyStory.Sites
{
    /// <summary>
    /// T2 深层支部核心遗迹生成器（47×43 环形反应堆布局）：
    /// 南门单入口进入环形走廊，正中为带四向气闸门的 15×13 能源反应堆核心室，
    /// 四角分设安保、无菌医疗休眠、指令控制与 Cogito 实验翼，最北端为双收容室护卫的黑匣子地堡，维持恒定二级警报（55）。
    /// </summary>
    public class GenStep_DeepBranchRuin : GenStep
    {
        private const int T2Width = 47;
        private const int T2Height = 43;

        private static readonly string[] RoamingMidTierAbnormalityPool =
        {
            "ScorchedGirl",
            "AllAroundHelper",
            "WarmHeartedWoodsman",
            "FuneralOfDeadButterflies",
            "ScarecrowSearchingForWisdom",
            "Schadenfreude",
            "FragmentOfTheUniverse"
        };

        private static readonly string[] MidTierEgoSuitPool =
        {
            "Apparel_ScorchedGirlSuit",
            "Apparel_AllAroundHelperSuit",
            "Apparel_WarmHeartedWoodsmanSuit",
            "Apparel_FuneralOfDeadButterfliesSuit"
        };

        private static readonly string[] MidTierEgoWeaponPool =
        {
            "EgoWeapon_ScorchedGirl",
            "EgoWeapon_AllAroundHelper",
            "EgoWeapon_WarmHeartedWoodsman",
            "EgoWeapon_FuneralOfDeadButterflies"
        };

        public override int SeedPart => 17052099;

        public override void Generate(Map map, GenStepParams parms)
        {
            if (map == null)
            {
                return;
            }

            CellRect rect = GenStep_AbandonedBranchEntry.FindFacilityRect(map, T2Width, T2Height);
            List<CellRect> usedRects = MapGenerator.GetOrGenerateVar<List<CellRect>>("UsedRects");
            usedRects.Add(rect);
            MapGenerator.SetVar("RectOfInterest", rect);

            int cx = rect.minX + T2Width / 2;
            CellRect hubRect = new CellRect(cx - 7, rect.minZ + 12, 15, 13);
            int zNorthWall = rect.maxZ - 9;

            GenStep_AbandonedBranchEntry.PrepareBaseFootprint(map, rect, c =>
                (c.z < rect.minZ + 10 && c.x > cx + 7)
                || (c.z > hubRect.maxZ && c.z < zNorthWall && c.x > cx + 8));

            var blocked = new HashSet<IntVec3>();
            // Outer perimeter with single south entrance
            GenStep_AbandonedBranchEntry.DrawPerimeterWalls(
                map,
                rect,
                blocked,
                c => c.z == rect.minZ && c.x == cx,
                c => c.z != rect.minZ && Rand.Chance(0.12f));

            // Central 15x13 Ring Reactor Hub with 4 cardinal doors
            GenStep_AbandonedBranchEntry.DrawPerimeterWalls(
                map,
                hubRect,
                blocked,
                c => ((c.z == hubRect.minZ || c.z == hubRect.maxZ) && c.x == cx)
                    || ((c.x == hubRect.minX || c.x == hubRect.maxX) && c.z == hubRect.CenterCell.z),
                _ => Rand.Chance(0.18f));

            // Corner rooms flanking south & upper wings
            int xWingW = rect.minX + 12;
            int xWingE = rect.maxX - 12;
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, rect.minX + 1, xWingW, rect.minZ + 10, blocked, x => x == rect.minX + 6);
            GenStep_AbandonedBranchEntry.DrawVerticalPartition(map, xWingW, rect.minZ + 1, rect.minZ + 9, blocked, z => z == rect.minZ + 5);
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, xWingE, rect.maxX - 1, rect.minZ + 10, blocked, x => x == rect.maxX - 6);
            GenStep_AbandonedBranchEntry.DrawVerticalPartition(map, xWingE, rect.minZ + 1, rect.minZ + 9, blocked, z => z == rect.minZ + 5);

            // North Black-Box Bunker & flanking Containment Cells
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, rect.minX + 1, rect.maxX - 1, zNorthWall, blocked,
                x => x == cx || x == rect.minX + 7 || x == rect.maxX - 7);
            GenStep_AbandonedBranchEntry.DrawVerticalPartition(map, cx - 6, zNorthWall + 1, rect.maxZ - 1, blocked, z => z == rect.maxZ - 4);
            GenStep_AbandonedBranchEntry.DrawVerticalPartition(map, cx + 6, zNorthWall + 1, rect.maxZ - 1, blocked, z => z == rect.maxZ - 4);
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, rect.minX + 1, rect.maxX - 1, rect.maxZ - 14, blocked,
                x => x == rect.minX + 7 || x == rect.maxX - 7,
                x => x > rect.minX + 12 && x < rect.maxX - 12);

            var occupied = new HashSet<IntVec3>(blocked);
            SpawnTier2PropsAndRelics(map, rect, hubRect, cx, zNorthWall, occupied);

            var interiorWalkable = GenStep_AbandonedBranchEntry.CollectWalkableCells(map, rect.ContractedBy(1), blocked);
            GenStep_AbandonedBranchEntry.ScatterInteriorFilth(map, interiorWalkable, 46);

            var northHalf = interiorWalkable.Where(c => c.z >= hubRect.minZ).ToList();
            SpawnMidTierAbnormalities(map, rect, zNorthWall, northHalf.Count > 0 ? northHalf : interiorWalkable);
            GenStep_AbandonedBranchEntry.SpawnPeccatula(map, rect, interiorWalkable);
            SpawnMidTierMaddenedEmployees(map, interiorWalkable);
            GenStep_AbandonedBranchEntry.SpawnMaddenedClerks(map, interiorWalkable, totalClerks: 4, fleeCount: 3);
            GenStep_AbandonedBranchEntry.SpawnRuinedCorpses(map, interiorWalkable);

            IntVec3 mainEntranceDoor = new IntVec3(cx, 0, rect.minZ);
            IntVec3 entranceSpawnCell = new IntVec3(mainEntranceDoor.x, 0, Mathf.Max(3, rect.minZ - 5));
            GenStep_AbandonedBranchEntry.PrepareSouthEntranceStagingArea(map, rect, mainEntranceDoor, entranceSpawnCell);
            map.GetComponent<MapComponent_AbandonedBranchSite>()?.Configure(
                rect,
                mainEntranceDoor,
                entranceSpawnCell,
                MapComponent_AbandonedBranchSite.ConstantSecondWarningPoints);

            if (map.fogGrid != null)
            {
                map.fogGrid.Refog(rect.ContractedBy(1));
            }
        }

        private static void SpawnTier2PropsAndRelics(
            Map map,
            CellRect rect,
            CellRect hubRect,
            int cx,
            int zNorthWall,
            HashSet<IntVec3> occupied)
        {
            // Central Reactor Hub
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx - 2, 0, hubRect.CenterCell.z + 1), "LC_UniversalBench", Rot4.North, occupied, out _, damaged: true);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx + 3, 0, hubRect.CenterCell.z + 1), "EnkephalinGeneratorAdvanced", Rot4.North, occupied, out _, damaged: true);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx - 4, 0, hubRect.minZ + 3), "Shelf", Rot4.East, occupied, out _);
            GenStep_AbandonedBranchEntry.TryDropStackNear(map, new IntVec3(cx - 4, 0, hubRect.minZ + 3), ThingDefOf.Steel, 60);
            GenStep_AbandonedBranchEntry.TryDropStackNear(map, new IntVec3(cx + 3, 0, hubRect.minZ + 3), DefDatabase<ThingDef>.GetNamedSilentFail("EnkephalinBox"), 14);
            GenStep_AbandonedBranchEntry.TryPlaceFieldLog(map, new IntVec3(cx, 0, rect.minZ + 6), 2, occupied);

            // Corner rooms: SW security, SE medical/dorm, NW multi-analyzer, NE Cogito lab
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.minX + 4, 0, rect.minZ + 4), "Table1x2c", Rot4.North, occupied, out _);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.minX + 4, 0, rect.minZ + 3), "DiningChair", Rot4.North, occupied, out _);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.maxX - 5, 0, rect.minZ + 3), "Bed", Rot4.North, occupied, out _);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.maxX - 8, 0, rect.minZ + 3), "Bed", Rot4.North, occupied, out _);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.minX + 6, 0, zNorthWall - 4), "MultiAnalyzer", Rot4.North, occupied, out _, damaged: true);
            GenStep_AbandonedBranchEntry.TryDropStackNear(map, new IntVec3(rect.maxX - 6, 0, zNorthWall - 4), DefDatabase<ThingDef>.GetNamedSilentFail("Cogito"), 2);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx - 10, 0, hubRect.CenterCell.z), "StandingLamp", Rot4.North, occupied, out _);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx + 10, 0, hubRect.CenterCell.z), "StandingLamp", Rot4.North, occupied, out _);

            // North Black-Box Bunker & flanking Containment Cells
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.minX + 5, 0, rect.maxZ - 2), "LC_ContainmentTerminal", Rot4.North, occupied, out _, damaged: true);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.maxX - 5, 0, rect.maxZ - 2), "LC_ContainmentTerminal", Rot4.North, occupied, out _, damaged: true);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx - 3, 0, rect.maxZ - 2), "LC_ContainmentTerminal", Rot4.North, occupied, out _, damaged: true);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.minX + 3, 0, rect.maxZ - 6), "Shelf", Rot4.East, occupied, out _);
            GenStep_AbandonedBranchEntry.TryDropStackNear(map, new IntVec3(rect.minX + 3, 0, rect.maxZ - 6), ThingDefOf.ComponentIndustrial, 4);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.maxX - 3, 0, rect.maxZ - 6), "Shelf", Rot4.West, occupied, out _);
            GenStep_AbandonedBranchEntry.TryDropStackNear(map, new IntVec3(rect.maxX - 3, 0, rect.maxZ - 6), ThingDefOf.MedicineIndustrial, 4);

            GenStep_AbandonedBranchEntry.TryPlaceCustomThing(map, StoryThingDefOf.LCStory_BranchDeepCoreVault, new IntVec3(cx + 1, 0, rect.maxZ - 4), Rot4.North, false, occupied);
        }

        private static void SpawnMidTierAbnormalities(Map map, CellRect rect, int zNorth, List<IntVec3> candidateCells)
        {
            GenStep_AbandonedBranchEntry.SpawnRoamingEntities(
                map,
                rect,
                zNorth,
                candidateCells,
                RoamingMidTierAbnormalityPool,
                count: 2);
        }

        private static void SpawnMidTierMaddenedEmployees(Map map, List<IntVec3> candidateCells)
        {
            GenStep_AbandonedBranchEntry.SpawnTieredMaddenedEmployees(
                map,
                candidateCells,
                totalCount: 5,
                fleeCount: 2,
                MidTierEgoSuitPool,
                MidTierEgoWeaponPool,
                minStat: 48,
                maxStat: 72);
        }
    }
}
