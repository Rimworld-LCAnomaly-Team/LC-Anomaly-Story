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
    /// T1 废弃 L 社外围支部遗址（入口层）地图生成器：
    /// 生成残破收容设施、主控终端、Cogito 暂存罐、固定的一罪与百善蛋、2~3 只低阶出逃异想体（击杀不化蛋）、
    /// 3 名发疯低级员工、约 5 名文职（倒地即死且死亡销毁装备）及前任工作人员尸体。
    /// </summary>
    public class GenStep_AbandonedBranchEntry : GenStep
    {
        private const int FacilityWidth = 25;
        private const int FacilityHeight = 21;

        private static readonly string[] RoamingLowTierAbnormalityPool =
        {
            "GluttonyEntity",
            "LustEntity",
            "MelancholyEntity",
            "PrideEntity",
            "SlothEntity",
            "WrathEntity",
            "VoidDream",
            "FragmentOfTheUniverse",
            "Ppodae",
            "MeatLanternEscaped"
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

        public override int SeedPart => 17051943;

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

            ClearAndPrepareFootprint(map, rect);
            BuildFacilityArchitecture(map, rect, out List<IntVec3> corridorCells, out IntVec3 westTerminalPos, out IntVec3 eastCachePos, out IntVec3 northTerminalPos, out IntVec3 eggPos);

            SpawnRelicsAndOriginEgg(map, westTerminalPos, eastCachePos, northTerminalPos, eggPos);
            SpawnRoamingAbnormalities(map, rect, corridorCells);

            Faction hostileFaction = FindOrFallbackHostileFaction();
            if (hostileFaction != null)
            {
                var defenders = new List<Pawn>();
                SpawnMaddenedEmployees(map, corridorCells, hostileFaction, defenders);
                SpawnHostileClerks(map, corridorCells, hostileFaction, defenders);
                if (defenders.Count > 0)
                {
                    LordMaker.MakeNewLord(hostileFaction, new LordJob_DefendPoint(rect.CenterCell, 16f, 24f), map, defenders);
                }
            }

            SpawnRuinedCorpses(map, rect, corridorCells);
        }

        private static CellRect FindFacilityRect(Map map)
        {
            IntVec3 center = map.Center;
            for (int radius = 0; radius <= 36; radius += 4)
            {
                IntVec3 candidateCenter = radius == 0
                    ? center
                    : new IntVec3(
                        Mathf.Clamp(center.x + Rand.RangeInclusive(-radius, radius), FacilityWidth / 2 + 8, map.Size.x - FacilityWidth / 2 - 8),
                        0,
                        Mathf.Clamp(center.z + Rand.RangeInclusive(-radius, radius), FacilityHeight / 2 + 8, map.Size.z - FacilityHeight / 2 - 8));

                CellRect candidate = CellRect.CenteredOn(candidateCenter, FacilityWidth / 2, FacilityHeight / 2).ClipInsideMap(map);
                if (candidate.Width < FacilityWidth - 2 || candidate.Height < FacilityHeight - 2)
                {
                    continue;
                }

                bool waterBlocked = false;
                foreach (IntVec3 c in candidate)
                {
                    TerrainDef terrain = c.GetTerrain(map);
                    if (terrain != null && (terrain.IsWater || !terrain.affordances.Contains(TerrainAffordanceDefOf.Heavy)))
                    {
                        waterBlocked = true;
                        break;
                    }
                }
                if (!waterBlocked)
                {
                    return candidate;
                }
            }

            return CellRect.CenteredOn(center, FacilityWidth / 2, FacilityHeight / 2).ClipInsideMap(map);
        }

        private static void ClearAndPrepareFootprint(Map map, CellRect rect)
        {
            TerrainDef floorDef = DefDatabase<TerrainDef>.GetNamedSilentFail("LC_HoldingPlatformPlate")
                ?? TerrainDefOf.MetalTile;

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

                map.terrainGrid.SetTerrain(c, floorDef);
                map.roofGrid.SetRoof(c, RoofDefOf.RoofConstructed);
            }
        }

        private static void BuildFacilityArchitecture(
            Map map,
            CellRect rect,
            out List<IntVec3> corridorCells,
            out IntVec3 westTerminalPos,
            out IntVec3 eastCachePos,
            out IntVec3 northTerminalPos,
            out IntVec3 eggPos)
        {
            corridorCells = new List<IntVec3>();

            int xWestSplit = rect.minX + 7;
            int xEastSplit = rect.maxX - 7;
            int zSouthSplit = rect.minZ + 5;
            int zNorthSplit = rect.maxZ - 5;

            IntVec3 southDoor = new IntVec3(rect.CenterCell.x, 0, rect.minZ);
            IntVec3 westDoor = new IntVec3(xWestSplit, 0, rect.CenterCell.z);
            IntVec3 eastDoor = new IntVec3(xEastSplit, 0, rect.CenterCell.z);
            IntVec3 northDoor = new IntVec3(rect.CenterCell.x, 0, zNorthSplit);

            var doors = new HashSet<IntVec3> { southDoor, westDoor, eastDoor, northDoor };
            var breachGaps = new HashSet<IntVec3>
            {
                new IntVec3(rect.CenterCell.x - 1, 0, rect.minZ),
                new IntVec3(rect.CenterCell.x + 1, 0, rect.minZ),
                new IntVec3(rect.minX, 0, rect.CenterCell.z - 2),
                new IntVec3(rect.maxX, 0, rect.CenterCell.z + 2),
                new IntVec3(xWestSplit, 0, rect.minZ + 3),
                new IntVec3(xEastSplit, 0, rect.maxZ - 3)
            };

            foreach (IntVec3 c in rect)
            {
                bool onOuterBorder = c.x == rect.minX || c.x == rect.maxX || c.z == rect.minZ || c.z == rect.maxZ;
                bool onInnerWest = c.x == xWestSplit && c.z > rect.minZ && c.z < zNorthSplit;
                bool onInnerEast = c.x == xEastSplit && c.z > rect.minZ && c.z < zNorthSplit;
                bool onInnerNorth = c.z == zNorthSplit && c.x > rect.minX && c.x < rect.maxX;
                bool onInnerSouthLobby = c.z == zSouthSplit && c.x > xWestSplit && c.x < xEastSplit && Math.Abs(c.x - rect.CenterCell.x) > 2;

                if (doors.Contains(c))
                {
                    PlaceDoor(map, c);
                    continue;
                }

                if (breachGaps.Contains(c))
                {
                    map.roofGrid.SetRoof(c, null);
                    TrySpawnFilth(map, c, RimWorld.ThingDefOf.Filth_RubbleBuilding);
                    continue;
                }

                if (onOuterBorder || onInnerWest || onInnerEast || onInnerNorth || onInnerSouthLobby)
                {
                    bool damageWall = onOuterBorder && Rand.Chance(0.35f);
                    PlaceWall(map, c, damageWall);
                }
            }

            // Collect walkable central hall / side corridor tiles for spawning pawns & corpses
            foreach (IntVec3 c in rect)
            {
                if (c.x > rect.minX + 1 && c.x < rect.maxX - 1 && c.z > rect.minZ + 1 && c.z < zNorthSplit
                    && c.Standable(map) && c.GetEdifice(map) == null)
                {
                    corridorCells.Add(c);
                }
            }

            westTerminalPos = new IntVec3(rect.minX + 3, 0, rect.CenterCell.z);
            eastCachePos = new IntVec3(rect.maxX - 4, 0, rect.CenterCell.z);
            northTerminalPos = new IntVec3(rect.CenterCell.x - 2, 0, rect.maxZ - 2);
            eggPos = new IntVec3(rect.CenterCell.x + 2, 0, rect.maxZ - 2);

            // Exclude 2x2 relic/terminal footprints from random spawn cells
            var blocked = new HashSet<IntVec3>();
            foreach (IntVec3 basePos in new[] { westTerminalPos, eastCachePos, northTerminalPos })
            {
                foreach (IntVec3 occupied in CellRect.CenteredOn(basePos, 1, 1))
                {
                    blocked.Add(occupied);
                }
            }
            blocked.Add(eggPos);
            corridorCells.RemoveAll(c => blocked.Contains(c));

            // Scatter atmosphere debris & blood across facility
            for (int i = 0; i < 18 && corridorCells.Count > 0; i++)
            {
                IntVec3 c = corridorCells.RandomElement();
                ThingDef filth = Rand.Chance(0.5f) ? RimWorld.ThingDefOf.Filth_Blood : RimWorld.ThingDefOf.Filth_RubbleBuilding;
                TrySpawnFilth(map, c, filth);
            }
        }

        private static void PlaceWall(Map map, IntVec3 pos, bool damaged)
        {
            ThingDef wallDef = DefDatabase<ThingDef>.GetNamedSilentFail("LC_ContainmentWall") ?? ThingDefOf.Wall;
            ThingDef stuff = wallDef.MadeFromStuff ? (GenStuff.DefaultStuffFor(wallDef) ?? ThingDefOf.Steel) : null;
            Thing wall = ThingMaker.MakeThing(wallDef, stuff);
            if (damaged && wall.def.useHitPoints)
            {
                wall.HitPoints = Mathf.Max(20, Rand.RangeInclusive(wall.MaxHitPoints / 4, wall.MaxHitPoints * 3 / 4));
            }
            GenSpawn.Spawn(wall, pos, map);
        }

        private static void PlaceDoor(Map map, IntVec3 pos)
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

        private static void SpawnRelicsAndOriginEgg(Map map, IntVec3 westTerminalPos, IntVec3 eastCachePos, IntVec3 northTerminalPos, IntVec3 eggPos)
        {
            if (StoryThingDefOf.LCStory_BranchMainTerminal != null)
            {
                GenSpawn.Spawn(ThingMaker.MakeThing(StoryThingDefOf.LCStory_BranchMainTerminal), westTerminalPos, map);
            }

            if (StoryThingDefOf.LCStory_BranchCogitoCache != null)
            {
                GenSpawn.Spawn(ThingMaker.MakeThing(StoryThingDefOf.LCStory_BranchCogitoCache), eastCachePos, map);
            }

            ThingDef terminalDef = DefDatabase<ThingDef>.GetNamedSilentFail("LC_ContainmentTerminal");
            if (terminalDef != null)
            {
                Thing ruinedTerminal = ThingMaker.MakeThing(terminalDef);
                if (ruinedTerminal.def.useHitPoints)
                {
                    ruinedTerminal.HitPoints = Mathf.Max(30, ruinedTerminal.MaxHitPoints / 2);
                }
                GenSpawn.Spawn(ruinedTerminal, northTerminalPos, map);
            }

            ThingDef oneSinEggDef = DefDatabase<ThingDef>.GetNamedSilentFail("OneSinEgg");
            if (oneSinEggDef != null)
            {
                Thing egg = ThingMaker.MakeThing(oneSinEggDef);
                GenPlace.TryPlaceThing(egg, eggPos, map, ThingPlaceMode.Near);
            }
            else
            {
                Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
                silver.stackCount = 150;
                GenPlace.TryPlaceThing(silver, eggPos, map, ThingPlaceMode.Near);
            }
        }

        private static void SpawnRoamingAbnormalities(Map map, CellRect rect, List<IntVec3> corridorCells)
        {
            List<PawnKindDef> pool = RoamingLowTierAbnormalityPool
                .Select(DefDatabase<PawnKindDef>.GetNamedSilentFail)
                .Where(k => k != null)
                .ToList();
            if (pool.Count == 0 || corridorCells.Count == 0)
            {
                return;
            }

            Faction abnFaction = LCContainmentUtility.AbnormalityFaction;
            int targetCount = Rand.RangeInclusive(2, 3);
            var lordPawns = new List<Pawn>();

            for (int i = 0; i < targetCount; i++)
            {
                PawnKindDef kind = pool.RandomElement();
                IntVec3 cell = corridorCells.RandomElement();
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
                LordMaker.MakeNewLord(abnFaction, new LordJob_DefendPoint(rect.CenterCell, 18f, 26f), map, lordPawns);
            }
        }

        private static Faction FindOrFallbackHostileFaction()
        {
            Faction ancientHostile = Find.FactionManager.FirstFactionOfDef(FactionDefOf.AncientsHostile);
            if (ancientHostile != null && ancientHostile.HostileTo(Faction.OfPlayer))
            {
                return ancientHostile;
            }

            return Find.FactionManager.AllFactionsListForReading
                .FirstOrDefault(f => f != null && !f.IsPlayer && !f.defeated && f.HostileTo(Faction.OfPlayer) && f.def.humanlikeFaction);
        }

        private static void SpawnMaddenedEmployees(Map map, List<IntVec3> corridorCells, Faction faction, List<Pawn> defenders)
        {
            List<ThingDef> suitPool = LowTierEgoSuitPool
                .Select(DefDatabase<ThingDef>.GetNamedSilentFail)
                .Where(d => d != null)
                .ToList();
            List<ThingDef> weaponPool = LowTierEgoWeaponPool
                .Select(DefDatabase<ThingDef>.GetNamedSilentFail)
                .Where(d => d != null)
                .ToList();

            PawnKindDef baseKind = PawnKindDefOf.SpaceRefugee ?? PawnKindDefOf.Colonist;
            for (int i = 0; i < 3 && corridorCells.Count > 0; i++)
            {
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    baseKind,
                    faction,
                    PawnGenerationContext.NonPlayer,
                    map.Tile,
                    forceGenerateNewPawn: true,
                    canGeneratePawnRelations: false,
                    fixedBiologicalAge: Rand.Range(20f, 36f)));

                StripGeneratedGear(pawn);
                EquipMaddenedEmployee(pawn, suitPool, weaponPool);
                ConfigureLowTierEmployeeStatus(pawn);
                ApplyDoomedBranchStaffStatus(pawn);

                IntVec3 spawnCell = corridorCells.RandomElement();
                GenSpawn.Spawn(pawn, spawnCell, map);
                defenders.Add(pawn);
            }
        }

        private static void SpawnHostileClerks(Map map, List<IntVec3> corridorCells, Faction faction, List<Pawn> defenders)
        {
            int clerkCount = Rand.RangeInclusive(4, 6);
            PawnKindDef baseKind = PawnKindDefOf.SpaceRefugee ?? PawnKindDefOf.Colonist;
            ThingDef shirtDef = DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_CollarShirt");
            ThingDef pantsDef = DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_Pants");
            ThingDef pistolDef = DefDatabase<ThingDef>.GetNamedSilentFail("Gun_Autopistol");
            ThingDef knifeDef = DefDatabase<ThingDef>.GetNamedSilentFail("MeleeWeapon_Knife");

            for (int i = 0; i < clerkCount && corridorCells.Count > 0; i++)
            {
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    baseKind,
                    faction,
                    PawnGenerationContext.NonPlayer,
                    map.Tile,
                    forceGenerateNewPawn: true,
                    canGeneratePawnRelations: false,
                    fixedBiologicalAge: Rand.Range(19f, 45f)));

                StripGeneratedGear(pawn);
                TryWearCloth(pawn, shirtDef, new Color(0.86f, 0.88f, 0.90f));
                TryWearCloth(pawn, pantsDef, new Color(0.22f, 0.24f, 0.28f));

                ThingDef weaponDef = Rand.Chance(0.65f) ? (pistolDef ?? knifeDef) : (knifeDef ?? pistolDef);
                if (weaponDef != null)
                {
                    ThingDef stuff = weaponDef.MadeFromStuff ? (GenStuff.DefaultStuffFor(weaponDef) ?? ThingDefOf.Steel) : null;
                    if (ThingMaker.MakeThing(weaponDef, stuff) is ThingWithComps weapon)
                    {
                        CompQuality qual = weapon.TryGetComp<CompQuality>();
                        qual?.SetQuality(QualityCategory.Poor, ArtGenerationContext.Outsider);
                        pawn.equipment?.AddEquipment(weapon);
                    }
                }

                ApplyDoomedBranchStaffStatus(pawn);

                IntVec3 spawnCell = corridorCells.RandomElement();
                GenSpawn.Spawn(pawn, spawnCell, map);
                defenders.Add(pawn);
            }
        }

        private static void SpawnRuinedCorpses(Map map, CellRect rect, List<IntVec3> corridorCells)
        {
            int corpseCount = Rand.RangeInclusive(5, 7);
            PawnKindDef baseKind = PawnKindDefOf.SpaceRefugee ?? PawnKindDefOf.Colonist;
            ThingDef shirtDef = DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_CollarShirt");
            ThingDef pantsDef = DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_Pants");

            for (int i = 0; i < corpseCount && corridorCells.Count > 0; i++)
            {
                IntVec3 cell = corridorCells.RandomElement();
                Pawn victim = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    baseKind,
                    null,
                    PawnGenerationContext.NonPlayer,
                    map.Tile,
                    forceGenerateNewPawn: true,
                    canGeneratePawnRelations: false,
                    fixedBiologicalAge: Rand.Range(20f, 50f)));

                StripGeneratedGear(victim);
                TryWearCloth(victim, shirtDef, new Color(0.75f, 0.77f, 0.80f), tattered: true);
                TryWearCloth(victim, pantsDef, new Color(0.25f, 0.26f, 0.28f), tattered: true);
                ApplyDoomedBranchStaffStatus(victim);

                GenSpawn.Spawn(victim, cell, map);
                victim.Kill(null);

                if (victim.Corpse != null)
                {
                    CompRottable rot = victim.Corpse.GetComp<CompRottable>();
                    if (rot != null && Rand.Chance(0.7f))
                    {
                        rot.RotProgress += Rand.Range(200000f, 600000f);
                    }
                }

                TrySpawnFilth(map, cell, RimWorld.ThingDefOf.Filth_Blood);
            }
        }

        private static void StripGeneratedGear(Pawn pawn)
        {
            pawn?.equipment?.DestroyAllEquipment();
            pawn?.apparel?.DestroyAll();
            pawn?.inventory?.DestroyAll();
            pawn?.carryTracker?.DestroyCarriedThing();
        }

        private static void EquipMaddenedEmployee(Pawn pawn, List<ThingDef> suitPool, List<ThingDef> weaponPool)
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

        private static void ApplyDoomedBranchStaffStatus(Pawn pawn)
        {
            if (pawn == null)
            {
                return;
            }

            if (StoryHediffDefOf.LCStory_BranchDoomedStaff != null)
            {
                pawn.health?.AddHediff(StoryHediffDefOf.LCStory_BranchDoomedStaff);
            }
            if (pawn.health != null)
            {
                pawn.health.overrideDeathOnDownedChance = 1f;
            }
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

        private static void TrySpawnFilth(Map map, IntVec3 pos, ThingDef filthDef)
        {
            if (map != null && filthDef != null && pos.InBounds(map))
            {
                FilthMaker.TryMakeFilth(pos, map, filthDef);
            }
        }
    }
}
