using LCAnomalyCore.GameComponent;
using Verse;

namespace LCAnomalyStory.Examinations
{
    /// <summary>情报/安保/全屏核心抑制视觉干扰效果：激活屏幕边界滤镜、抑制横幅与可选的工作遥测遮蔽。</summary>
    public sealed class ExaminationEffect_VisualDistortion : ExaminationEffect
    {
        public string overlayKind = "Yesod";
        public string bannerKey = "LCStory_Overlay_Yesod";
        public bool hideTelemetry;

        public override void OnStarted(ExaminationContext context) => Apply(true);
        public override void OnLoaded(ExaminationContext context) => Apply(true);
        public override void OnPassed(ExaminationContext context) => Apply(false);
        public override void OnFailed(ExaminationContext context) => Apply(false);
        public override void OnCancelled(ExaminationContext context) => Apply(false);

        private void Apply(bool active)
        {
            GameComponent_LC lc = GameComponent_LC.Instance;
            if (lc == null)
            {
                return;
            }

            if (hideTelemetry)
            {
                lc.SuppressionHideTelemetry = active;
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
