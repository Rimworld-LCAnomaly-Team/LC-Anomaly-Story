using System.Collections.Generic;
using System.Linq;
using LCAnomalyStory.Defs;
using RimWorld;
using UnityEngine;
using Verse;

namespace LCAnomalyStory.Sites
{
    /// <summary>
    /// T3 沉没高压 E.G.O 军械库遗址生成器（51×41 双翼对称军械布防布局）：
    /// 南侧为沙袋与掩体构成的交火检录大厅，西翼为 E.G.O 整备测试与科研区，东翼为 4 连破损收容区，
    /// 最北侧设有双道气闸门锁闭的高危军械金库，内驻 WAW/HE 级出逃异想体与 VI 级全副 E.G.O 癫狂精锐（三级警报 85）。
    /// </summary>
    public class GenStep_SunkenVaultBranch : GenStep
    {
        private const int T3Width = 51;
        private const int T3Height = 41;

        private static readonly string[] RoamingHighTierAbnormalityPool =
        {
            "BigBird",
            "BurrowingHeaven",
            "DerFreischutz",
            "LittleRedRidingHoodedMercenary",
            "FuneralOfDeadButterflies",
            "SnowQueen",
            "Schadenfreude"
        };

        private static readonly string[] HighTierEgoSuitPool =
        {
            "Apparel_BigBirdSuit",
            "Apparel_BurrowingHeavenSuit",
            "Apparel_DerFreischutzSuit",
            "Apparel_LittleRedRidingHoodedMercenarySuit",
            "Apparel_FuneralOfDeadButterfliesSuit",
            "Apparel_SnowQueenSuit"
        };

        private static readonly string[] HighTierEgoWeaponPool =
        {
            "EgoWeapon_BigBird",
            "EgoWeapon_BurrowingHeaven",
            "EgoWeapon_DerFreischutz",
            "EgoWeapon_LittleRedRidingHoodedMercenary",
            "EgoWeapon_FuneralOfDeadButterflies",
            "EgoWeapon_SnowQueen"
        };

        public override int SeedPart => 17053103;

        public override void Generate(Map map, GenStepParams parms)
        {
            if (map == null)
            {
                return;
            }

            CellRect rect = GenStep_AbandonedBranchEntry.FindFacilityRect(map, T3Width, T3Height);
            List<CellRect> usedRects = MapGenerator.GetOrGenerateVar<List<CellRect>>("UsedRects");
            usedRects.Add(rect);
            MapGenerator.SetVar("RectOfInterest", rect);

            int cx = rect.minX + T3Width / 2;
            int zCheckpoint = rect.minZ + 10;
            int zVaultOuter = rect.maxZ - 11;
            int zVaultInner = rect.maxZ - 8;

            GenStep_AbandonedBranchEntry.PrepareBaseFootprint(map, rect, c =>
                c.z > zCheckpoint && c.z < zVaultOuter && c.x < cx - 3 && c.x > rect.minX + 10);

            var blocked = new HashSet<IntVec3>();
            GenStep_AbandonedBranchEntry.DrawPerimeterWalls(
                map,
                rect,
                blocked,
                c => c.z == rect.minZ && c.x == cx,
                c => c.z != rect.minZ && Rand.Chance(0.10f));

            // Checkpoint Hall divider (3 doors: west wing, central spine, east wing)
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, rect.minX + 1, rect.maxX - 1, zCheckpoint, blocked,
                x => x == cx || x == rect.minX + 11 || x == rect.maxX - 11);

            // Central armored spine framing W Armory & E 4-Cell Containment Wing
            GenStep_AbandonedBranchEntry.DrawVerticalPartition(map, cx - 4, zCheckpoint + 1, zVaultOuter - 1, blocked,
                z => z == zCheckpoint + 5 || z == zVaultOuter - 5);
            GenStep_AbandonedBranchEntry.DrawVerticalPartition(map, cx + 4, zCheckpoint + 1, zVaultOuter - 1, blocked,
                z => z == zCheckpoint + 5 || z == zVaultOuter - 5);

            // West wing inner split (testing bench room / analytics lab)
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, rect.minX + 1, cx - 5, zCheckpoint + 9, blocked,
                x => x == rect.minX + 10);

