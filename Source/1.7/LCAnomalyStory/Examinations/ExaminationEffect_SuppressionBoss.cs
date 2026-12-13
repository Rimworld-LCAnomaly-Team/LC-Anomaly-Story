using System.Collections.Generic;
using LCAnomalyCore.GameComponent;
using LCAnomalyCore.Util;
using LCAnomalyStory.Sites;
using RimWorld;
using Verse;

namespace LCAnomalyStory.Examinations
{
    /// <summary>惩戒部（殷红迷雾）/ 研发部（调律者）核心抑制专属 Boss 召唤与讨伐判定效果。</summary>
    public sealed class ExaminationEffect_SuppressionBoss : ExaminationEffect
    {
        private const string BossIdKey = "suppressionBossThingId";
        private const string BossDefeatedRecordedKey = "suppressionBossRecorded";

        public PawnKindDef bossKind;
        public string defeatedStatistic;
        public string overlayKind = "Gebura";
        public string bannerKey = "LCStory_Overlay_Gebura";

        public override bool CanStart(ExaminationContext context, out string rejectionReason)
        {
            if (bossKind == null || (Find.AnyPlayerHomeMap ?? Find.CurrentMap) == null)
            {
                rejectionReason = "LCStory_OriginBranchNoHomeMap".Translate();
                return false;
            }

            rejectionReason = null;
            return true;
        }

        public override void OnStarted(ExaminationContext context)
        {
            ApplyOverlay(true);
            EnsureBossSpawned(context);
        }

        public override void OnLoaded(ExaminationContext context)
        {
            ApplyOverlay(true);
        }

        public override void Tick(ExaminationContext context)
        {
            long bossId = context.GetLong(BossIdKey, 0L);
            if (bossId <= 0L)
            {
                EnsureBossSpawned(context);
                return;
            }

            if (context.GetLong(BossDefeatedRecordedKey, 0L) != 0L)
            {
                return;
            }

            Pawn aliveBoss = FindAliveBossById((int)bossId);
            if (aliveBoss == null)
            {
                RecordBossDefeatedOnce(context);
            }
        }

        public override void OnPassed(ExaminationContext context)
        {
            CleanupBoss(context);
            ApplyOverlay(false);
        }

        public override void OnFailed(ExaminationContext context)
        {
            context.SetLong(BossDefeatedRecordedKey, 1L);
            CleanupBoss(context);
            ApplyOverlay(false);
        }

        public override void OnCancelled(ExaminationContext context)
        {
            context.SetLong(BossDefeatedRecordedKey, 1L);
            CleanupBoss(context);
            ApplyOverlay(false);
        }

        private void EnsureBossSpawned(ExaminationContext context)
        {
            if (bossKind == null || context.GetLong(BossIdKey, 0L) > 0L)
            {
                return;
            }

            Map home = Find.AnyPlayerHomeMap ?? Find.CurrentMap;
            if (home == null)
            {
                return;
            }

            Faction faction = GenStep_AbandonedBranchEntry.FindOrFallbackHostileFaction() ?? Faction.OfAncientsHostile;
            IntVec3 spawnCell;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out spawnCell, home, CellFinder.EdgeRoadChance_Hostile, allowFogged: false)
                && !CellFinder.TryFindRandomCellNear(home.Center, home, 28,
                    c => c.InBounds(home) && !c.Fogged(home) && c.Standable(home) && c.GetEdifice(home) == null,
                    out spawnCell))
            {
                spawnCell = home.Center;
            }

            Pawn boss = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                bossKind,
                faction,
                PawnGenerationContext.NonPlayer,
                home.Tile,
                forceGenerateNewPawn: true,
                canGeneratePawnRelations: false));

            if (boss == null)
            {
                return;
            }

            GenSpawn.Spawn(boss, spawnCell, home);
            context.SetLong(BossIdKey, boss.thingIDNumber);

            if (faction != null)
            {
                Verse.AI.Group.LordMaker.MakeNewLord(
                    faction,
                    new LordJob_AssaultColony(faction, canKidnap: false, canTimeoutOrFlee: false, sappers: false, useAvoidGridSmart: true, canSteal: false),
                    home,
                    new List<Pawn> { boss });
            }

            GameComponent_LC lc = GameComponent_LC.Instance;
            if (lc != null && lc.CurWarningPoints < 85)
            {
                lc.CurWarningPoints = 85;
            }
        }

        private void RecordBossDefeatedOnce(ExaminationContext context)
        {
            if (context.GetLong(BossDefeatedRecordedKey, 0L) != 0L)
            {
                return;
            }

            context.SetLong(BossDefeatedRecordedKey, 1L);
            if (!defeatedStatistic.NullOrEmpty())
            {
                context.Component.RecordStatistic(defeatedStatistic, 1L);
            }
        }

        private static Pawn FindAliveBossById(int thingId)
        {
            List<Map> maps = Find.Maps;
            if (maps == null)
            {
                return null;
            }

            for (int m = 0; m < maps.Count; m++)
            {
                var pawns = maps[m]?.mapPawns?.AllPawnsSpawned;
                if (pawns == null)
                {
                    continue;
                }

                for (int i = 0; i < pawns.Count; i++)
                {
                    Pawn p = pawns[i];
                    if (p != null && p.thingIDNumber == thingId && !p.Dead && !p.Destroyed)
                    {
                        return p;
                    }
                }
            }

            return null;
        }

        private static void CleanupBoss(ExaminationContext context)
        {
            long bossId = context.GetLong(BossIdKey, 0L);
            if (bossId <= 0L)
            {
                return;
            }

            Pawn boss = FindAliveBossById((int)bossId);
            if (boss != null && !boss.Destroyed)
            {
                if (boss.Spawned)
                {
                    FleckMaker.ThrowSmoke(boss.DrawPos, boss.Map, 1.8f);
                    boss.DeSpawn(DestroyMode.Vanish);
                }
                boss.Destroy(DestroyMode.Vanish);
            }
        }

        private void ApplyOverlay(bool active)
        {
            GameComponent_LC lc = GameComponent_LC.Instance;
            if (lc == null)
            {
                return;
            }

            if (active)
            {
                lc.ActiveSuppressionOverlayKind = overlayKind;
                lc.ActiveSuppressionBannerText = !bannerKey.NullOrEmpty() ? bannerKey.Translate().ToString() : null;
            }
            else if (lc.ActiveSuppressionOverlayKind == overlayKind)
            {
                lc.ActiveSuppressionOverlayKind = null;
                lc.ActiveSuppressionBannerText = null;
            }
        }
    }
}
