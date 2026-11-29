using HarmonyLib;
using LCAnomalyCore.Comp;
using LCAnomalyStory.Components;
using System.Reflection;
using Verse;

namespace LCAnomalyStory.Patches
{
    [HarmonyPatch(typeof(CompAbnormality), nameof(CompAbnormality.Notify_Studied))]
    internal static class Patch_CompAbnormality_NotifyStudied
    {
        private static void Postfix(bool interrupted)
        {
            if (!interrupted)
            {
                StoryComponents.Development?.RecordStatistic(GameComponent_CompanyDevelopment.StatisticValidWorks, 1L);
            }
        }
    }
}
