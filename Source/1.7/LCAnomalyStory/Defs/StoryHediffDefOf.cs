using RimWorld;
using Verse;

namespace LCAnomalyStory.Defs
{
    /// <summary>
    /// 废弃支部剧情相关的 HediffDef 引用表。
    /// </summary>
    [DefOf]
    public static class StoryHediffDefOf
    {
        public static HediffDef LCStory_BranchDoomedStaff;

        static StoryHediffDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(StoryHediffDefOf));
        }
    }
}
