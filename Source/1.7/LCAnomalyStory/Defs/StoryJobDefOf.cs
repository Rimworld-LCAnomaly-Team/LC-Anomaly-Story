using RimWorld;
using Verse;

namespace LCAnomalyStory.Defs
{
    /// <summary>
    /// 废弃支部剧情相关的 JobDef 引用表。
    /// </summary>
    [DefOf]
    public static class StoryJobDefOf
    {
        public static JobDef LCStory_InspectBranchRelic;

        static StoryJobDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(StoryJobDefOf));
        }
    }
}
