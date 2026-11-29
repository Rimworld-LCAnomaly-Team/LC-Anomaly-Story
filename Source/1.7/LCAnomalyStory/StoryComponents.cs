using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using LCAnomalyCore.Buildings;
using LCAnomalyCore.Comp;
using LCAnomalyCore.Defs;
using LCAnomalyCore.GameComponent;
using LCAnomalyCore.Util;
using LCAnomalyStory.Compatibility;
using LCAnomalyStory.Components;
using Verse;

namespace LCAnomalyStory
{
    public static class StoryComponents
    {
        public static GameComponent_CompanyDevelopment Development
        {
            get { return Current.Game == null ? null : Current.Game.GetComponent<GameComponent_CompanyDevelopment>(); }
        }
    }
}
