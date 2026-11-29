using RimWorld;
using RimWorld.Planet;
using Verse;

namespace LCAnomalyStory.Sites
{
    /// <summary>
    /// T4 旧日核心圣所遗迹站点部件：进入地图时提示最高级别警报与终局原型挑战。
    /// </summary>
    public class SitePartWorker_AbyssalOriginBranch : SitePartWorker
    {
        public override string GetArrivedLetterPart(Map map, out LetterDef preferredLetterDef, out LookTargets lookTargets)
        {
            preferredLetterDef = LetterDefOf.ThreatBig;
            lookTargets = null;
            return "LCStory_AbyssalOriginArrivedText".Translate();
        }
    }
}
