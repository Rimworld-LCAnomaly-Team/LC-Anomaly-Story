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

        static StoryThingDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(StoryThingDefOf));
        }
    }
}
