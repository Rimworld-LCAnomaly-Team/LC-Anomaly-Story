using HarmonyLib;
using LCAnomalyStory.Compatibility;
using RimWorld;
using Verse;

namespace LCAnomalyStory.Patches
{
    [HarmonyPatch(typeof(ResearchManager), nameof(ResearchManager.SetCurrentProject))]
    internal static class Patch_ResearchManager_SetCurrentProject
    {
        private static bool Prefix(ResearchProjectDef proj)
        {
            if (!ManagedResearchUtility.IsManaged(proj))
            {
                return true;
            }
            Messages.Message("LCStory_ResearchManagedExternally".Translate(proj.LabelCap), MessageTypeDefOf.RejectInput, false);
            return false;
        }
    }
}
