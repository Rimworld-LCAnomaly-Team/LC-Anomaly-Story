using System.Collections.Generic;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using RimWorld;
using Verse;
using Verse.AI;

namespace LCAnomalyStory.Sites
{
    /// <summary>
    /// 废弃支部可交互档案遗物组件：支持右键指派破译/回收操作并在完成后推进 Phase 0 发展节点。
    /// </summary>
    public class CompBranchIntelRelic : ThingComp
    {
        private bool extracted;

        public CompProperties_BranchIntelRelic Props => (CompProperties_BranchIntelRelic)props;

        public bool Extracted => extracted;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref extracted, "extracted", false);
        }

        public override string CompInspectStringExtra()
        {
            return extracted
                ? "LCStory_BranchRelicInspectDone".Translate()
                : "LCStory_BranchRelicInspectReady".Translate();
        }

        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            foreach (FloatMenuOption opt in base.CompFloatMenuOptions(selPawn))
            {
                yield return opt;
            }

            if (extracted || selPawn == null || !selPawn.IsColonistPlayerControlled || selPawn.Dead || StoryJobDefOf.LCStory_InspectBranchRelic == null)
            {
                yield break;
            }

            string actionLabel = Props.unlockKind switch
            {
                BranchIntelUnlockKind.MainTerminal => "LCStory_Action_DecryptMainTerminal".Translate(),
                BranchIntelUnlockKind.DeepBranchCore => "LCStory_Action_RecoverDeepCoreVault".Translate(),
                BranchIntelUnlockKind.SunkenVault => "LCStory_Action_RecoverSunkenVault".Translate(),
                BranchIntelUnlockKind.AbyssalOriginCore => "LCStory_Action_RecoverAbyssalOrigin".Translate(),
                _ => "LCStory_Action_RecoverCogitoCache".Translate()
            };

            if (!selPawn.CanReach(parent, PathEndMode.Touch, Danger.Some))
            {
                yield return new FloatMenuOption(actionLabel + " (" + "NoPath".Translate() + ")", null);
                yield break;
            }

            yield return FloatMenuUtility.DecoratePrioritizedTask(
                new FloatMenuOption(actionLabel, delegate
                {
                    Job job = JobMaker.MakeJob(StoryJobDefOf.LCStory_InspectBranchRelic, parent);
                    selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                }),
                selPawn,
                parent);
        }

        public void CompleteExtraction(Pawn actor)
        {
            if (extracted)
            {
                return;
            }

            extracted = true;
            GameComponent_CompanyDevelopment dev = StoryComponents.Development;
            Map map = parent?.MapHeld;
            IntVec3 pos = parent != null ? parent.PositionHeld : IntVec3.Invalid;
            string actorName = actor != null ? actor.LabelShortCap : "LCStory_BranchUnknownColonist".Translate().ToString();

            if (Props.unlockKind == BranchIntelUnlockKind.MainTerminal)
            {
                dev?.RecordStatistic(GameComponent_CompanyDevelopment.StatisticBranchTerminalHacked, 1L);
                Find.LetterStack.ReceiveLetter(
                    "LCStory_LetterMainTerminalTitle".Translate(),
                    "LCStory_LetterMainTerminalBody".Translate(actorName),
                    LetterDefOf.PositiveEvent,
                    parent);
            }
            else if (Props.unlockKind == BranchIntelUnlockKind.DeepBranchCore)
            {
                SpawnDeepVaultSupplies(map, pos);
                dev?.RecordStatistic(GameComponent_CompanyDevelopment.StatisticBranchDeepCoreRecovered, 1L);
                Find.LetterStack.ReceiveLetter(
                    "LCStory_LetterDeepCoreVaultTitle".Translate(),
                    "LCStory_LetterDeepCoreVaultBody".Translate(actorName),
                    LetterDefOf.PositiveEvent,
                    parent);
            }
            else if (Props.unlockKind == BranchIntelUnlockKind.SunkenVault)
            {
                SpawnSunkenVaultSupplies(map, pos);
                dev?.RecordStatistic(GameComponent_CompanyDevelopment.StatisticBranchSunkenVaultRecovered, 1L);
                Find.LetterStack.ReceiveLetter(
                    "LCStory_LetterSunkenVaultTitle".Translate(),
                    "LCStory_LetterSunkenVaultBody".Translate(actorName),
                    LetterDefOf.PositiveEvent,
                    parent);
            }
            else if (Props.unlockKind == BranchIntelUnlockKind.AbyssalOriginCore)
            {
                SpawnAbyssalOriginSupplies(map, pos);
                dev?.RecordStatistic(GameComponent_CompanyDevelopment.StatisticBranchAbyssalOriginRecovered, 1L);
                Find.LetterStack.ReceiveLetter(
                    "LCStory_LetterAbyssalOriginTitle".Translate(),
                    "LCStory_LetterAbyssalOriginBody".Translate(actorName),
                    LetterDefOf.PositiveEvent,
                    parent);
            }
            else
            {
                SpawnRecoverySupplies(map, pos);
                dev?.RecordStatistic(GameComponent_CompanyDevelopment.StatisticBranchCogitoRecovered, 1L);
                Find.LetterStack.ReceiveLetter(
                    "LCStory_LetterCogitoCacheTitle".Translate(),
                    "LCStory_LetterCogitoCacheBody".Translate(actorName),
                    LetterDefOf.PositiveEvent,
                    parent);
            }

            dev?.EvaluateAvailableNodes();
        }

        private static void SpawnRecoverySupplies(Map map, IntVec3 pos)
        {
            if (map == null || !pos.InBounds(map))
            {
                return;
            }

            TryDropThing(map, pos, RimWorld.ThingDefOf.MedicineIndustrial, 3);
            TryDropThing(map, pos, RimWorld.ThingDefOf.ComponentIndustrial, 2);
            ThingDef cogitoDef = DefDatabase<ThingDef>.GetNamedSilentFail("Cogito");
            if (cogitoDef != null)
            {
                TryDropThing(map, pos, cogitoDef, 2);
            }
        }

        private static void SpawnDeepVaultSupplies(Map map, IntVec3 pos)
        {
            if (map == null || !pos.InBounds(map))
            {
                return;
            }

            TryDropThing(map, pos, RimWorld.ThingDefOf.ComponentSpacer, 2);
            TryDropThing(map, pos, RimWorld.ThingDefOf.ComponentIndustrial, 4);
            TryDropThing(map, pos, RimWorld.ThingDefOf.MedicineUltratech, 2);
            ThingDef moduleDef = DefDatabase<ThingDef>.GetNamedSilentFail("EnkephalinModule");
            if (moduleDef != null)
            {
                TryDropThing(map, pos, moduleDef, 4);
            }
            ThingDef peBoxDef = DefDatabase<ThingDef>.GetNamedSilentFail("EnkephalinBox");
            if (peBoxDef != null)
            {
                TryDropThing(map, pos, peBoxDef, 25);
            }
        }

        private static void SpawnSunkenVaultSupplies(Map map, IntVec3 pos)
        {
            if (map == null || !pos.InBounds(map))
            {
                return;
            }

            TryDropThing(map, pos, RimWorld.ThingDefOf.ComponentSpacer, 4);
            TryDropThing(map, pos, RimWorld.ThingDefOf.MedicineUltratech, 4);
            TryDropThing(map, pos, DefDatabase<ThingDef>.GetNamedSilentFail("KCorpAmpoule"), 3);
            TryDropThing(map, pos, DefDatabase<ThingDef>.GetNamedSilentFail("EnkephalinModule"), 8);
            TryDropThing(map, pos, DefDatabase<ThingDef>.GetNamedSilentFail("EnkephalinBox"), 45);
            TryDropThing(map, pos, DefDatabase<ThingDef>.GetNamedSilentFail("Cogito"), 3);

            string[] egoWeapons =
            {
                "EgoWeapon_BigBird",
                "EgoWeapon_BurrowingHeaven",
                "EgoWeapon_DerFreischutz",
                "EgoWeapon_LittleRedRidingHoodedMercenary",
                "EgoWeapon_FuneralOfDeadButterflies",
                "EgoWeapon_SnowQueen"
            };
            TryDropSingleGear(map, pos, egoWeapons.RandomElement(), QualityCategory.Good);
        }

        private static void SpawnAbyssalOriginSupplies(Map map, IntVec3 pos)
        {
            if (map == null || !pos.InBounds(map))
            {
                return;
            }

            TryDropThing(map, pos, RimWorld.ThingDefOf.ComponentSpacer, 6);
            TryDropThing(map, pos, RimWorld.ThingDefOf.MedicineUltratech, 6);
            TryDropThing(map, pos, DefDatabase<ThingDef>.GetNamedSilentFail("KCorpAmpoule"), 6);
            TryDropThing(map, pos, DefDatabase<ThingDef>.GetNamedSilentFail("EnkephalinModule"), 12);
            TryDropThing(map, pos, DefDatabase<ThingDef>.GetNamedSilentFail("EnkephalinBox"), 75);
            TryDropThing(map, pos, DefDatabase<ThingDef>.GetNamedSilentFail("BrainSpinalNerve"), 2);

            string[] apexGear =
            {
                "EgoWeapon_NothingThere",
                "EgoWeapon_JudgementBird",
                "Apparel_NothingThereSuit",
                "Apparel_JudgementBirdSuit"
            };
            TryDropSingleGear(map, pos, apexGear.RandomElement(), QualityCategory.Excellent);
        }

        private static void TryDropSingleGear(Map map, IntVec3 pos, string defName, QualityCategory quality)
        {
            if (defName.NullOrEmpty())
            {
                return;
            }

            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null)
            {
                return;
            }

            ThingDef stuff = def.MadeFromStuff ? (GenStuff.DefaultStuffFor(def) ?? ThingDefOf.Steel) : null;
            Thing thing = ThingMaker.MakeThing(def, stuff);
            thing.TryGetComp<CompQuality>()?.SetQuality(quality, ArtGenerationContext.Outsider);
            GenPlace.TryPlaceThing(thing, pos, map, ThingPlaceMode.Near);
        }

        private static void TryDropThing(Map map, IntVec3 pos, ThingDef def, int count)
        {
            if (def == null || count <= 0)
            {
                return;
            }

            Thing thing = ThingMaker.MakeThing(def);
            thing.stackCount = count;
            GenPlace.TryPlaceThing(thing, pos, map, ThingPlaceMode.Near);
        }
    }
}