            // East 4-cell breached containment bay
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, cx + 5, rect.maxX - 1, zCheckpoint + 9, blocked,
                x => x == rect.maxX - 6 || x == cx + 10);
            GenStep_AbandonedBranchEntry.DrawVerticalPartition(map, cx + 14, zCheckpoint + 1, zVaultOuter - 1, blocked,
                z => z == zCheckpoint + 4 || z == zCheckpoint + 14);

            // Double-airlock North Armory Vault
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, rect.minX + 1, rect.maxX - 1, zVaultOuter, blocked,
                x => x == cx);
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, cx - 6, cx + 6, zVaultInner, blocked,
                x => x == cx);
            GenStep_AbandonedBranchEntry.DrawVerticalPartition(map, cx - 6, zVaultOuter + 1, rect.maxZ - 1, blocked,
                z => z == rect.maxZ - 4);
            GenStep_AbandonedBranchEntry.DrawVerticalPartition(map, cx + 6, zVaultOuter + 1, rect.maxZ - 1, blocked,
                z => z == rect.maxZ - 4);

            var occupied = new HashSet<IntVec3>(blocked);
            SpawnTier3PropsAndRelics(map, rect, cx, zCheckpoint, zVaultOuter, occupied);

            var interiorWalkable = GenStep_AbandonedBranchEntry.CollectWalkableCells(map, rect.ContractedBy(1), blocked);
            GenStep_AbandonedBranchEntry.ScatterInteriorFilth(map, interiorWalkable, 50);

            var midDeepCells = interiorWalkable.Where(c => c.z > zCheckpoint).ToList();
            GenStep_AbandonedBranchEntry.SpawnRoamingEntities(
                map,
                rect,
                zVaultOuter,
                midDeepCells.Count > 0 ? midDeepCells : interiorWalkable,
                RoamingHighTierAbnormalityPool,
                Rand.RangeInclusive(2, 3));
            GenStep_AbandonedBranchEntry.SpawnPeccatula(map, rect, interiorWalkable);
            GenStep_AbandonedBranchEntry.SpawnTieredMaddenedEmployees(
                map,
                interiorWalkable,
                totalCount: 6,
                fleeCount: 2,
                HighTierEgoSuitPool,
                HighTierEgoWeaponPool,
                minStat: 72,
                maxStat: 95);
            GenStep_AbandonedBranchEntry.SpawnMaddenedClerks(map, interiorWalkable, totalClerks: 3, fleeCount: 2);
            GenStep_AbandonedBranchEntry.SpawnRuinedCorpses(map, interiorWalkable);

            IntVec3 mainEntranceDoor = new IntVec3(cx, 0, rect.minZ);
            IntVec3 entranceSpawnCell = new IntVec3(mainEntranceDoor.x, 0, Mathf.Max(3, rect.minZ - 5));
            GenStep_AbandonedBranchEntry.PrepareSouthEntranceStagingArea(map, rect, mainEntranceDoor, entranceSpawnCell);
            map.GetComponent<MapComponent_AbandonedBranchSite>()?.Configure(
                rect,
                mainEntranceDoor,
                entranceSpawnCell,
                MapComponent_AbandonedBranchSite.ConstantThirdWarningPoints);

            if (map.fogGrid != null)
            {
                map.fogGrid.Refog(rect.ContractedBy(1));
            }
        }

        private static void SpawnTier3PropsAndRelics(
            Map map,
            CellRect rect,
            int cx,
            int zCheckpoint,
            int zVaultOuter,
            HashSet<IntVec3> occupied)
        {
            // Checkpoint barricades & FieldLog
            for (int dx = -3; dx <= 3; dx++)
            {
                if (dx == 0) continue;
                GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx + dx, 0, rect.minZ + 5), "Barricade", Rot4.North, occupied, out _, damaged: true);
            }
            GenStep_AbandonedBranchEntry.TryPlaceFieldLog(map, new IntVec3(cx - 5, 0, rect.minZ + 4), 3, occupied);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx + 6, 0, rect.minZ + 4), "StandingLamp", Rot4.North, occupied, out _);

            // West Armory & Research Wing
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.minX + 6, 0, zCheckpoint + 4), "LC_UniversalBench", Rot4.North, occupied, out _, damaged: true);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.minX + 6, 0, zVaultOuter - 4), "MultiAnalyzer", Rot4.North, occupied, out _, damaged: true);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.minX + 14, 0, zCheckpoint + 4), "Shelf", Rot4.North, occupied, out _);
            GenStep_AbandonedBranchEntry.TryDropStackNear(map, new IntVec3(rect.minX + 14, 0, zCheckpoint + 4), ThingDefOf.Steel, 75);
            GenStep_AbandonedBranchEntry.TryDropStackNear(map, new IntVec3(rect.minX + 14, 0, zCheckpoint + 6), DefDatabase<ThingDef>.GetNamedSilentFail("EnkephalinBox"), 22);
            GenStep_AbandonedBranchEntry.TryDropStackNear(map, new IntVec3(rect.minX + 14, 0, zVaultOuter - 3), DefDatabase<ThingDef>.GetNamedSilentFail("EnkephalinModule"), 2);
            GenStep_AbandonedBranchEntry.TryDropStackNear(map, new IntVec3(rect.minX + 10, 0, zVaultOuter - 3), DefDatabase<ThingDef>.GetNamedSilentFail("Cogito"), 2);

            // East 4-Cell Containment Wing
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx + 9, 0, zCheckpoint + 2), "LC_ContainmentTerminal", Rot4.North, occupied, out _, damaged: true);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.maxX - 4, 0, zCheckpoint + 2), "LC_ContainmentTerminal", Rot4.North, occupied, out _, damaged: true);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx + 9, 0, zVaultOuter - 2), "LC_ContainmentTerminal", Rot4.North, occupied, out _, damaged: true);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.maxX - 4, 0, zVaultOuter - 2), "LC_ContainmentTerminal", Rot4.North, occupied, out _, damaged: true);

            // North High-Security Armory Vault
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.minX + 6, 0, rect.maxZ - 4), "EnkephalinGeneratorECO", Rot4.North, occupied, out _, damaged: true);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.maxX - 6, 0, rect.maxZ - 4), "Shelf", Rot4.West, occupied, out _);
            GenStep_AbandonedBranchEntry.TryDropStackNear(map, new IntVec3(rect.maxX - 6, 0, rect.maxZ - 4), DefDatabase<ThingDef>.GetNamedSilentFail("KCorpAmpoule"), 1);
            GenStep_AbandonedBranchEntry.TryPlaceCustomThing(map, StoryThingDefOf.LCStory_BranchEgoArmoryVault, new IntVec3(cx, 0, rect.maxZ - 4), Rot4.North, false, occupied);
        }
    }
}
