using System.Collections.Generic;
using System.Linq;
using LCAnomalyCore.Comp;
using LCAnomalyCore.Comp.Pawns;
using LCAnomalyCore.Util;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace LCAnomalyStory.Sites
{
    /// <summary>
    /// T2 失控中层 L 社支部遗址生成器：
    /// 复用 45x39 完好外墙与南门入口广场布局，维持恒定二级警报，内部配置 HE/TETH 游荡异想体、
    /// 6 只不化蛋罪种、5 名中层发疯 III 级员工、4 名恐慌文职与深层黑匣档案库（LCStory_BranchDeepCoreVault）。
    /// </summary>
    public class GenStep_DeepBranchRuin : GenStep
    {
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
                branchTier: 2);

            var southMidCells = layer1Cells.Concat(layer2Cells).Concat(layer3Cells).ToList();
            var midDeepCells = layer3Cells.Concat(layer4Cells).ToList();
            var empCells = layer2Cells.Concat(layer3Cells).Concat(layer4Cells).ToList();
            var allInteriorCells = southMidCells.Concat(layer4Cells).ToList();

            SpawnMidTierAbnormalities(map, rect, zL3, midDeepCells);
            GenStep_AbandonedBranchEntry.SpawnPeccatula(map, rect, southMidCells);
            SpawnMidTierMaddenedEmployees(map, empCells);
            GenStep_AbandonedBranchEntry.SpawnMaddenedClerks(map, southMidCells, totalClerks: 4, fleeCount: 3);
            GenStep_AbandonedBranchEntry.SpawnRuinedCorpses(map, allInteriorCells);

            IntVec3 mainEntranceDoor = new IntVec3(rect.minX + 22, 0, rect.minZ);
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

        private static void SpawnMidTierAbnormalities(Map map, CellRect rect, int zL3, List<IntVec3> candidateCells)
        {
            List<PawnKindDef> pool = RoamingMidTierAbnormalityPool
                .Select(DefDatabase<PawnKindDef>.GetNamedSilentFail)
                .Where(k => k != null)
                .ToList();
            if (pool.Count == 0 || candidateCells.Count == 0)
            {
                return;
            }

            pool.Shuffle();
            Faction abnFaction = LCContainmentUtility.AbnormalityFaction;
            const int count = 2;
            var lordPawns = new List<Pawn>();

            for (int i = 0; i < count; i++)
            {
                PawnKindDef kind = pool[i % pool.Count];
                IntVec3 cell = candidateCells.RandomElement();
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    kind,
                    abnFaction,
                    PawnGenerationContext.NonPlayer,
                    map.Tile,
                    forceGenerateNewPawn: true,
                    canGeneratePawnRelations: false));
                GenSpawn.Spawn(pawn, cell, map);

                CompAbnormality abnComp = pawn.TryGetComp<CompAbnormality>();
                if (abnComp != null)
                {
                    abnComp.suppressEggOnDeath = true;
                    abnComp.MarkRoamingWithoutAlert();
                }

                if (abnFaction != null && pawn.Faction == abnFaction)
                {
                    lordPawns.Add(pawn);
                }
            }

            if (abnFaction != null && lordPawns.Count > 0)
            {
                IntVec3 patrolCenter = new IntVec3(rect.CenterCell.x, 0, (zL3 + rect.maxZ) / 2);
                LordMaker.MakeNewLord(abnFaction, new LordJob_DefendPoint(patrolCenter, 16f, 24f), map, lordPawns);
            }
        }

        private static void SpawnMidTierMaddenedEmployees(Map map, List<IntVec3> candidateCells)
        {
            Faction hostileFaction = GenStep_AbandonedBranchEntry.FindOrFallbackHostileFaction();
            if (hostileFaction == null || candidateCells.Count == 0)
            {
                return;
            }

            List<ThingDef> suitPool = MidTierEgoSuitPool
                .Select(DefDatabase<ThingDef>.GetNamedSilentFail)
                .Where(d => d != null)
                .ToList();
            List<ThingDef> weaponPool = MidTierEgoWeaponPool
                .Select(DefDatabase<ThingDef>.GetNamedSilentFail)
                .Where(d => d != null)
                .ToList();

            PawnKindDef baseKind = PawnKindDefOf.SpaceRefugee ?? PawnKindDefOf.Colonist;
            for (int i = 0; i < 5; i++)
            {
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    baseKind,
                    hostileFaction,
                    PawnGenerationContext.NonPlayer,
                    map.Tile,
                    forceGenerateNewPawn: true,
                    canGeneratePawnRelations: false,
                    fixedBiologicalAge: Rand.Range(22f, 38f)));

                GenStep_AbandonedBranchEntry.StripGeneratedGear(pawn);
                GenStep_AbandonedBranchEntry.EquipMaddenedEmployee(pawn, suitPool, weaponPool);
                ConfigureMidTierEmployeeStatus(pawn);
                bool fleeMode = i >= 3;
                HediffComp_BranchMadness madness = GenStep_AbandonedBranchEntry.ApplyDoomedBranchStaffStatus(pawn, fleeMode);

                IntVec3 spawnCell = candidateCells.RandomElement();
                GenSpawn.Spawn(pawn, spawnCell, map);
                madness?.ApplyMadnessNow();
            }
        }

        private static void ConfigureMidTierEmployeeStatus(Pawn pawn)
        {
            CompPawnStatus status = pawn?.GetComp<CompPawnStatus>();
            if (status == null)
            {
                return;
            }

            status.GetPawnStatusLevel(EPawnStatus.Fortitude).Status = Rand.RangeInclusive(48, 72);
            status.GetPawnStatusLevel(EPawnStatus.Prudence).Status = Rand.RangeInclusive(48, 72);
            status.GetPawnStatusLevel(EPawnStatus.Temperance).Status = Rand.RangeInclusive(48, 72);
            status.GetPawnStatusLevel(EPawnStatus.Justice).Status = Rand.RangeInclusive(48, 72);
            status.SetPawnStatusEnabled(true);
        }
    }
}
