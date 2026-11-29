using System;
using LCAnomalyCore.GameComponent;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using RimWorld;
using UnityEngine;
using Verse;

namespace LCAnomalyStory.Rewards
{
    /// <summary>
    /// 边缘之光独立分部终局奖励：永久激活构筑部终极增益，并向玩家提供「见证终局演职表」或「继续经营殖民地」的自由选择。
    /// </summary>
    public class DevelopmentReward_RimBranchVictory : DevelopmentReward
    {
        public override bool TryApply(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            GameComponent_LC lc = GameComponent_LC.Instance;
            if (lc == null)
            {
                return false;
            }

            lc.CompleteCoreSuppression(GameComponent_LC.CoreSuppression_Architecture);

            if (!Application.isBatchMode
                && Current.ProgramState == ProgramState.Playing
                && Find.WindowStack != null
                && !Environment.CommandLine.Contains("BatchMode", StringComparison.OrdinalIgnoreCase))
            {
                Dialog_MessageBox dialog = new Dialog_MessageBox(
                    "LCStory_VictoryDialogText".Translate(),
                    "LCStory_VictoryDialogContinue".Translate(),
                    null,
                    "LCStory_VictoryDialogShowCredits".Translate(),
                    delegate
                    {
                        string victoryText = GameVictoryUtility.MakeEndCredits(
                            "LCStory_VictoryCreditsIntro".Translate(),
                            "LCStory_VictoryCreditsEnding".Translate(),
                            null);
                        GameVictoryUtility.ShowCredits(victoryText, SongDefOf.EndCreditsSong, exitToMainMenu: false);
                    },
                    "LCStory_VictoryDialogTitle".Translate());
                Find.WindowStack.Add(dialog);
            }

            return true;
        }

        public override string Description
        {
            get
            {
                return labelKey.NullOrEmpty()
                    ? "LCStory_Reward_RimBranchVictory".Translate()
                    : labelKey.Translate();
            }
        }
    }
}
