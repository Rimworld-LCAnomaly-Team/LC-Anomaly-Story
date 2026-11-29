using RimWorld;

namespace LCAnomalyStory.Defs
{
    /// <summary>
    /// 废弃支部剧情相关的 SitePartDef 引用表。
    /// </summary>
    [DefOf]
    public static class StorySitePartDefOf
    {
        public static SitePartDef LCStory_AbandonedBranchEntry;

        static StorySitePartDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(StorySitePartDefOf));
        }
    }
}
