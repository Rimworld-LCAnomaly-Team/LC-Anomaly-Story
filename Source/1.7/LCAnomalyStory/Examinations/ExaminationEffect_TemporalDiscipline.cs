using LCAnomalyCore.GameComponent;
using Verse;

namespace LCAnomalyStory.Examinations
{
    /// <summary>记录部核心抑制：启用高熵时序戒律，考核期间暂停时间流速将对全设施殖民者施加精神反噬。</summary>
    public sealed class ExaminationEffect_TemporalDiscipline : ExaminationEffect
    {
        public string overlayKind = "Hokma";
        public string bannerKey = "LCStory_Overlay_Hokma";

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

            lc.SuppressionTimeLockActive = active;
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
