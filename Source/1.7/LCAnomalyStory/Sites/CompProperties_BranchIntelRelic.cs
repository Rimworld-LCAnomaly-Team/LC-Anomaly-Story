using Verse;

namespace LCAnomalyStory.Sites
{
    /// <summary>
    /// 废弃支部可交互档案装置组件属性。
    /// </summary>
    public class CompProperties_BranchIntelRelic : CompProperties
    {
        public BranchIntelUnlockKind unlockKind = BranchIntelUnlockKind.MainTerminal;
        public int workTicks = 180;

        public CompProperties_BranchIntelRelic()
        {
            compClass = typeof(CompBranchIntelRelic);
        }
    }
}
