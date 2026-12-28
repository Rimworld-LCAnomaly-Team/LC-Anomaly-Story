using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using LCAnomalyCore.GameComponent;
using LCAnomalyCore.Patch;
using LCAnomalyCore.Util;
using RimWorld;
using UnityEngine;
using Verse;

namespace LCAnomalyStory.Bosses
{
    /// <summary>
    /// 核心抑制 Boss 运行时组件：管理多阶段转换提示（Phase I/II/III）与殷红迷雾/调律者招牌范围技能。
    /// </summary>
    public class CompSuppressionBoss : ThingComp
    {
        private static readonly ConditionalWeakTable<Map, List<CompSuppressionBoss>> bosses = new();

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (parent.Map == null) return;
            var list = bosses.GetOrCreateValue(parent.Map);
            if (!list.Contains(this)) list.Add(this);
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            if (map != null && bosses.TryGetValue(map, out var list)) list.Remove(this);
            base.PostDeSpawn(map, mode);
        }

        internal static CompSuppressionBoss ActiveOn(Map map)
        {
            if (map != null && bosses.TryGetValue(map, out var list))
                foreach (var boss in list)
                    if (boss.parent is Pawn p && p.Map == map && p.Spawned && !p.Dead && !p.Destroyed)
                        return boss;
            return null;
        }

        private int currentPhase = 1;
        private int ticksUntilAbility = 180;

        public CompProperties_SuppressionBoss Props => (CompProperties_SuppressionBoss)props;

        public int CurrentPhase => currentPhase;

        public string BossStyle => Props?.bossStyle ?? "RedMist";

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref currentPhase, "currentPhase", 1);
            Scribe_Values.Look(ref ticksUntilAbility, "ticksUntilAbility", 180);
        }

        public override void CompTick()
        {
            base.CompTick();
            Pawn self = parent as Pawn;
            if (self == null || !self.Spawned || self.Dead || self.Downed || self.Map == null)
            {
                return;
            }

            UpdatePhase(self);

            ticksUntilAbility--;
            if (ticksUntilAbility > 0)
            {
                return;
            }

            int baseCd = Props != null && Props.abilityIntervalTicks > 60 ? Props.abilityIntervalTicks : 240;
            ticksUntilAbility = currentPhase >= 3 ? Mathf.Max(120, baseCd * 2 / 3) : baseCd;
            ExecuteBossSkill(self);
        }

        private void UpdatePhase(Pawn self)
        {
            float hpPct = self.health?.summaryHealth?.SummaryHealthPercent ?? 1f;
            int targetPhase = hpPct <= 0.30f ? 3 : (hpPct <= 0.65f ? 2 : 1);
            if (targetPhase <= currentPhase)
            {
                return;
            }

            currentPhase = targetPhase;
            FleckMaker.ThrowLightningGlow(self.DrawPos, self.Map, 2.2f);
            string phaseKey = BossStyle == "Arbiter"
                ? (currentPhase == 2 ? "LCStory_BossCall_Arbiter_P2" : "LCStory_BossCall_Arbiter_P3")
                : (currentPhase == 2 ? "LCStory_BossCall_RedMist_P2" : "LCStory_BossCall_RedMist_P3");
            MoteMaker.ThrowText(self.DrawPos, self.Map, phaseKey.Translate(), new Color(1f, 0.35f, 0.30f), 3.2f);

            if (BossStyle == "Arbiter")
            {
                self.Map.GetComponent<MapComponent_LCQliphothMeltdown>()?.TriggerMeltdownWave(2, 3600);
                CastRadialPulse(self, self.Position, 5.2f, LCAnomalyCore.Defs.DamageDefOf.LC_PaleDamage, 18f);
            }
            else
            {
                CastRadialPulse(self, self.Position, 4.2f, LCAnomalyCore.Defs.DamageDefOf.LC_RedDamage, 22f);
            }
        }

        private void ExecuteBossSkill(Pawn self)
        {
            Pawn target = FindNearestHostileColonist(self, BossStyle == "Arbiter" ? 18f : 10f);
            if (target == null)
            {
                return;
            }

            if (BossStyle == "Arbiter")
            {
                DamageDef paleOrBlack = currentPhase >= 2
                    ? (LCAnomalyCore.Defs.DamageDefOf.LC_PaleDamage ?? RimWorld.DamageDefOf.Burn)
                    : (LCAnomalyCore.Defs.DamageDefOf.LC_BlackDamage ?? RimWorld.DamageDefOf.Burn);
                float dmg = currentPhase >= 3 ? 20f : 14f;
                FleckMaker.ThrowLightningGlow(target.DrawPos, self.Map, 1.5f);
                FleckMaker.ThrowDustPuffThick(target.DrawPos, self.Map, 1.3f, new Color(0.95f, 0.78f, 0.25f));
                CastRadialPulse(self, target.Position, 2.3f, paleOrBlack, dmg);
            }
            else
            {
                DamageDef redOrBlack = currentPhase >= 2 && Rand.Chance(0.4f)
                    ? (LCAnomalyCore.Defs.DamageDefOf.LC_BlackDamage ?? RimWorld.DamageDefOf.Cut)
                    : (LCAnomalyCore.Defs.DamageDefOf.LC_RedDamage ?? RimWorld.DamageDefOf.Cut);
                float radius = currentPhase >= 3 ? 4.2f : (currentPhase == 2 ? 3.2f : 2.3f);
                float dmg = currentPhase >= 3 ? 24f : (currentPhase == 2 ? 18f : 14f);
                FleckMaker.ThrowDustPuffThick(self.DrawPos, self.Map, 1.6f, new Color(0.88f, 0.14f, 0.18f));
                FleckMaker.ThrowMicroSparks(target.DrawPos, self.Map);
                CastRadialPulse(self, target.Position, radius, redOrBlack, dmg);
            }
        }

        private static Pawn FindNearestHostileColonist(Pawn self, float maxDist)
        {
            var pawns = self.Map?.mapPawns?.FreeColonistsSpawned;
            if (pawns == null || pawns.Count == 0)
            {
                return null;
            }

            Pawn best = null;
            float bestDistSq = maxDist * maxDist;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn c = pawns[i];
                if (c == null || c.Dead || c.Downed || !c.Spawned)
                {
                    continue;
                }

                float dSq = c.Position.DistanceToSquared(self.Position);
                if (dSq <= bestDistSq)
                {
                    bestDistSq = dSq;
                    best = c;
                }
            }
            return best;
        }

        private static void CastRadialPulse(Pawn instigator, IntVec3 center, float radius, DamageDef dmgDef, float amount)
        {
            Map map = instigator?.Map;
            if (map == null || dmgDef == null || !center.InBounds(map))
            {
                return;
            }

            Patch_Pawn_PreApplyDamage.RunWithRedirectGuard(() =>
            {
                foreach (IntVec3 cell in GenRadial.RadialCellsAround(center, radius, true))
                {
                    if (!cell.InBounds(map))
                    {
                        continue;
                    }

                    List<Thing> things = cell.GetThingList(map);
                    for (int i = things.Count - 1; i >= 0; i--)
                    {
                        if (things[i] is Pawn victim && victim != instigator && !victim.Dead && victim.Faction != instigator.Faction)
                        {
                            DamageInfo dinfo = new DamageInfo(dmgDef, amount, 0.35f, -1f, instigator, null, instigator.def);
                            victim.TakeDamage(dinfo);
                        }
                    }
                }
            });
        }
    }
}
