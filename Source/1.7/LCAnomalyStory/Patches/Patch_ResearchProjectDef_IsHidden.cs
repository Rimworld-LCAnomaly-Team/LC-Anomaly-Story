using HarmonyLib;
using LCAnomalyStory.Compatibility;
using RimWorld;
using Verse;

namespace LCAnomalyStory.Patches
{
    [HarmonyPatch(typeof(ResearchProjectDef), "get_IsHidden")]
    internal static class Patch_ResearchProjectDef_IsHidden
    {
        private static void Postfix(ResearchProjectDef __instance, ref bool __result)
        {
            if (ManagedResearchUtility.IsManaged(__instance))
            {
                __result = true;
            }
        }
    }
}
