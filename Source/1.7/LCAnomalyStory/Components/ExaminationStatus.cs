using System;
using System.Collections.Generic;
using System.Linq;
using LCAnomalyStory.Compatibility;
using LCAnomalyStory.Defs;
using LCAnomalyStory.Examinations;
using RimWorld;
using Verse;

namespace LCAnomalyStory.Components
{
    public enum ExaminationStatus
    {
        Inactive,
        Active,
        Cooldown,
        Passed
    }
}
