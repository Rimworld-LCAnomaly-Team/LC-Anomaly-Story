using System;
using System.Collections.Generic;
using System.Linq;
using LCAnomalyCore.Buildings;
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
    /// T1 废弃 L 社外围支部遗址（入口层）复杂全封闭 4 层探索地图生成器：
    /// 1. 45×39 外墙 100% 完好无破口，仅南侧正门设有单一入口，并在门外预留整洁接驳区；
    /// 2. 4 层约 20 间内部舱室（门厅、宿舍、食堂、医务室、副发电机、中层生产车间、主控室、Cogito实验室与北翼深层收容区）；
    /// 3. 主控终端、生产工作台与 Cogito 休眠罐位于中段及以上区域，固定一罪与百善蛋位于北翼深层紧急收容舱；
    /// 4. 2~3 只非罪种低阶出逃 TETH 异想体（已移除虚空之梦，击杀不化蛋）在深中层游荡；
    /// 5. 固定 6 只游荡罪种（击杀不化蛋）；
    /// 6. 5 名发疯低级（&lt;3级）员工与 6 名慌乱/发疯文职（倒地即死且死亡销毁装备）；
    /// 7. 8~12 具无战利品前任人员遗骸与血迹瓦砾分布各层。
    /// </summary>
    public class GenStep_AbandonedBranchEntry : GenStep
    {
        internal const int FacilityWidth = 45;
        internal const int FacilityHeight = 39;

        // Non-SevenSin TETH roaming abnormalities (VoidDream removed)
        private static readonly string[] RoamingNonSinAbnormalityPool =
        {
            "FragmentOfTheUniverse",
            "Ppodae",
            "MeatLanternEscaped"
        };

        // Peccatula (罪种) pool replacing Clerks
        private static readonly string[] PeccatulumPool =
        {
            "GluttonyEntity",
            "LustEntity",
            "MelancholyEntity",
            "PrideEntity",
            "SlothEntity",
            "WrathEntity"
        };

        private static readonly string[] LowTierEgoSuitPool =
        {
            "Apparel_OneSinSuit",
            "Apparel_FairyFestivalSuit",
            "Apparel_WellCheersSuit",
            "Apparel_MeatLanternSuit"
        };

        private static readonly string[] LowTierEgoWeaponPool =
        {
            "EgoWeapon_OneSin",
            "EgoWeapon_FairyFestival",
            "EgoWeapon_WellCheers"
        };

        public override int SeedPart => 17051944;

        public override void Generate(Map map, GenStepParams parms)
        {
            if (map == null)
            {
                return;
            }

            CellRect rect = FindFacilityRect(map);
            List<CellRect> usedRects = MapGenerator.GetOrGenerateVar<List<CellRect>>("UsedRects");
            usedRects.Add(rect);
            MapGenerator.SetVar("RectOfInterest", rect);

            int zL1 = rect.minZ + 8;
            int zL2 = rect.minZ + 18;
            int zL3 = rect.minZ + 29;

            ClearAndPrepareFootprint(map, rect, zL1, zL2, zL3);
            BuildFourLayerArchitecture(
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

            SpawnPropsRelicsAndOriginEgg(map, rect, zL1, zL2, zL3, structuralBlocked);

            var southMidCells = layer1Cells.Concat(layer2Cells).Concat(layer3Cells).ToList();
            var midDeepCells = layer3Cells.Concat(layer4Cells).ToList();
            var empCells = layer2Cells.Concat(layer3Cells).ToList();
            var allInteriorCells = southMidCells.Concat(layer4Cells).ToList();

            SpawnRoamingTethAbnormalities(map, rect, zL3, midDeepCells);
            SpawnPeccatula(map, rect, southMidCells);
            SpawnMaddenedEmployees(map, empCells);
            SpawnMaddenedClerks(map, southMidCells);
            SpawnRuinedCorpses(map, allInteriorCells);

            IntVec3 mainEntranceDoor = new IntVec3(rect.minX + 22, 0, rect.minZ);
            IntVec3 entranceSpawnCell = new IntVec3(mainEntranceDoor.x, 0, Mathf.Max(3, rect.minZ - 5));
            PrepareSouthEntranceStagingArea(map, rect, mainEntranceDoor, entranceSpawnCell);
            map.GetComponent<MapComponent_AbandonedBranchSite>()?.Configure(rect, mainEntranceDoor, entranceSpawnCell);

            if (map.fogGrid != null)
            {
                map.fogGrid.Refog(rect.ContractedBy(1));
            }
        }

        internal static CellRect FindFacilityRect(Map map)
        {
            return FindFacilityRect(map, FacilityWidth, FacilityHeight);
        }

        internal static CellRect FindFacilityRect(Map map, int width, int height)
        {
            IntVec3 center = map.Center;
            int halfW = width / 2;
            int halfH = height / 2;
            for (int radius = 0; radius <= 32; radius += 4)
            {
                IntVec3 candidateCenter = radius == 0
                    ? center
                    : new IntVec3(
                        Mathf.Clamp(center.x + Rand.RangeInclusive(-radius, radius), halfW + 10, map.Size.x - halfW - 10),
                        0,
                        Mathf.Clamp(center.z + Rand.RangeInclusive(-radius, radius), halfH + 10, map.Size.z - halfH - 10));

                CellRect candidate = CellRect.CenteredOn(candidateCenter, width, height).ClipInsideMap(map);
                if (candidate.Width < width || candidate.Height < height)
                {
                    continue;
                }

                bool blocked = false;
                foreach (IntVec3 c in candidate)
                {
                    TerrainDef terrain = c.GetTerrain(map);
                    if (terrain != null && (terrain.IsWater || !terrain.affordances.Contains(TerrainAffordanceDefOf.Heavy)))
                    {
                        blocked = true;
                        break;
                    }
                }
                if (!blocked)
                {
                    return candidate;
                }
            }

            return CellRect.CenteredOn(center, width, height).ClipInsideMap(map);
        }

        internal static void PrepareBaseFootprint(Map map, CellRect rect, System.Func<IntVec3, bool> sterilePredicate = null)
        {
            TerrainDef baseFloor = DefDatabase<TerrainDef>.GetNamedSilentFail("LC_HoldingPlatformPlate")
                ?? TerrainDefOf.MetalTile;
            TerrainDef sterileFloor = DefDatabase<TerrainDef>.GetNamedSilentFail("SterileTile")
                ?? baseFloor;

            foreach (IntVec3 c in rect)
            {
                if (!c.InBounds(map))
                {
                    continue;
                }

                List<Thing> things = c.GetThingList(map);
                for (int i = things.Count - 1; i >= 0; i--)
                {
                    Thing t = things[i];
                    if (t != null && !(t is Pawn))
                    {
                        t.Destroy(DestroyMode.Vanish);
                    }
                }

                TerrainDef curTerrain = c.GetTerrain(map);
                if (curTerrain != null && (curTerrain.IsWater || !curTerrain.affordances.Contains(TerrainAffordanceDefOf.Heavy)))
                {
                    map.terrainGrid.SetTerrain(c, TerrainDefOf.Concrete);
                }

                bool isSterile = sterilePredicate != null && sterilePredicate(c);
                map.terrainGrid.SetTerrain(c, isSterile ? sterileFloor : baseFloor);
                map.roofGrid.SetRoof(c, RoofDefOf.RoofConstructed);
            }
        }

        internal static void ClearAndPrepareFootprint(Map map, CellRect rect, int zL1, int zL2, int zL3)
        {
            PrepareBaseFootprint(map, rect, c =>
                (c.z > zL1 && c.z < zL2 && c.x > rect.minX + 26 && c.x < rect.minX + 35)
                || (c.z > zL2 && c.z < zL3 && c.x > rect.minX + 30 && c.x < rect.maxX));
        }

        internal static void BuildFourLayerArchitecture(
            Map map,
            CellRect rect,
            int zL1,
            int zL2,
            int zL3,
            out HashSet<IntVec3> structuralBlocked,
            out List<IntVec3> layer1Cells,
            out List<IntVec3> layer2Cells,
            out List<IntVec3> layer3Cells,
            out List<IntVec3> layer4Cells)
        {
            structuralBlocked = new HashSet<IntVec3>();
            layer1Cells = new List<IntVec3>();
            layer2Cells = new List<IntVec3>();
            layer3Cells = new List<IntVec3>();
            layer4Cells = new List<IntVec3>();

            int cx = rect.minX + 22;
            int xMidW = rect.minX + 9;
            int xSpineL = rect.minX + 18;
            int xSpineR = rect.minX + 26;
            int xMidE = rect.minX + 35;

            int zAirlock = rect.minZ + 4;
            int xL3SplitW = rect.minX + 14;
            int xL3SplitE = rect.minX + 30;

            int xD1 = rect.minX + 10;
            int xD2 = rect.minX + 18;
            int xD3 = rect.minX + 26;
            int xD4 = rect.minX + 34;
            int zDeepVaultGate = zL3 + 3;

            // Only ONE door on the entire outer perimeter: South main entrance
            IntVec3 mainEntranceDoor = new IntVec3(cx, 0, rect.minZ);

            var interiorDoors = new HashSet<IntVec3>
            {
                // Layer 1 doors
                new IntVec3(cx, 0, zAirlock),
                new IntVec3(cx, 0, zL1),
                new IntVec3(xSpineL, 0, rect.minZ + 6),
                new IntVec3(xSpineR, 0, rect.minZ + 6),
                new IntVec3(xMidW, 0, rect.minZ + 3),
                new IntVec3(xMidE, 0, rect.minZ + 3),
                new IntVec3(rect.minX + 13, 0, zL1),

                // Layer 2 doors
                new IntVec3(xSpineL, 0, zL1 + 5),
                new IntVec3(xSpineR, 0, zL1 + 5),
                new IntVec3(xMidW, 0, zL1 + 5),
                new IntVec3(xMidE, 0, zL1 + 5),
                new IntVec3(rect.minX + 5, 0, zL2),
                new IntVec3(cx, 0, zL2),

                // Layer 3 mid-depth core bulkhead doors
                new IntVec3(xL3SplitW, 0, zL2 + 5),
                new IntVec3(xL3SplitE, 0, zL2 + 5),

                // Layer 4 deep containment doors
                new IntVec3(rect.minX + 6, 0, zL3),
                new IntVec3(cx, 0, zL3),
                new IntVec3(rect.maxX - 6, 0, zL3),
                new IntVec3(xD1, 0, zL3 + 4),
                new IntVec3(xD4, 0, zL3 + 4),
                new IntVec3(cx, 0, zDeepVaultGate)
            };

            // Breached gaps strictly on INTERIOR containment cell partitions (NEVER outer walls)
            var interiorBreaches = new HashSet<IntVec3>
            {
                new IntVec3(rect.minX + 14, 0, zL3),
                new IntVec3(rect.minX + 15, 0, zL3),
                new IntVec3(xD2, 0, zL3 + 5),
                new IntVec3(xD2, 0, zL3 + 6),
                new IntVec3(rect.maxX - 14, 0, zL3),
                new IntVec3(rect.maxX - 15, 0, zL3),
                new IntVec3(xD3, 0, zL3 + 5),
                new IntVec3(xD3, 0, zL3 + 6)
            };

            foreach (IntVec3 c in rect)
            {
                bool onOuterBorder = c.x == rect.minX || c.x == rect.maxX || c.z == rect.minZ || c.z == rect.maxZ;
                if (onOuterBorder)
                {
                    if (c == mainEntranceDoor)
                    {
                        PlaceDoor(map, c);
                    }
                    else
                    {
                        // Outer walls are 100% intact, full HP, zero breaches
                        PlaceWall(map, c, damaged: false);
                    }
                    structuralBlocked.Add(c);
                    continue;
                }

                bool isHorizontalLayerWall = c.z == zL1 || c.z == zL2 || c.z == zL3;
                bool isL1Partition = c.z > rect.minZ && c.z < zL1
                    && (c.x == xMidW || c.x == xSpineL || c.x == xSpineR || c.x == xMidE || (c.z == zAirlock && c.x > xSpineL && c.x < xSpineR));
                bool isL2Partition = c.z > zL1 && c.z < zL2
                    && (c.x == xMidW || c.x == xSpineL || c.x == xSpineR || c.x == xMidE);
                bool isL3Partition = c.z > zL2 && c.z < zL3
                    && (c.x == xL3SplitW || c.x == xL3SplitE);
                bool isL4Partition = c.z > zL3 && c.z < rect.maxZ
                    && (c.x == xD1 || c.x == xD2 || c.x == xD3 || c.x == xD4 || (c.z == zDeepVaultGate && c.x > xD2 && c.x < xD3));

                if (!(isHorizontalLayerWall || isL1Partition || isL2Partition || isL3Partition || isL4Partition))
                {
                    continue;
                }

                if (interiorDoors.Contains(c))
                {
                    PlaceDoor(map, c);
                    structuralBlocked.Add(c);
                    continue;
                }

                if (interiorBreaches.Contains(c))
                {
                    TrySpawnFilth(map, c, RimWorld.ThingDefOf.Filth_RubbleBuilding);
                    structuralBlocked.Add(c);
                    continue;
                }

                bool damageInterior = c.z >= zL3 && Rand.Chance(0.28f);
                PlaceWall(map, c, damageInterior);
                structuralBlocked.Add(c);
            }

            foreach (IntVec3 c in rect)
            {
                if (structuralBlocked.Contains(c) || !c.Standable(map) || c.GetEdifice(map) != null)
                {
                    continue;
                }

                if (c.z < zL1)
                {
                    layer1Cells.Add(c);
                }
                else if (c.z < zL2)
                {
                    layer2Cells.Add(c);
                }
                else if (c.z < zL3)
                {
                    layer3Cells.Add(c);
                }
                else
                {
                    layer4Cells.Add(c);
                }
            }

            List<IntVec3> allWalkable = layer1Cells.Concat(layer2Cells).Concat(layer3Cells).Concat(layer4Cells).ToList();
            for (int i = 0; i < 42 && allWalkable.Count > 0; i++)
            {
                IntVec3 c = allWalkable.RandomElement();
                ThingDef filth = Rand.Chance(0.55f) ? RimWorld.ThingDefOf.Filth_Blood : RimWorld.ThingDefOf.Filth_RubbleBuilding;
                TrySpawnFilth(map, c, filth);
            }
        }

        internal static void SpawnPropsRelicsAndOriginEgg(
            Map map,
            CellRect rect,
            int zL1,
            int zL2,
            int zL3,
            HashSet<IntVec3> occupied,
            int branchTier = 1)
        {
            int cx = rect.minX + 22;

            // === Layer 1 Props & Minor Salvage ===
            TryPlaceProp(map, new IntVec3(rect.minX + 4, 0, rect.minZ + 4), "Shelf", Rot4.North, occupied, out _);
            TryDropStackNear(map, new IntVec3(rect.minX + 4, 0, rect.minZ + 4), ThingDefOf.Silver, 45);
            TryPlaceProp(map, new IntVec3(rect.minX + 13, 0, rect.minZ + 4), "Table1x2c", Rot4.East, occupied, out _);
            TryPlaceProp(map, new IntVec3(rect.minX + 13, 0, rect.minZ + 3), "DiningChair", Rot4.North, occupied, out _);
            TryPlaceProp(map, new IntVec3(cx - 2, 0, rect.minZ + 6), "StandingLamp", Rot4.South, occupied, out _);
            TryPlaceProp(map, new IntVec3(rect.minX + 30, 0, rect.minZ + 4), "Table1x2c", Rot4.North, occupied, out _);
            TryPlaceProp(map, new IntVec3(rect.maxX - 4, 0, rect.minZ + 4), "Shelf", Rot4.West, occupied, out _);
            TryDropStackNear(map, new IntVec3(rect.maxX - 4, 0, rect.minZ + 4), ThingDefOf.MealSurvivalPack, 4);

            // === Layer 2 Dormitory, Mess, Clinic & Auxiliary Storage ===
            TryPlaceProp(map, new IntVec3(rect.minX + 3, 0, zL1 + 3), "Bed", Rot4.East, occupied, out _);
            TryPlaceProp(map, new IntVec3(rect.minX + 3, 0, zL1 + 6), "Bed", Rot4.East, occupied, out _);
            TryPlaceProp(map, new IntVec3(rect.minX + 13, 0, zL1 + 5), "Table1x2c", Rot4.North, occupied, out _);
            TryPlaceProp(map, new IntVec3(rect.minX + 13, 0, zL1 + 4), "DiningChair", Rot4.North, occupied, out _);
            TryPlaceProp(map, new IntVec3(cx + 2, 0, zL1 + 5), "StandingLamp", Rot4.South, occupied, out _);
            TryPlaceProp(map, new IntVec3(rect.minX + 30, 0, zL1 + 3), "Bed", Rot4.North, occupied, out _);
            TryPlaceProp(map, new IntVec3(rect.minX + 30, 0, zL1 + 7), "Bed", Rot4.South, occupied, out _);
            TryDropStackNear(map, new IntVec3(rect.minX + 31, 0, zL1 + 5), RimWorld.ThingDefOf.MedicineIndustrial, 2);
            TryPlaceProp(map, new IntVec3(rect.maxX - 4, 0, zL1 + 4), "Shelf", Rot4.West, occupied, out _);
            TryDropStackNear(map, new IntVec3(rect.maxX - 4, 0, zL1 + 4), ThingDefOf.Steel, 35);
            TryDropStackNear(map, new IntVec3(rect.maxX - 4, 0, zL1 + 6), RimWorld.ThingDefOf.ComponentIndustrial, 2);

            // === Layer 3 Mid-Depth Core Exploration Sector ===
            // West Mid-Core: Branch Control Command Room (Main Terminal or Backup Terminal)
            IntVec3 mainTerminalPos = new IntVec3(rect.minX + 7, 0, zL2 + 5);
            if (branchTier <= 1)
            {
                TryPlaceCustomThing(map, StoryThingDefOf.LCStory_BranchMainTerminal, mainTerminalPos, Rot4.North, false, occupied);
            }
            else
            {
                TryPlaceProp(map, mainTerminalPos, "MultiAnalyzer", Rot4.North, occupied, out _, damaged: true);
            }
            TryPlaceProp(map, new IntVec3(rect.minX + 4, 0, zL2 + 2), "Table1x2c", Rot4.North, occupied, out _);
            TryPlaceProp(map, new IntVec3(rect.minX + 4, 0, zL2 + 3), "DiningChair", Rot4.South, occupied, out _);
            TryPlaceProp(map, new IntVec3(rect.minX + 10, 0, zL2 + 7), "StandingLamp", Rot4.South, occupied, out _);

            // Center Mid-Core: Production & Energy Bay (LC_UniversalBench + EnkephalinGenerator)
            TryPlaceProp(map, new IntVec3(cx - 3, 0, zL2 + 6), "LC_UniversalBench", Rot4.North, occupied, out _, damaged: true);
            string generatorDef = branchTier switch
            {
                2 => "EnkephalinGeneratorAdvanced",
                3 => "EnkephalinGeneratorECO",
                4 => "EnkephalinGeneratorAdvanced",
                _ => "EnkephalinGenerator"
            };
            TryPlaceProp(map, new IntVec3(cx + 3, 0, zL2 + 6), generatorDef, Rot4.North, occupied, out _, damaged: true);
            TryPlaceProp(map, new IntVec3(cx - 4, 0, zL2 + 3), "Shelf", Rot4.East, occupied, out _);
            int steelDrop = branchTier switch { 2 => 60, 3 => 75, 4 => 90, _ => 40 };
            TryDropStackNear(map, new IntVec3(cx - 3, 0, zL2 + 3), ThingDefOf.Steel, steelDrop);
            ThingDef peBoxDef = DefDatabase<ThingDef>.GetNamedSilentFail("EnkephalinBox");
            if (peBoxDef != null)
            {
                int peBoxDrop = branchTier switch { 2 => 14, 3 => 22, 4 => 32, _ => 6 };
                TryDropStackNear(map, new IntVec3(cx + 3, 0, zL2 + 3), peBoxDef, peBoxDrop);
            }
            if (branchTier >= 3)
            {
                TryDropStackNear(
                    map,
                    new IntVec3(cx + 1, 0, zL2 + 3),
                    DefDatabase<ThingDef>.GetNamedSilentFail("EnkephalinModule"),
                    branchTier >= 4 ? 4 : 2);
            }

            // East Mid-Core: Cogito Stasis Lab
            IntVec3 cogitoCachePos = new IntVec3(rect.maxX - 7, 0, zL2 + 5);
            if (branchTier <= 1)
            {
                TryPlaceCustomThing(map, StoryThingDefOf.LCStory_BranchCogitoCache, cogitoCachePos, Rot4.North, false, occupied);
            }
            else if (branchTier == 2)
            {
                TryDropStackNear(map, cogitoCachePos, DefDatabase<ThingDef>.GetNamedSilentFail("Cogito"), 2);
            }
            else if (branchTier == 3)
            {
                TryDropStackNear(map, cogitoCachePos, DefDatabase<ThingDef>.GetNamedSilentFail("Cogito"), 2);
                TryDropStackNear(map, new IntVec3(rect.maxX - 7, 0, zL2 + 3), DefDatabase<ThingDef>.GetNamedSilentFail("KCorpAmpoule"), 1);
            }
            else
            {
                TryPlaceProp(map, cogitoCachePos, "EnkephalinGeneratorECO", Rot4.North, occupied, out _, damaged: true);
                TryDropStackNear(map, new IntVec3(rect.maxX - 7, 0, zL2 + 3), DefDatabase<ThingDef>.GetNamedSilentFail("KCorpAmpoule"), 2);
            }
            TryPlaceProp(map, new IntVec3(rect.maxX - 4, 0, zL2 + 2), "Bed", Rot4.West, occupied, out _);
            TryPlaceProp(map, new IntVec3(rect.maxX - 10, 0, zL2 + 7), "StandingLamp", Rot4.South, occupied, out _);

            // === Layer 4 Deep North Containment Wing ===
            // West & East Deep Archive Alcoves
            TryPlaceProp(map, new IntVec3(rect.minX + 4, 0, zL3 + 6), "Shelf", Rot4.South, occupied, out _);
            TryDropStackNear(map, new IntVec3(rect.minX + 4, 0, zL3 + 6), RimWorld.ThingDefOf.ComponentIndustrial, branchTier >= 2 ? 4 : 2);
            TryPlaceProp(map, new IntVec3(rect.maxX - 4, 0, zL3 + 6), "Shelf", Rot4.South, occupied, out _);
            TryDropStackNear(map, new IntVec3(rect.maxX - 4, 0, zL3 + 6), RimWorld.ThingDefOf.MedicineIndustrial, branchTier >= 2 ? 4 : 2);

            // NW & NE Breached Side Containment Cells (damaged terminals)
            TryPlaceProp(map, new IntVec3(rect.minX + 14, 0, rect.maxZ - 2), "LC_ContainmentTerminal", Rot4.North, occupied, out _, damaged: true);
            TryPlaceProp(map, new IntVec3(rect.maxX - 14, 0, rect.maxZ - 2), "LC_ContainmentTerminal", Rot4.North, occupied, out _, damaged: true);

            // Layer 2/3 corridor field log terminal
            if (branchTier == 1)
            {
                TryPlaceFieldLog(map, new IntVec3(cx, 0, zL1 + 4), 1, occupied);
            }

            // Deep North-Center Emergency Cell 01
            TryPlaceProp(map, new IntVec3(cx - 2, 0, rect.maxZ - 2), "LC_ContainmentTerminal", Rot4.North, occupied, out _, damaged: true);
            IntVec3 vaultPos = new IntVec3(cx + 1, 0, rect.maxZ - 3);
            if (branchTier == 2)
            {
                TryPlaceCustomThing(map, StoryThingDefOf.LCStory_BranchDeepCoreVault, new IntVec3(cx + 1, 0, rect.maxZ - 4), Rot4.North, false, occupied);
            }
            else if (branchTier == 3)
            {
                TryPlaceCustomThing(map, StoryThingDefOf.LCStory_BranchEgoArmoryVault, new IntVec3(cx + 1, 0, rect.maxZ - 4), Rot4.North, false, occupied);
            }
            else if (branchTier >= 4)
            {
                TryPlaceCustomThing(map, StoryThingDefOf.LCStory_BranchOriginLightVault, new IntVec3(cx + 1, 0, rect.maxZ - 4), Rot4.North, false, occupied);
            }
            else
            {
                occupied.Add(vaultPos);
                ThingDef oneSinEggDef = DefDatabase<ThingDef>.GetNamedSilentFail("OneSinEgg");
                if (oneSinEggDef != null)
                {
                    Thing egg = ThingMaker.MakeThing(oneSinEggDef);
                    GenPlace.TryPlaceThing(egg, vaultPos, map, ThingPlaceMode.Direct);
                }
                else
                {
                    TryDropStackNear(map, vaultPos, ThingDefOf.Silver, 150);
                }
            }
        }

        internal static void PlaceWall(Map map, IntVec3 pos, bool damaged)
        {
            ThingDef wallDef = DefDatabase<ThingDef>.GetNamedSilentFail("LC_ContainmentWall") ?? ThingDefOf.Wall;
            ThingDef stuff = wallDef.MadeFromStuff ? (GenStuff.DefaultStuffFor(wallDef) ?? ThingDefOf.Steel) : null;
            Thing wall = ThingMaker.MakeThing(wallDef, stuff);
            if (damaged && wall.def.useHitPoints)
            {
                wall.HitPoints = Mathf.Max(40, Rand.RangeInclusive(wall.MaxHitPoints / 3, wall.MaxHitPoints * 3 / 4));
            }
            GenSpawn.Spawn(wall, pos, map);
        }

        internal static void PlaceDoor(Map map, IntVec3 pos)
        {
            ThingDef doorDef = DefDatabase<ThingDef>.GetNamedSilentFail("LC_ContainmentDoor") ?? ThingDefOf.Door;
            ThingDef stuff = doorDef.MadeFromStuff ? (GenStuff.DefaultStuffFor(doorDef) ?? ThingDefOf.Steel) : null;
            Thing door = ThingMaker.MakeThing(doorDef, stuff);
            if (door is Building_LCContainmentDoor lcDoor)
            {
                lcDoor.restrictToEmployees = false;
            }
            GenSpawn.Spawn(door, pos, map);
        }

        internal static bool TryPlaceProp(
            Map map,
            IntVec3 pos,
            string defName,
            Rot4 rot,
            HashSet<IntVec3> occupied,
            out Thing placed,
            bool damaged = false)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            placed = TryPlaceCustomThing(map, def, pos, rot, damaged, occupied);
            return placed != null;
        }

        internal static Thing TryPlaceCustomThing(
            Map map,
            ThingDef def,
            IntVec3 pos,
            Rot4 rot,
            bool damaged,
            HashSet<IntVec3> occupied)
        {
            if (def == null || !pos.InBounds(map))
            {
                return null;
            }

            if (!def.rotatable)
            {
                rot = def.defaultPlacingRot;
            }

            CellRect footprints = GenAdj.OccupiedRect(pos, rot, def.Size);
            foreach (IntVec3 c in footprints)
            {
                if (!c.InBounds(map) || occupied.Contains(c) || c.GetEdifice(map) != null)
                {
                    return null;
                }
            }

            ThingDef stuff = def.MadeFromStuff ? (GenStuff.DefaultStuffFor(def) ?? ThingDefOf.Steel) : null;
            Thing thing = ThingMaker.MakeThing(def, stuff);
            if (damaged && thing.def.useHitPoints)
            {
                thing.HitPoints = Mathf.Max(30, Rand.RangeInclusive(thing.MaxHitPoints * 2 / 5, thing.MaxHitPoints * 3 / 4));
            }

            Thing spawned = GenSpawn.Spawn(thing, pos, map, rot);
            foreach (IntVec3 c in footprints)
            {
                occupied.Add(c);
            }
            return spawned;
        }

        internal static void TryPlaceFieldLog(Map map, IntVec3 pos, int tier, HashSet<IntVec3> occupied)
        {
            Thing spawned = TryPlaceCustomThing(map, StoryThingDefOf.LCStory_BranchFieldLog, pos, Rot4.North, false, occupied);
            spawned?.TryGetComp<CompBranchFieldLog>()?.SetTier(tier);
        }

        internal static void TryDropStackNear(Map map, IntVec3 pos, ThingDef def, int count)
        {
            if (map == null || def == null || count <= 0 || !pos.InBounds(map))
            {
                return;
            }

            Thing item = ThingMaker.MakeThing(def);
            item.stackCount = Mathf.Min(count, item.def.stackLimit);
            GenPlace.TryPlaceThing(item, pos, map, ThingPlaceMode.Near);
        }

        private static void SpawnRoamingTethAbnormalities(Map map, CellRect rect, int zL3, List<IntVec3> candidateCells)
        {
            List<PawnKindDef> pool = RoamingNonSinAbnormalityPool
                .Select(DefDatabase<PawnKindDef>.GetNamedSilentFail)
                .Where(k => k != null)
                .ToList();
            if (pool.Count == 0 || candidateCells.Count == 0)
            {
                return;
            }

            Faction abnFaction = LCContainmentUtility.AbnormalityFaction;
            int count = Rand.RangeInclusive(2, 3);
            var lordPawns = new List<Pawn>();

            for (int i = 0; i < count; i++)
            {
                PawnKindDef kind = pool.RandomElement();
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

        internal static void SpawnRoamingEntities(
            Map map,
            CellRect rect,
            int zL3,
            List<IntVec3> candidateCells,
            IEnumerable<string> kindDefNames,
            int count,
            bool distinct = true)
        {
            List<PawnKindDef> pool = (kindDefNames ?? System.Array.Empty<string>())
                .Select(DefDatabase<PawnKindDef>.GetNamedSilentFail)
                .Where(k => k != null)
                .ToList();
            if (pool.Count == 0 || candidateCells.Count == 0 || count <= 0)
            {
                return;
            }

            pool.Shuffle();
            Faction abnFaction = LCContainmentUtility.AbnormalityFaction;
            var lordPawns = new List<Pawn>();

            for (int i = 0; i < count; i++)
            {
                PawnKindDef kind = distinct ? pool[i % pool.Count] : pool.RandomElement();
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

        internal static void SpawnTieredMaddenedEmployees(
            Map map,
            List<IntVec3> candidateCells,
            int totalCount,
            int fleeCount,
            IEnumerable<string> suitNames,
            IEnumerable<string> weaponNames,
            int minStat,
            int maxStat)
        {
            Faction hostileFaction = FindOrFallbackHostileFaction();
            if (hostileFaction == null || candidateCells.Count == 0 || totalCount <= 0)
            {
                return;
            }

            List<ThingDef> suitPool = (suitNames ?? System.Array.Empty<string>())
                .Select(DefDatabase<ThingDef>.GetNamedSilentFail)
                .Where(d => d != null)
                .ToList();
            List<ThingDef> weaponPool = (weaponNames ?? System.Array.Empty<string>())
                .Select(DefDatabase<ThingDef>.GetNamedSilentFail)
                .Where(d => d != null)
                .ToList();

            PawnKindDef baseKind = PawnKindDefOf.SpaceRefugee ?? PawnKindDefOf.Colonist;
            int chaseCount = System.Math.Max(0, totalCount - fleeCount);
            for (int i = 0; i < totalCount; i++)
            {
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    baseKind,
                    hostileFaction,
                    PawnGenerationContext.NonPlayer,
                    map.Tile,
                    forceGenerateNewPawn: true,
                    canGeneratePawnRelations: false,
                    fixedBiologicalAge: Rand.Range(22f, 40f)));

                StripGeneratedGear(pawn);
                EquipMaddenedEmployee(pawn, suitPool, weaponPool);
                CompPawnStatus status = pawn?.GetComp<CompPawnStatus>();
                if (status != null)
                {
                    status.GetPawnStatusLevel(EPawnStatus.Fortitude).Status = Rand.RangeInclusive(minStat, maxStat);
                    status.GetPawnStatusLevel(EPawnStatus.Prudence).Status = Rand.RangeInclusive(minStat, maxStat);
                    status.GetPawnStatusLevel(EPawnStatus.Temperance).Status = Rand.RangeInclusive(minStat, maxStat);
                    status.GetPawnStatusLevel(EPawnStatus.Justice).Status = Rand.RangeInclusive(minStat, maxStat);
                    status.SetPawnStatusEnabled(true);
                }

                bool fleeMode = i >= chaseCount;
                HediffComp_BranchMadness madness = ApplyDoomedBranchStaffStatus(pawn, fleeMode);
                IntVec3 spawnCell = candidateCells.RandomElement();
                GenSpawn.Spawn(pawn, spawnCell, map);
                madness?.ApplyMadnessNow();
            }
        }

        internal static void SpawnPeccatula(Map map, CellRect rect, List<IntVec3> candidateCells)
        {
            List<PawnKindDef> pool = PeccatulumPool
                .Select(DefDatabase<PawnKindDef>.GetNamedSilentFail)
                .Where(k => k != null)
                .ToList();
            if (pool.Count == 0 || candidateCells.Count == 0)
            {
                return;
            }

            pool.Shuffle();
            Faction abnFaction = LCContainmentUtility.AbnormalityFaction;
            const int count = 6;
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
                LordMaker.MakeNewLord(abnFaction, new LordJob_DefendPoint(rect.CenterCell, 20f, 30f), map, lordPawns);
            }
        }

        internal static Faction FindOrFallbackHostileFaction()
        {
            Faction ancientHostile = Find.FactionManager.FirstFactionOfDef(FactionDefOf.AncientsHostile);
            if (ancientHostile != null && ancientHostile.HostileTo(Faction.OfPlayer))
            {
                return ancientHostile;
            }

            return Find.FactionManager.AllFactionsListForReading
                .FirstOrDefault(f => f != null && !f.IsPlayer && !f.defeated && f.HostileTo(Faction.OfPlayer) && f.def.humanlikeFaction);
        }

        private static void SpawnMaddenedEmployees(Map map, List<IntVec3> candidateCells)
        {
            Faction hostileFaction = FindOrFallbackHostileFaction();
            if (hostileFaction == null || candidateCells.Count == 0)
            {
                return;
            }

            List<ThingDef> suitPool = LowTierEgoSuitPool
                .Select(DefDatabase<ThingDef>.GetNamedSilentFail)
                .Where(d => d != null)
                .ToList();
            List<ThingDef> weaponPool = LowTierEgoWeaponPool
                .Select(DefDatabase<ThingDef>.GetNamedSilentFail)
                .Where(d => d != null)
                .ToList();

            PawnKindDef baseKind = PawnKindDefOf.SpaceRefugee ?? PawnKindDefOf.Colonist;
            // No group Lord assigned: 5 employees run their own BerserkPermanent (3) / PanicFlee (2) madness independently
            for (int i = 0; i < 5; i++)
            {
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    baseKind,
                    hostileFaction,
                    PawnGenerationContext.NonPlayer,
                    map.Tile,
                    forceGenerateNewPawn: true,
                    canGeneratePawnRelations: false,
                    fixedBiologicalAge: Rand.Range(20f, 36f)));

                StripGeneratedGear(pawn);
                EquipMaddenedEmployee(pawn, suitPool, weaponPool);
                ConfigureLowTierEmployeeStatus(pawn);
                bool fleeMode = i >= 3;
                HediffComp_BranchMadness madness = ApplyDoomedBranchStaffStatus(pawn, fleeMode);

                IntVec3 spawnCell = candidateCells.RandomElement();
                GenSpawn.Spawn(pawn, spawnCell, map);
                madness?.ApplyMadnessNow();
            }
        }

        internal static void SpawnMaddenedClerks(Map map, List<IntVec3> candidateCells, int totalClerks = 6, int fleeCount = 4)
        {
            Faction hostileFaction = FindOrFallbackHostileFaction();
            if (hostileFaction == null || candidateCells.Count == 0)
            {
                return;
            }

            PawnKindDef baseKind = PawnKindDefOf.SpaceRefugee ?? PawnKindDefOf.Colonist;
            ThingDef shirtDef = DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_CollarShirt");
            ThingDef pantsDef = DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_Pants");
            ThingDef jacketDef = DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_Jacket");
            ThingDef pistolDef = DefDatabase<ThingDef>.GetNamedSilentFail("Gun_Autopistol");
            ThingDef revolverDef = DefDatabase<ThingDef>.GetNamedSilentFail("Gun_Revolver");
            ThingDef knifeDef = DefDatabase<ThingDef>.GetNamedSilentFail("MeleeWeapon_Knife");

            // Clerks: PanicFlee + BerserkPermanent, poor gear, instant death on down & zero gear drops
            for (int i = 0; i < totalClerks; i++)
            {
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    baseKind,
                    hostileFaction,
                    PawnGenerationContext.NonPlayer,
                    map.Tile,
                    forceGenerateNewPawn: true,
                    canGeneratePawnRelations: false,
                    fixedBiologicalAge: Rand.Range(20f, 44f)));

                StripGeneratedGear(pawn);
                TryWearCloth(pawn, shirtDef, new Color(0.88f, 0.90f, 0.93f));
                TryWearCloth(pawn, pantsDef, new Color(0.18f, 0.19f, 0.22f));
                TryWearCloth(pawn, jacketDef, new Color(0.20f, 0.24f, 0.30f));

                ThingDef weaponDef = (i % 2 == 0 ? pistolDef : revolverDef) ?? pistolDef ?? revolverDef ?? knifeDef;
                if (weaponDef != null && pawn.equipment != null)
                {
                    ThingDef stuff = weaponDef.MadeFromStuff ? (GenStuff.DefaultStuffFor(weaponDef) ?? ThingDefOf.Steel) : null;
                    if (ThingMaker.MakeThing(weaponDef, stuff) is ThingWithComps weapon)
                    {
                        weapon.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Poor, ArtGenerationContext.Outsider);
                        pawn.equipment.AddEquipment(weapon);
                    }
                }

                bool fleeMode = i < fleeCount;
                HediffComp_BranchMadness madness = ApplyDoomedBranchStaffStatus(pawn, fleeMode);

                IntVec3 spawnCell = candidateCells.RandomElement();
                GenSpawn.Spawn(pawn, spawnCell, map);
                madness?.ApplyMadnessNow();
            }
        }

        internal static void PrepareSouthEntranceStagingArea(
            Map map,
            CellRect facilityRect,
            IntVec3 mainEntranceDoor,
            IntVec3 entranceSpawnCell)
        {
            int minZ = Mathf.Max(1, Mathf.Min(entranceSpawnCell.z - 3, facilityRect.minZ - 8));
            int maxZ = facilityRect.minZ - 1;
            if (maxZ < minZ)
            {
                return;
            }

            CellRect apron = CellRect.FromLimits(
                mainEntranceDoor.x - 4,
                minZ,
                mainEntranceDoor.x + 4,
                maxZ).ClipInsideMap(map);

            foreach (IntVec3 c in apron)
            {
                if (!c.InBounds(map) || facilityRect.Contains(c))
                {
                    continue;
                }

                List<Thing> things = c.GetThingList(map);
                for (int i = things.Count - 1; i >= 0; i--)
                {
                    Thing t = things[i];
                    if (t != null && !(t is Pawn))
                    {
                        t.Destroy(DestroyMode.Vanish);
                    }
                }

                if (map.roofGrid != null)
                {
                    map.roofGrid.SetRoof(c, null);
                }

                TerrainDef curTerrain = c.GetTerrain(map);
                bool onWalkway = Mathf.Abs(c.x - mainEntranceDoor.x) <= 1;
                if (onWalkway || (curTerrain != null && (curTerrain.IsWater || !curTerrain.affordances.Contains(TerrainAffordanceDefOf.Heavy))))
                {
                    map.terrainGrid.SetTerrain(c, TerrainDefOf.Concrete);
                }
            }
        }

        internal static void SpawnRuinedCorpses(Map map, List<IntVec3> candidateCells)
        {
            int corpseCount = Rand.RangeInclusive(8, 12);
            PawnKindDef baseKind = PawnKindDefOf.SpaceRefugee ?? PawnKindDefOf.Colonist;
            ThingDef shirtDef = DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_CollarShirt");
            ThingDef pantsDef = DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_Pants");

            for (int i = 0; i < corpseCount && candidateCells.Count > 0; i++)
            {
                IntVec3 cell = candidateCells.RandomElement();
                Pawn victim = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    baseKind,
                    null,
                    PawnGenerationContext.NonPlayer,
                    map.Tile,
                    forceGenerateNewPawn: true,
                    canGeneratePawnRelations: false,
                    fixedBiologicalAge: Rand.Range(20f, 52f)));

                StripGeneratedGear(victim);
                TryWearCloth(victim, shirtDef, new Color(0.75f, 0.77f, 0.80f), tattered: true);
                TryWearCloth(victim, pantsDef, new Color(0.25f, 0.26f, 0.28f), tattered: true);
                ApplyDoomedBranchStaffStatus(victim, fleeMode: false);

                GenSpawn.Spawn(victim, cell, map);
                victim.Kill(null);

                if (victim.Corpse != null)
                {
                    CompRottable rot = victim.Corpse.GetComp<CompRottable>();
                    if (rot != null && Rand.Chance(0.75f))
                    {
                        rot.RotProgress += Rand.Range(200000f, 650000f);
                    }
                }

                TrySpawnFilth(map, cell, RimWorld.ThingDefOf.Filth_Blood);
            }
        }

        internal static void StripGeneratedGear(Pawn pawn)
        {
            pawn?.equipment?.DestroyAllEquipment();
            pawn?.apparel?.DestroyAll();
            pawn?.inventory?.DestroyAll();
            pawn?.carryTracker?.DestroyCarriedThing();
        }

        internal static void EquipMaddenedEmployee(Pawn pawn, List<ThingDef> suitPool, List<ThingDef> weaponPool)
        {
            if (suitPool.Count > 0 && pawn.apparel != null)
            {
                ThingDef suitDef = suitPool.RandomElement();
                if (ThingMaker.MakeThing(suitDef) is Apparel suit && ApparelUtility.HasPartsToWear(pawn, suitDef))
                {
                    pawn.apparel.Wear(suit, dropReplacedApparel: false, locked: false);
                }
            }
            else
            {
                TryWearCloth(pawn, DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_FlakVest"), Color.gray);
                TryWearCloth(pawn, DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_CollarShirt"), new Color(0.18f, 0.19f, 0.22f));
                TryWearCloth(pawn, DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_Pants"), new Color(0.16f, 0.17f, 0.20f));
            }

            if (weaponPool.Count > 0 && pawn.equipment != null)
            {
                ThingDef wDef = weaponPool.RandomElement();
                if (ThingMaker.MakeThing(wDef) is ThingWithComps w)
                {
                    pawn.equipment.AddEquipment(w);
                }
            }
            else if (pawn.equipment != null)
            {
                ThingDef fallback = DefDatabase<ThingDef>.GetNamedSilentFail("Gun_Autopistol") ?? DefDatabase<ThingDef>.GetNamedSilentFail("MeleeWeapon_Knife");
                if (fallback != null)
                {
                    ThingDef stuff = fallback.MadeFromStuff ? (GenStuff.DefaultStuffFor(fallback) ?? ThingDefOf.Steel) : null;
                    if (ThingMaker.MakeThing(fallback, stuff) is ThingWithComps w)
                    {
                        pawn.equipment.AddEquipment(w);
                    }
                }
            }
        }

        private static void ConfigureLowTierEmployeeStatus(Pawn pawn)
        {
            CompPawnStatus status = pawn?.GetComp<CompPawnStatus>();
            if (status == null)
            {
                return;
            }

            status.GetPawnStatusLevel(EPawnStatus.Fortitude).Status = Rand.RangeInclusive(18, 40);
            status.GetPawnStatusLevel(EPawnStatus.Prudence).Status = Rand.RangeInclusive(18, 40);
            status.GetPawnStatusLevel(EPawnStatus.Temperance).Status = Rand.RangeInclusive(18, 40);
            status.GetPawnStatusLevel(EPawnStatus.Justice).Status = Rand.RangeInclusive(18, 40);
            status.SetPawnStatusEnabled(true);
        }

        internal static HediffComp_BranchMadness ApplyDoomedBranchStaffStatus(Pawn pawn, bool fleeMode)
        {
            if (pawn == null)
            {
                return null;
            }

            HediffComp_BranchMadness madnessComp = null;
            if (StoryHediffDefOf.LCStory_BranchDoomedStaff != null && pawn.health != null)
            {
                Hediff hediff = pawn.health.AddHediff(StoryHediffDefOf.LCStory_BranchDoomedStaff);
                madnessComp = hediff?.TryGetComp<HediffComp_BranchMadness>();
                if (madnessComp != null)
                {
                    madnessComp.fleeMode = fleeMode;
                }
            }
            if (pawn.health != null)
            {
                pawn.health.overrideDeathOnDownedChance = 1f;
            }
            return madnessComp;
        }

        private static void TryWearCloth(Pawn pawn, ThingDef apparelDef, Color color, bool tattered = false)
        {
            if (pawn?.apparel == null || apparelDef == null || !ApparelUtility.HasPartsToWear(pawn, apparelDef))
            {
                return;
            }

            ThingDef stuff = apparelDef.MadeFromStuff ? (ThingDefOf.Cloth ?? GenStuff.DefaultStuffFor(apparelDef)) : null;
            if (ThingMaker.MakeThing(apparelDef, stuff) is Apparel ap)
            {
                ap.SetColor(color, reportFailure: false);
                if (tattered && ap.def.useHitPoints)
                {
                    ap.HitPoints = Mathf.Max(5, ap.MaxHitPoints / 4);
                }
                pawn.apparel.Wear(ap, dropReplacedApparel: false, locked: false);
            }
        }

        internal static void DrawPerimeterWalls(
            Map map,
            CellRect rect,
            HashSet<IntVec3> structuralBlocked,
            System.Func<IntVec3, bool> doorPredicate,
            System.Func<IntVec3, bool> damagedPredicate = null)
        {
            foreach (IntVec3 c in rect.EdgeCells)
            {
                if (!c.InBounds(map))
                {
                    continue;
                }

                structuralBlocked.Add(c);
                if (doorPredicate != null && doorPredicate(c))
                {
                    PlaceDoor(map, c);
                }
                else
                {
                    PlaceWall(map, c, damagedPredicate != null && damagedPredicate(c));
                }
            }
        }

        internal static void DrawHorizontalPartition(
            Map map,
            int minX,
            int maxX,
            int z,
            HashSet<IntVec3> structuralBlocked,
            System.Func<int, bool> doorXPredicate = null,
            System.Func<int, bool> gapXPredicate = null,
            bool damagedChance = true)
        {
            for (int x = minX; x <= maxX; x++)
            {
                if (gapXPredicate != null && gapXPredicate(x))
                {
                    continue;
                }

                IntVec3 c = new IntVec3(x, 0, z);
                if (!c.InBounds(map) || c.GetEdifice(map) != null)
                {
                    continue;
                }

                structuralBlocked.Add(c);
                if (doorXPredicate != null && doorXPredicate(x))
                {
                    PlaceDoor(map, c);
                }
                else
                {
                    PlaceWall(map, c, damagedChance && Rand.Chance(0.25f));
                }
            }
        }

        internal static void DrawVerticalPartition(
            Map map,
            int x,
            int minZ,
            int maxZ,
            HashSet<IntVec3> structuralBlocked,
            System.Func<int, bool> doorZPredicate = null,
            System.Func<int, bool> gapZPredicate = null,
            bool damagedChance = true)
        {
            for (int z = minZ; z <= maxZ; z++)
            {
                if (gapZPredicate != null && gapZPredicate(z))
                {
                    continue;
                }

                IntVec3 c = new IntVec3(x, 0, z);
                if (!c.InBounds(map) || c.GetEdifice(map) != null)
                {
                    continue;
                }

                structuralBlocked.Add(c);
                if (doorZPredicate != null && doorZPredicate(z))
                {
                    PlaceDoor(map, c);
                }
                else
                {
                    PlaceWall(map, c, damagedChance && Rand.Chance(0.25f));
                }
            }
        }

        internal static List<IntVec3> CollectWalkableCells(Map map, CellRect area, HashSet<IntVec3> structuralBlocked)
        {
            var result = new List<IntVec3>();
            foreach (IntVec3 c in area)
            {
                if (c.InBounds(map) && !structuralBlocked.Contains(c) && c.GetEdifice(map) == null)
                {
                    result.Add(c);
                }
            }
            return result;
        }

        internal static void ScatterInteriorFilth(Map map, List<IntVec3> walkable, int count)
        {
            if (map == null || walkable == null || walkable.Count == 0)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                IntVec3 c = walkable.RandomElement();
                ThingDef filth = Rand.Chance(0.55f) ? RimWorld.ThingDefOf.Filth_Blood : RimWorld.ThingDefOf.Filth_RubbleBuilding;
                TrySpawnFilth(map, c, filth);
            }
        }

        internal static void TrySpawnFilth(Map map, IntVec3 pos, ThingDef filthDef)
        {
            if (map != null && filthDef != null && pos.InBounds(map))
            {
                FilthMaker.TryMakeFilth(pos, map, filthDef);
            }
        }
    }
}
