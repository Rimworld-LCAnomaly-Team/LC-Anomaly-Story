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
        public static SitePartDef LCStory_DeepBranchRuin;
        public static SitePartDef LCStory_SunkenVaultBranch;
        public static SitePartDef LCStory_AbyssalOriginBranch;

        static StorySitePartDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(StorySitePartDefOf));
        }
    }
}
