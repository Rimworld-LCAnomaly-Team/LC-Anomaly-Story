using System.Collections.Generic;
using System.Linq;
using LCAnomalyStory.Defs;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace LCAnomalyStory.Sites
{
    /// <summary>
    /// T4 旧日核心圣所遗迹生成器（43×51 纵向殿堂圣所布局，Phase 5 可选终局挑战）：
    /// 由南至北依次贯穿：
    /// 厅 I 陨落先遣前庭（列柱残骸） → 厅 II 六收容室中殿回廊 → 厅 III 熔炉决战大殿（ALEPH 与白昼收尾人游弋） → 厅 IV 北翼内圣所金库（三级警报峰值 100）。
    /// </summary>
    public class GenStep_AbyssalOriginBranch : GenStep
    {
        private const int T4Width = 43;
        private const int T4Height = 51;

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

            CellRect rect = GenStep_AbandonedBranchEntry.FindFacilityRect(map, T4Width, T4Height);
            List<CellRect> usedRects = MapGenerator.GetOrGenerateVar<List<CellRect>>("UsedRects");
            usedRects.Add(rect);
            MapGenerator.SetVar("RectOfInterest", rect);

            int cx = rect.minX + T4Width / 2;
            int zHall1 = rect.minZ + 10;
            int zHall2 = rect.minZ + 25;
            int zSanctumOuter = rect.maxZ - 11;
            int zSanctumInner = rect.maxZ - 8;

            GenStep_AbandonedBranchEntry.PrepareBaseFootprint(map, rect, c =>
                (c.z >= zSanctumInner && c.x >= cx - 7 && c.x <= cx + 7)
                || (c.x >= cx - 2 && c.x <= cx + 2 && c.z < zSanctumInner));

            var blocked = new HashSet<IntVec3>();
            GenStep_AbandonedBranchEntry.DrawPerimeterWalls(
                map,
                rect,
                blocked,
                c => c.z == rect.minZ && c.x == cx,
                c => c.z != rect.minZ && Rand.Chance(0.08f));

            // Hall I -> Hall II divider
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, rect.minX + 1, rect.maxX - 1, zHall1, blocked,
                x => x == cx);

            // Hall II Six-Cell Containment Nave (West 3 cells + East 3 cells flanking central nave)
            GenStep_AbandonedBranchEntry.DrawVerticalPartition(map, rect.minX + 12, zHall1 + 1, zHall2 - 1, blocked,
                z => z == zHall1 + 2 || z == zHall1 + 7 || z == zHall1 + 12);
            GenStep_AbandonedBranchEntry.DrawVerticalPartition(map, rect.maxX - 12, zHall1 + 1, zHall2 - 1, blocked,
                z => z == zHall1 + 2 || z == zHall1 + 7 || z == zHall1 + 12);
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, rect.minX + 1, rect.minX + 11, zHall1 + 5, blocked);
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, rect.minX + 1, rect.minX + 11, zHall1 + 10, blocked);
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, rect.maxX - 11, rect.maxX - 1, zHall1 + 5, blocked);
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, rect.maxX - 11, rect.maxX - 1, zHall1 + 10, blocked);

            // Hall II -> Hall III Crucible Arena divider
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, rect.minX + 1, rect.maxX - 1, zHall2, blocked,
                x => x == cx);

            // Hall IV Inner Sanctum triple-door gate
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, rect.minX + 1, rect.maxX - 1, zSanctumOuter, blocked,
                x => x == cx || x == cx - 8 || x == cx + 8);
            GenStep_AbandonedBranchEntry.DrawHorizontalPartition(map, cx - 7, cx + 7, zSanctumInner, blocked,
                x => x == cx);
            GenStep_AbandonedBranchEntry.DrawVerticalPartition(map, cx - 7, zSanctumOuter + 1, rect.maxZ - 1, blocked,
                z => z == rect.maxZ - 4);
            GenStep_AbandonedBranchEntry.DrawVerticalPartition(map, cx + 7, zSanctumOuter + 1, rect.maxZ - 1, blocked,
                z => z == rect.maxZ - 4);

            var occupied = new HashSet<IntVec3>(blocked);
            SpawnTier4PropsAndRelics(map, rect, cx, zHall1, zHall2, zSanctumOuter, occupied);

            var interiorWalkable = GenStep_AbandonedBranchEntry.CollectWalkableCells(map, rect.ContractedBy(1), blocked);
            GenStep_AbandonedBranchEntry.ScatterInteriorFilth(map, interiorWalkable, 54);

            var arenaCells = interiorWalkable.Where(c => c.z > zHall2).ToList();
            List<IntVec3> deepTarget = arenaCells.Count > 0 ? arenaCells : interiorWalkable;

            GenStep_AbandonedBranchEntry.SpawnRoamingEntities(map, rect, zSanctumOuter, deepTarget, ApexAlephPool, count: 2);
            GenStep_AbandonedBranchEntry.SpawnRoamingEntities(map, rect, zSanctumOuter, deepTarget, ApexWawPool, count: 1);
            GenStep_AbandonedBranchEntry.SpawnPeccatula(map, rect, interiorWalkable);

            int fixerCount = SpawnOptionalWhiteFixers(map, rect, zSanctumOuter, deepTarget);
            int extraElites = fixerCount > 0 ? 0 : 2;
            GenStep_AbandonedBranchEntry.SpawnTieredMaddenedEmployees(
                map,
                interiorWalkable,
                totalCount: 6 + extraElites,
                fleeCount: 1,
                ApexEgoSuitPool,
                ApexEgoWeaponPool,
                minStat: 95,
                maxStat: 120);
            GenStep_AbandonedBranchEntry.SpawnMaddenedClerks(map, interiorWalkable, totalClerks: 2, fleeCount: 2);
            GenStep_AbandonedBranchEntry.SpawnRuinedCorpses(map, interiorWalkable);

            IntVec3 mainEntranceDoor = new IntVec3(cx, 0, rect.minZ);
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

        private static void SpawnTier4PropsAndRelics(
            Map map,
            CellRect rect,
            int cx,
            int zHall1,
            int zHall2,
            int zSanctumOuter,
            HashSet<IntVec3> occupied)
        {
            // Hall I Fallen Vanguard Foyer
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx - 5, 0, rect.minZ + 4), "Column", Rot4.North, occupied, out _);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx + 5, 0, rect.minZ + 4), "Column", Rot4.North, occupied, out _);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx - 5, 0, rect.minZ + 7), "Column", Rot4.North, occupied, out _);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx + 5, 0, rect.minZ + 7), "Column", Rot4.North, occupied, out _);
            GenStep_AbandonedBranchEntry.TryPlaceFieldLog(map, new IntVec3(cx + 3, 0, rect.minZ + 3), 4, occupied);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx - 3, 0, rect.minZ + 3), "StandingLamp", Rot4.North, occupied, out _);

            // Hall II Six Containment Cells
            int[] cellZ = { zHall1 + 2, zHall1 + 7, zHall1 + 12 };
            for (int i = 0; i < cellZ.Length; i++)
            {
                GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.minX + 3, 0, cellZ[i]), "LC_ContainmentTerminal", Rot4.North, occupied, out _, damaged: true);
                GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.maxX - 3, 0, cellZ[i]), "LC_ContainmentTerminal", Rot4.North, occupied, out _, damaged: true);
            }

            // Hall III Crucible Arena & Corner Alcoves
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.minX + 5, 0, zSanctumOuter - 4), "EnkephalinGeneratorAdvanced", Rot4.North, occupied, out _, damaged: true);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.maxX - 5, 0, zSanctumOuter - 4), "EnkephalinGeneratorECO", Rot4.North, occupied, out _, damaged: true);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(rect.minX + 5, 0, zHall2 + 4), "LC_UniversalBench", Rot4.North, occupied, out _, damaged: true);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx - 6, 0, zHall2 + 7), "Column", Rot4.North, occupied, out _);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx + 6, 0, zHall2 + 7), "Column", Rot4.North, occupied, out _);
            GenStep_AbandonedBranchEntry.TryDropStackNear(map, new IntVec3(rect.minX + 6, 0, zHall2 + 6), ThingDefOf.Steel, 90);
            GenStep_AbandonedBranchEntry.TryDropStackNear(map, new IntVec3(rect.maxX - 6, 0, zHall2 + 6), DefDatabase<ThingDef>.GetNamedSilentFail("EnkephalinBox"), 32);
            GenStep_AbandonedBranchEntry.TryDropStackNear(map, new IntVec3(rect.maxX - 6, 0, zHall2 + 4), DefDatabase<ThingDef>.GetNamedSilentFail("EnkephalinModule"), 4);
            GenStep_AbandonedBranchEntry.TryDropStackNear(map, new IntVec3(rect.maxX - 6, 0, zSanctumOuter - 7), DefDatabase<ThingDef>.GetNamedSilentFail("KCorpAmpoule"), 2);

            // Hall IV Inner Sanctum
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx - 4, 0, rect.maxZ - 4), "Column", Rot4.North, occupied, out _);
            GenStep_AbandonedBranchEntry.TryPlaceProp(map, new IntVec3(cx + 4, 0, rect.maxZ - 4), "Column", Rot4.North, occupied, out _);
            GenStep_AbandonedBranchEntry.TryPlaceCustomThing(map, StoryThingDefOf.LCStory_BranchOriginLightVault, new IntVec3(cx, 0, rect.maxZ - 4), Rot4.North, false, occupied);
        }

        private static int SpawnOptionalWhiteFixers(Map map, CellRect rect, int zSanctumOuter, List<IntVec3> candidateCells)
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
                IntVec3 defendPoint = new IntVec3(rect.CenterCell.x, 0, (zSanctumOuter - 10 + rect.maxZ) / 2);
                LordMaker.MakeNewLord(hostileFaction, new LordJob_DefendPoint(defendPoint, 14f, 22f), map, lordPawns);
            }

            return lordPawns.Count;
        }
    }
}
