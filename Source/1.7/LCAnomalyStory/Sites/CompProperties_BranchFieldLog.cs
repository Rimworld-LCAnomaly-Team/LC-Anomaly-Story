using Verse;

namespace LCAnomalyStory.Sites
{
    /// <summary>废弃支部残存日志终端的属性定义。</summary>
    public class CompProperties_BranchFieldLog : CompProperties
    {
        public int defaultTier = 1;

        public CompProperties_BranchFieldLog()
        {
            compClass = typeof(CompBranchFieldLog);
        }
    }
}
