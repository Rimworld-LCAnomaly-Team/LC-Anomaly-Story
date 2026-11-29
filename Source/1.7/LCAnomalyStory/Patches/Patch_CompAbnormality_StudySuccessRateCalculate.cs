using HarmonyLib;
using LCAnomalyCore.Comp;
using LCAnomalyStory.Components;
using System.Reflection;
using Verse;

namespace LCAnomalyStory.Patches
{
    [HarmonyPatch]
    internal static class Patch_CompAbnormality_StudySuccessRateCalculate
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(CompAbnormality), "StudySuccessRateCalculate");
        }

        private static void Postfix(ref float __result)
        {
            StoryComponents.Development?.ModifyActiveExaminationStudySuccessRate(ref __result);
        }
    }
}
