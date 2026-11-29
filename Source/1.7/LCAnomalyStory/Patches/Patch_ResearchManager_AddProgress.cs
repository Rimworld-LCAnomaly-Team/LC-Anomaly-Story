using HarmonyLib;
using LCAnomalyStory.Compatibility;
using RimWorld;
using Verse;

namespace LCAnomalyStory.Patches
{
    [HarmonyPatch(typeof(ResearchManager), nameof(ResearchManager.AddProgress))]
    internal static class Patch_ResearchManager_AddProgress
    {
        private static bool Prefix(ResearchProjectDef proj)
        {
            return !ManagedResearchUtility.IsManaged(proj);
        }
    }
}
