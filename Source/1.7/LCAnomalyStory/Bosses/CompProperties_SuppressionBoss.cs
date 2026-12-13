using Verse;

namespace LCAnomalyStory.Bosses
{
    /// <summary>核心抑制 Boss（殷红迷雾 / 调律者）技能样式与阶段行为配置。</summary>
    public class CompProperties_SuppressionBoss : CompProperties
    {
        public string bossStyle = "RedMist";
        public int abilityIntervalTicks = 240;

        public CompProperties_SuppressionBoss()
        {
            compClass = typeof(CompSuppressionBoss);
        }
    }
}
