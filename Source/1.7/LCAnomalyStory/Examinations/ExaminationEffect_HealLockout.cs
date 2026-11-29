using System.Collections.Generic;
using LCAnomalyCore.GameComponent;
using RimWorld;
using UnityEngine;
using Verse;

namespace LCAnomalyStory.Examinations
{
    /// <summary>考核期间封锁所有部门核心房间再生治疗（安保部核心抑制）。</summary>
    public sealed class ExaminationEffect_HealLockout : ExaminationEffect
    {
        public override void OnStarted(ExaminationContext context) => SetLocked(true);
        public override void OnLoaded(ExaminationContext context) => SetLocked(true);
        public override void OnPassed(ExaminationContext context) => SetLocked(false);
        public override void OnFailed(ExaminationContext context) => SetLocked(false);
        public override void OnCancelled(ExaminationContext context) => SetLocked(false);

        private static void SetLocked(bool locked)
        {
            if (GameComponent_LC.Instance != null)
            {
                GameComponent_LC.Instance.SuppressionHealLocked = locked;
            }
        }
    }
}
