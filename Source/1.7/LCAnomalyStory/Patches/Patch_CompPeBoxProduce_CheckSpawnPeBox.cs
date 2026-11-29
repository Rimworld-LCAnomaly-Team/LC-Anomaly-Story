using HarmonyLib;
using LCAnomalyCore.Comp;
using LCAnomalyStory.Components;
using System.Reflection;
using Verse;

namespace LCAnomalyStory.Patches
{
    [HarmonyPatch(typeof(CompPeBoxProduce), nameof(CompPeBoxProduce.CheckSpawnPeBox))]
    internal static class Patch_CompPeBoxProduce_CheckSpawnPeBox
    {
        private static void Postfix(CompPeBoxProduce __instance, Pawn studier, int amount)
        {
            if (studier != null && amount > 0 && __instance.Props.peBoxDef != null)
            {
                StoryComponents.Development?.RecordStatistic(GameComponent_CompanyDevelopment.StatisticPeBoxProduced, amount);
            }
        }
    }
}
