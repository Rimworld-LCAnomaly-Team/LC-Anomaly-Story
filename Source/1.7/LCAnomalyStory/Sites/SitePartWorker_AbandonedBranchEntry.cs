using RimWorld;
using RimWorld.Planet;
using Verse;

namespace LCAnomalyStory.Sites
{
    /// <summary>
    /// 废弃 L 社外围支部遗址（入口层）的 SitePart 描述工作器。
    /// </summary>
    public class SitePartWorker_AbandonedBranchEntry : SitePartWorker
    {
        public override string GetArrivedLetterPart(Map map, out LetterDef preferredLetterDef, out LookTargets lookTargets)
        {
            preferredLetterDef = LetterDefOf.NeutralEvent;
            MapComponent_AbandonedBranchSite branchComp = map?.GetComponent<MapComponent_AbandonedBranchSite>();
            lookTargets = branchComp != null && branchComp.isAbandonedBranchSite
                ? new LookTargets(branchComp.GetValidEntranceSpawnCell(), map)
                : (map == null ? LookTargets.Invalid : new LookTargets(map.Center, map));
            return "LCStory_SiteArrivedText".Translate();
        }
    }
}
