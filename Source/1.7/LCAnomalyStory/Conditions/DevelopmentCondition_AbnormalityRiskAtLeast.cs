using System;
using System.Collections.Generic;
using LCAnomalyCore.Defs;
using LCAnomalyCore.ModExtensions;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using Verse;
using CoreComponents = LCAnomalyCore.Util.Components;

namespace LCAnomalyStory.Conditions
{
    /// <summary>
    /// 要求公司已登记并接触至少指定数量达到目标危险等级（ZAYIN/TETH/HE/WAW/ALEPH）的异想体。
    /// </summary>
    public class DevelopmentCondition_AbnormalityRiskAtLeast : DevelopmentCondition
    {
        public string minRisk = "TETH";
        public int count = 1;

        public override bool IsSatisfied(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return CurrentCount() >= count;
        }

        public override string ProgressText(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return Label("LCStory_Condition_RiskCount").Formatted(minRisk) + ": " + CurrentCount() + " / " + count;
        }

        public override IEnumerable<string> ConfigErrors()
        {
            if (count < 1)
            {
                yield return "count must be at least 1";
            }
            if (RiskRank(minRisk) <= 0)
            {
                yield return "minRisk must be one of ZAYIN, TETH, HE, WAW, ALEPH";
            }
        }

        private int CurrentCount()
        {
            if (CoreComponents.LC == null)
            {
                return 0;
            }

            int requiredRank = RiskRank(minRisk);
            int matched = 0;
            foreach (ThingDef def in CoreComponents.LC.AnomalyStatusSavedDict.Keys)
            {
                if (def == null)
                {
                    continue;
                }

                AbnormalityCategoryDef cat = def.GetModExtension<ModExtension_AbnormalityCategory>()?.abnormalityCategoryDef;
                if (cat != null && RiskRank(cat.defName) >= requiredRank)
                {
                    matched++;
                }
            }
            return matched;
        }

        private static int RiskRank(string defName)
        {
            if (string.IsNullOrEmpty(defName))
            {
                return 0;
            }

            switch (defName.Trim().ToUpperInvariant())
            {
                case "ZAYIN": return 1;
                case "TETH": return 2;
                case "HE": return 3;
                case "WAW": return 4;
                case "ALEPH": return 5;
                default: return 0;
            }
        }
    }
}
