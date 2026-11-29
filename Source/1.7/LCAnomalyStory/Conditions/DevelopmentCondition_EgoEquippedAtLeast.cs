using System.Collections.Generic;
using LCAnomalyCore.Comp;
using LCAnomalyCore.ModExtensions;
using LCAnomalyStory.Components;
using LCAnomalyStory.Defs;
using RimWorld;
using Verse;

namespace LCAnomalyStory.Conditions
{
    /// <summary>
    /// 要求殖民地至少有指定数量的在编殖民者穿戴 E.G.O 护甲或装备 E.G.O 武器。
    /// </summary>
    public class DevelopmentCondition_EgoEquippedAtLeast : DevelopmentCondition
    {
        public int count = 1;

        public override bool IsSatisfied(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return CurrentCount() >= count;
        }

        public override string ProgressText(GameComponent_CompanyDevelopment component, CompanyDevelopmentDef node)
        {
            return Label("LCStory_Condition_EgoEquipped") + ": " + CurrentCount() + " / " + count;
        }

        public override IEnumerable<string> ConfigErrors()
        {
            if (count < 1)
            {
                yield return "count must be at least 1";
            }
        }

        private static int CurrentCount()
        {
            int matched = 0;
            foreach (Pawn pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists)
            {
                if (HasAnyEgoGear(pawn))
                {
                    matched++;
                }
            }
            return matched;
        }

        private static bool HasAnyEgoGear(Pawn pawn)
        {
            if (pawn == null)
            {
                return false;
            }

            if (pawn.equipment?.Primary != null)
            {
                ThingDef primaryDef = pawn.equipment.Primary.def;
                if (primaryDef.HasModExtension<FourColorWeaponExtension>()
                    || (primaryDef.defName != null && primaryDef.defName.StartsWith("EgoWeapon_")))
                {
                    return true;
                }
            }

            List<Apparel> worn = pawn.apparel?.WornApparel;
            if (worn != null)
            {
                for (int i = 0; i < worn.Count; i++)
                {
                    Apparel ap = worn[i];
                    if (ap?.TryGetComp<CompEgoSuit>() != null)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
