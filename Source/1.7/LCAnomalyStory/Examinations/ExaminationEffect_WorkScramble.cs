using LCAnomalyCore.GameComponent;
using Verse;

namespace LCAnomalyStory.Examinations
{
    /// <summary>控制部核心抑制：期间工作面板的四种工作方式将按隐藏映射规则周期性错位，扰乱常规管理节奏。</summary>
    public sealed class ExaminationEffect_WorkScramble : ExaminationEffect
    {
        public int rotateIntervalTicks = 12000;
        public string overlayKind = "Malkuth";
        public string bannerKey = "LCStory_Overlay_Malkuth";

        public override void OnStarted(ExaminationContext context)
        {
            int seed = Rand.RangeInclusive(1, 3);
            context.SetLong("workScrambleSeed", seed);
            Apply(true, seed);
        }

        public override void OnLoaded(ExaminationContext context)
        {
            int seed = (int)context.GetLong("workScrambleSeed", 1L);
            Apply(true, seed);
        }

        public override void Tick(ExaminationContext context)
        {
            int interval = rotateIntervalTicks > 0 ? rotateIntervalTicks : 12000;
            long lastSwitch = context.GetLong("workScrambleLastTick", 0L);
            if (lastSwitch <= 0L)
            {
                context.SetLong("workScrambleLastTick", context.CurrentTick);
                return;
            }

            if (context.CurrentTick - lastSwitch >= interval)
            {
                int seed = (int)((context.GetLong("workScrambleSeed", 1L) % 3L) + 1L);
                context.SetLong("workScrambleSeed", seed);
                context.SetLong("workScrambleLastTick", context.CurrentTick);
                Apply(true, seed);
            }
        }

        public override void OnPassed(ExaminationContext context) => Apply(false, 0);
        public override void OnFailed(ExaminationContext context) => Apply(false, 0);
        public override void OnCancelled(ExaminationContext context) => Apply(false, 0);

        private void Apply(bool active, int seed)
        {
            GameComponent_LC lc = GameComponent_LC.Instance;
            if (lc == null)
            {
                return;
            }

            lc.SuppressionWorkScrambled = active;
            lc.SuppressionWorkScrambleSeed = active ? seed : 0;
            if (active)
            {
                lc.ActiveSuppressionOverlayKind = overlayKind;
                lc.ActiveSuppressionBannerText = !bannerKey.NullOrEmpty() ? bannerKey.Translate().ToString() : null;
            }
            else if (lc.ActiveSuppressionOverlayKind == overlayKind)
            {
                lc.ActiveSuppressionOverlayKind = null;
                lc.ActiveSuppressionBannerText = null;
            }
        }
    }
}
