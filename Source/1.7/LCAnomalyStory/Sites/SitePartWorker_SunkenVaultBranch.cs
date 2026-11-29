using RimWorld;
using RimWorld.Planet;
using Verse;

namespace LCAnomalyStory.Sites
{
    /// <summary>
    /// T3 沉没高压 E.G.O 军械库遗址站点部件：进入地图时提示三级警报与高阶封锁档案。
    /// </summary>
    public class SitePartWorker_SunkenVaultBranch : SitePartWorker
    {
        public override string GetArrivedLetterPart(Map map, out LetterDef preferredLetterDef, out LookTargets lookTargets)
        {
            preferredLetterDef = LetterDefOf.ThreatBig;
            lookTargets = null;
            return "LCStory_SunkenVaultArrivedText".Translate();
        }
    }
}
