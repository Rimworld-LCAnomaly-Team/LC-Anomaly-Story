using LCAnomalyCore.GameComponent;
using Verse;

namespace LCAnomalyStory.Examinations
{
    /// <summary>中央本部/构筑部核心抑制压力波：定期在主基地触发指定房间数量的逆卡巴拉熔毁浪潮。</summary>
    public sealed class ExaminationEffect_MeltdownSurge : ExaminationEffect
    {
        public int intervalTicks = 15000;
        public int roomsPerSurge = 2;
        public int overrideDurationTicks = 3600;
        public string overlayKind;
        public string bannerKey;

        public override void OnStarted(ExaminationContext context)
        {
            context.SetLong("nextMeltdownSurgeTick", context.CurrentTick + 2500);
            ApplyOverlay(true);
        }

        public override void OnLoaded(ExaminationContext context)
        {
            ApplyOverlay(true);
        }

        public override void Tick(ExaminationContext context)
        {
            long nextTick = context.GetLong("nextMeltdownSurgeTick", 0L);
            if (nextTick <= 0L)
            {
                context.SetLong("nextMeltdownSurgeTick", context.CurrentTick + intervalTicks);
                return;
            }

            if (context.CurrentTick < nextTick)
            {
                return;
            }

            context.SetLong("nextMeltdownSurgeTick", context.CurrentTick + (intervalTicks > 0 ? intervalTicks : 15000));
            Map home = Find.AnyPlayerHomeMap ?? Find.CurrentMap;
            home?.GetComponent<MapComponent_LCQliphothMeltdown>()?.TriggerMeltdownWave(
                roomsPerSurge > 0 ? roomsPerSurge : 2,
                overrideDurationTicks > 0 ? overrideDurationTicks : 3600);
        }

        public override void OnPassed(ExaminationContext context) => ApplyOverlay(false);
        public override void OnFailed(ExaminationContext context) => ApplyOverlay(false);
        public override void OnCancelled(ExaminationContext context) => ApplyOverlay(false);

        private void ApplyOverlay(bool active)
        {
            if (overlayKind.NullOrEmpty())
            {
                return;
            }

            GameComponent_LC lc = GameComponent_LC.Instance;
            if (lc == null)
            {
                return;
            }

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
