using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace LCAnomalyStory.Sites
{
    /// <summary>
    /// T3 沉没高压 E.G.O 军械库遗址生成器：
    /// 复用 45x39 完好外墙与南门入口广场布局，维持恒定三级警报（85），内部配置 2–3 只 WAW/HE 出逃异想体、
    /// 6 只不化蛋罪种、6 名 IV 级全副 E.G.O 癫狂精锐员工、3 名恐慌文职与沉没军械黑匣库（LCStory_BranchEgoArmoryVault）。
    /// </summary>
    public class GenStep_SunkenVaultBranch : GenStep
    {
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

            CellRect rect = GenStep_AbandonedBranchEntry.FindFacilityRect(map);
            List<CellRect> usedRects = MapGenerator.GetOrGenerateVar<List<CellRect>>("UsedRects");
            usedRects.Add(rect);
            MapGenerator.SetVar("RectOfInterest", rect);

            int zL1 = rect.minZ + 8;
            int zL2 = rect.minZ + 18;
            int zL3 = rect.minZ + 29;

            GenStep_AbandonedBranchEntry.ClearAndPrepareFootprint(map, rect, zL1, zL2, zL3);
            GenStep_AbandonedBranchEntry.BuildFourLayerArchitecture(
                map,
                rect,
                zL1,
                zL2,
                zL3,
                out HashSet<IntVec3> structuralBlocked,
                out List<IntVec3> layer1Cells,
                out List<IntVec3> layer2Cells,
                out List<IntVec3> layer3Cells,
                out List<IntVec3> layer4Cells);

            GenStep_AbandonedBranchEntry.SpawnPropsRelicsAndOriginEgg(
                map,
                rect,
                zL1,
                zL2,
                zL3,
                structuralBlocked,
                branchTier: 3);

            var southMidCells = layer1Cells.Concat(layer2Cells).Concat(layer3Cells).ToList();
            var midDeepCells = layer3Cells.Concat(layer4Cells).ToList();
            var empCells = layer2Cells.Concat(layer3Cells).Concat(layer4Cells).ToList();
            var allInteriorCells = southMidCells.Concat(layer4Cells).ToList();

            GenStep_AbandonedBranchEntry.SpawnRoamingEntities(
                map,
                rect,
                zL3,
                midDeepCells,
                RoamingHighTierAbnormalityPool,
                Rand.RangeInclusive(2, 3));
            GenStep_AbandonedBranchEntry.SpawnPeccatula(map, rect, southMidCells);
            GenStep_AbandonedBranchEntry.SpawnTieredMaddenedEmployees(
                map,
                empCells,
                totalCount: 6,
                fleeCount: 2,
                HighTierEgoSuitPool,
                HighTierEgoWeaponPool,
                minStat: 72,
                maxStat: 95);
            GenStep_AbandonedBranchEntry.SpawnMaddenedClerks(map, southMidCells, totalClerks: 3, fleeCount: 2);
            GenStep_AbandonedBranchEntry.SpawnRuinedCorpses(map, allInteriorCells);

            IntVec3 mainEntranceDoor = new IntVec3(rect.minX + 22, 0, rect.minZ);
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
    }
}
