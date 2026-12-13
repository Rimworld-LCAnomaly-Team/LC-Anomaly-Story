using RimWorld;
using Verse;

namespace LCAnomalyStory.Defs
{
    /// <summary>
    /// 废弃支部遗址专属建筑的 ThingDef 引用表。
    /// </summary>
    [DefOf]
    public static class StoryThingDefOf
    {
        public static ThingDef LCStory_BranchMainTerminal;
        public static ThingDef LCStory_BranchCogitoCache;
        public static ThingDef LCStory_BranchDeepCoreVault;
        public static ThingDef LCStory_BranchEgoArmoryVault;
        public static ThingDef LCStory_BranchOriginLightVault;
        public static ThingDef LCStory_BranchFieldLog;

        static StoryThingDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(StoryThingDefOf));
        }
    }
}
