using RimWorld;
using RimWorld.Planet;
using Verse;

namespace LCAnomalyStory.Sites
{
    /// <summary>
    /// T2 失控中层支部遗址的 SitePart 描述工作器：生成进入提示并将镜头聚焦至南门外接驳区。
    /// </summary>
    public class SitePartWorker_DeepBranchRuin : SitePartWorker
    {
        public override string GetArrivedLetterPart(Map map, out LetterDef preferredLetterDef, out LookTargets lookTargets)
        {
            preferredLetterDef = LetterDefOf.ThreatBig;
            MapComponent_AbandonedBranchSite branchComp = map?.GetComponent<MapComponent_AbandonedBranchSite>();
            lookTargets = branchComp != null && branchComp.isAbandonedBranchSite
                ? new LookTargets(branchComp.GetValidEntranceSpawnCell(), map)
                : (map == null ? LookTargets.Invalid : new LookTargets(map.Center, map));
            return "LCStory_DeepBranchArrivedText".Translate();
        }
    }
}
