using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace LCAnomalyStory.Sites
{
    /// <summary>
    /// T4 旧日核心圣所遗迹生成器（Phase 5 可选终局挑战）：
    /// 复用 45x39 完好外墙与南门入口广场布局，维持恒定三级警报峰值（100），
    /// 内部配置 ALEPH/WAW 顶点异想体、白昼收尾人（若加载 Ordeals）或增补 V 级精锐、
    /// 6 只不化蛋罪种、2 名恐慌文职与旧日圣所核心档案库（LCStory_BranchOriginLightVault）。
    /// </summary>
    public class GenStep_AbyssalOriginBranch : GenStep
    {
        private static readonly string[] ApexAlephPool =
        {
            "NothingThere",
            "JudgementBird"
        };

        private static readonly string[] ApexWawPool =
        {
            "BigBird",
            "BurrowingHeaven",
            "LittleRedRidingHoodedMercenary"
        };

        private static readonly string[] WhiteFixerPool =
        {
            "LCOrdeal_WhiteFixerRed",
            "LCOrdeal_WhiteFixerWhite",
            "LCOrdeal_WhiteFixerBlack",
            "LCOrdeal_WhiteFixerPale"
        };

        private static readonly string[] ApexEgoSuitPool =
        {
            "Apparel_NothingThereSuit",
            "Apparel_JudgementBirdSuit",
            "Apparel_BigBirdSuit",
            "Apparel_BurrowingHeavenSuit",
            "Apparel_DerFreischutzSuit"
        };

        private static readonly string[] ApexEgoWeaponPool =
        {
            "EgoWeapon_NothingThere",
            "EgoWeapon_JudgementBird",
            "EgoWeapon_BigBird",
            "EgoWeapon_BurrowingHeaven",
            "EgoWeapon_DerFreischutz",
            "EgoWeapon_LittleRedRidingHoodedMercenary"
        };

        public override int SeedPart => 17054217;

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
                branchTier: 4);

            var southMidCells = layer1Cells.Concat(layer2Cells).Concat(layer3Cells).ToList();
            var midDeepCells = layer3Cells.Concat(layer4Cells).ToList();
            var empCells = layer2Cells.Concat(layer3Cells).Concat(layer4Cells).ToList();
            var allInteriorCells = southMidCells.Concat(layer4Cells).ToList();

            GenStep_AbandonedBranchEntry.SpawnRoamingEntities(
                map,
                rect,
                zL3,
                midDeepCells,
                ApexAlephPool,
                count: 2);
            GenStep_AbandonedBranchEntry.SpawnRoamingEntities(
                map,
                rect,
                zL3,
                midDeepCells,
                ApexWawPool,
                count: 1);
            GenStep_AbandonedBranchEntry.SpawnPeccatula(map, rect, southMidCells);

            int fixerCount = SpawnOptionalWhiteFixers(map, rect, zL3, midDeepCells);
            int extraElites = fixerCount > 0 ? 0 : 2;
            GenStep_AbandonedBranchEntry.SpawnTieredMaddenedEmployees(
                map,
                empCells,
                totalCount: 6 + extraElites,
                fleeCount: 1,
                ApexEgoSuitPool,
                ApexEgoWeaponPool,
                minStat: 95,
                maxStat: 120);
            GenStep_AbandonedBranchEntry.SpawnMaddenedClerks(map, southMidCells, totalClerks: 2, fleeCount: 2);
            GenStep_AbandonedBranchEntry.SpawnRuinedCorpses(map, allInteriorCells);

            IntVec3 mainEntranceDoor = new IntVec3(rect.minX + 22, 0, rect.minZ);
            IntVec3 entranceSpawnCell = new IntVec3(mainEntranceDoor.x, 0, Mathf.Max(3, rect.minZ - 5));
            GenStep_AbandonedBranchEntry.PrepareSouthEntranceStagingArea(map, rect, mainEntranceDoor, entranceSpawnCell);
            map.GetComponent<MapComponent_AbandonedBranchSite>()?.Configure(
                rect,
                mainEntranceDoor,
                entranceSpawnCell,
                MapComponent_AbandonedBranchSite.ConstantApexWarningPoints);

            if (map.fogGrid != null)
            {
                map.fogGrid.Refog(rect.ContractedBy(1));
            }
        }

        private static int SpawnOptionalWhiteFixers(Map map, CellRect rect, int zL3, List<IntVec3> candidateCells)
        {
            List<PawnKindDef> fixerPool = WhiteFixerPool
                .Select(DefDatabase<PawnKindDef>.GetNamedSilentFail)
                .Where(k => k != null)
                .ToList();
            Faction hostileFaction = GenStep_AbandonedBranchEntry.FindOrFallbackHostileFaction();
            if (fixerPool.Count == 0 || hostileFaction == null || candidateCells.Count == 0)
            {
                return 0;
            }

            fixerPool.Shuffle();
            var lordPawns = new List<Pawn>();
            for (int i = 0; i < 2; i++)
            {
                PawnKindDef kind = fixerPool[i % fixerPool.Count];
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    kind,
                    hostileFaction,
                    PawnGenerationContext.NonPlayer,
                    map.Tile,
                    forceGenerateNewPawn: true,
                    canGeneratePawnRelations: false));
                IntVec3 spawnCell = candidateCells.RandomElement();
                GenSpawn.Spawn(pawn, spawnCell, map);
                lordPawns.Add(pawn);
            }

            if (lordPawns.Count > 0)
            {
                IntVec3 defendPoint = new IntVec3(rect.CenterCell.x, 0, (zL3 + rect.maxZ) / 2);
                LordMaker.MakeNewLord(hostileFaction, new LordJob_DefendPoint(defendPoint, 14f, 22f), map, lordPawns);
            }

            return lordPawns.Count;
        }
    }
}
