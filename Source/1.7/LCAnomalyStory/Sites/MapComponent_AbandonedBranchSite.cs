using System.Linq;
using LCAnomalyCore.Comp;
using LCAnomalyCore.GameComponent;
using LCAnomalyCore.Settings;
using LCAnomalyCore.Util;
using LCAnomalyStory.Defs;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace LCAnomalyStory.Sites
{
    /// <summary>
    /// 废弃 L 社支部遗址地图状态组件：记录设施范围与南侧入口坐标，并在玩家处于该支部地图期间维持恒定警报（T1 一级 / T2 二级 / T3–T4 三级）。
    /// </summary>
    public class MapComponent_AbandonedBranchSite : MapComponent
    {
        public const int ConstantFirstWarningPoints = 20;
        public const int ConstantSecondWarningPoints = 55;
        public const int ConstantThirdWarningPoints = 85;
        public const int ConstantApexWarningPoints = 100;

        public bool isAbandonedBranchSite;
        public CellRect facilityRect = CellRect.Empty;
        public IntVec3 mainEntranceDoorCell = IntVec3.Invalid;
        public IntVec3 entranceSpawnCell = IntVec3.Invalid;
        public int warningPoints = ConstantFirstWarningPoints;

        private bool holdingFirstWarning;
        private Map lastCheckedCurrentMap;

        public MapComponent_AbandonedBranchSite(Map map)
            : base(map)
        {
        }

        public static bool IsAbandonedBranchSite(Site site)
        {
            return site?.parts != null
                && site.parts.Any(p => p?.def == StorySitePartDefOf.LCStory_AbandonedBranchEntry
                    || p?.def == StorySitePartDefOf.LCStory_DeepBranchRuin
                    || p?.def == StorySitePartDefOf.LCStory_SunkenVaultBranch
                    || p?.def == StorySitePartDefOf.LCStory_AbyssalOriginBranch);
        }

        public void Configure(
            CellRect rect,
            IntVec3 doorCell,
            IntVec3 spawnCell,
            int targetWarningPoints = ConstantFirstWarningPoints)
        {
            isAbandonedBranchSite = true;
            facilityRect = rect;
            mainEntranceDoorCell = doorCell;
            entranceSpawnCell = spawnCell;
            warningPoints = System.Math.Max(ConstantFirstWarningPoints, targetWarningPoints);
        }

        public IntVec3 GetValidEntranceSpawnCell()
        {
            if (map == null)
            {
                return IntVec3.Invalid;
            }

            if (IsGoodEntranceCell(entranceSpawnCell))
            {
                return entranceSpawnCell;
            }

            IntVec3 anchor = entranceSpawnCell.IsValid
                ? entranceSpawnCell
                : (mainEntranceDoorCell.IsValid
                    ? new IntVec3(mainEntranceDoorCell.x, 0, UnityEngine.Mathf.Max(3, mainEntranceDoorCell.z - 4))
                    : map.Center);

            if (CellFinder.TryFindRandomCellNear(anchor, map, 10, IsGoodEntranceCell, out IntVec3 found))
            {
                return found;
            }

            return anchor.InBounds(map) ? anchor : map.Center;
        }

        public override void MapComponentUpdate()
        {
            base.MapComponentUpdate();
            if (!isAbandonedBranchSite || Current.ProgramState != ProgramState.Playing)
            {
                return;
            }

            if (lastCheckedCurrentMap != Find.CurrentMap)
            {
                lastCheckedCurrentMap = Find.CurrentMap;
                SyncFirstWarningState();
            }
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();
            if (!isAbandonedBranchSite || Find.TickManager == null || Find.TickManager.TicksGame % 30 != 0)
            {
                return;
            }

            SyncFirstWarningState();
        }

        public override void MapRemoved()
        {
            ReleaseBranchWarningIfHeld();
            base.MapRemoved();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref isAbandonedBranchSite, "isAbandonedBranchSite", false);
            Scribe_Values.Look(ref facilityRect, "facilityRect", CellRect.Empty);
            Scribe_Values.Look(ref mainEntranceDoorCell, "mainEntranceDoorCell", IntVec3.Invalid);
            Scribe_Values.Look(ref entranceSpawnCell, "entranceSpawnCell", IntVec3.Invalid);
            Scribe_Values.Look(ref warningPoints, "warningPoints", ConstantFirstWarningPoints);
        }

        private bool IsGoodEntranceCell(IntVec3 c)
        {
            return c.IsValid
                && c.InBounds(map)
                && c.Standable(map)
                && !c.Fogged(map)
                && !facilityRect.Contains(c);
        }

        private void SyncFirstWarningState()
        {
            GameComponent_LC lcGame = GameComponent_LC.Instance;
            if (lcGame == null || Setting_LCAnomalyCore_Main.Settings?.If_EnableLCWarning != true)
            {
                return;
            }

            int targetWarning = System.Math.Max(ConstantFirstWarningPoints, warningPoints);
            if (Find.CurrentMap == map)
            {
                holdingFirstWarning = true;
                if (lcGame.CurWarningPoints < targetWarning)
                {
                    lcGame.CurWarningPoints = targetWarning;
                }
                else if (Setting_LCAnomalyCore_Main.Settings.If_EnableLCWarningMusic && Find.MusicManagerPlay != null)
                {
                    SongDef curSong = Find.MusicManagerPlay.CurrentSong;
                    if (curSong != LCAnomalyCore.Defs.SongDefOf.FirstWarning
                        && curSong != LCAnomalyCore.Defs.SongDefOf.SecondWarning
                        && curSong != LCAnomalyCore.Defs.SongDefOf.ThirdWarning)
                    {
                        MusicUtils.PlayMusic_LC(lcGame.CurWarningPoints);
                    }
                }
            }
            else
            {
                ReleaseBranchWarningIfHeld();
            }
        }

        private void ReleaseBranchWarningIfHeld()
        {
            if (!holdingFirstWarning)
            {
                return;
            }

            holdingFirstWarning = false;

            if (Find.CurrentMap?.GetComponent<MapComponent_AbandonedBranchSite>()?.isAbandonedBranchSite == true)
            {
                return;
            }

            int targetWarning = System.Math.Max(ConstantFirstWarningPoints, warningPoints);
            GameComponent_LC lcGame = GameComponent_LC.Instance;
            if (lcGame != null
                && lcGame.CurWarningPoints <= targetWarning
                && !HasOtherActiveWarningThreats())
            {
                lcGame.CurWarningPoints = 0;
            }
        }

        private bool HasOtherActiveWarningThreats()
        {
            if (Find.Maps == null)
            {
                return false;
            }

            Faction abnFaction = LCContainmentUtility.AbnormalityFaction;
            for (int m = 0; m < Find.Maps.Count; m++)
            {
                Map otherMap = Find.Maps[m];
                if (otherMap == null || otherMap == map)
                {
                    continue;
                }

                if (otherMap.GetComponent<MapComponent_AbandonedBranchSite>()?.isAbandonedBranchSite == true)
                {
                    continue;
                }

                var pawns = otherMap.mapPawns?.AllPawnsSpawned;
                if (pawns == null)
                {
                    continue;
                }

                for (int p = 0; p < pawns.Count; p++)
                {
                    Pawn pawn = pawns[p];
                    if (pawn != null
                        && !pawn.Dead
                        && !pawn.Destroyed
                        && pawn.TryGetComp<CompAbnormality>() != null
                        && abnFaction != null
                        && pawn.Faction == abnFaction)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
