using System.Collections.Generic;
using LCAnomalyCore.Comp.Pawns;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using RimWorld;
using Verse;

namespace LCAnomalyStory.Conditions
{
    /// <summary>
    /// 要求殖民地至少拥有指定名达到目标综合等级（I=1 .. V=5）的在编员工。
    /// </summary>
    public class DevelopmentCondition_EmployeeLevelAtLeast : DevelopmentCondition
    {
        public int minLevel = 2;
        public int count = 1;

        public override bool IsSatisfied(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return CurrentCount() >= count;
        }

        public override string ProgressText(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return Label("LCStory_Condition_EmployeeLevel").Formatted(RomanLevel(minLevel)) + ": " + CurrentCount() + " / " + count;
        }

        public override IEnumerable<string> ConfigErrors()
        {
            if (minLevel < 1 || minLevel > 6)
            {
                yield return "minLevel must be between 1 and 6";
            }
            if (count < 1)
            {
                yield return "count must be at least 1";
            }
        }

        private int CurrentCount()
        {
            int matched = 0;
            foreach (Pawn pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists)
            {
                CompPawnStatus status = pawn?.GetComp<CompPawnStatus>();
                if (status != null && status.Enabled && (int)status.SingleLevel >= minLevel)
                {
                    matched++;
                }
            }
            return matched;
        }

        private static string RomanLevel(int level)
        {
            switch (level)
            {
                case 1: return "I";
                case 2: return "II";
                case 3: return "III";
                case 4: return "IV";
                case 5: return "V";
                case 6: return "EX";
                default: return level.ToString();
            }
        }
    }
}
