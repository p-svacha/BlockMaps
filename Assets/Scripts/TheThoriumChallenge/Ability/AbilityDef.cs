using BlockmapFramework;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TheThoriumChallenge
{
    public class AbilityDef : Def
    {
        /// <summary>
        /// The class that will be instantiated when assigning this ability to a creature.
        /// </summary>
        public Type AbilityClass { get; init; } = null;
    }

    public static class AbilityDefs
    {
        public static List<AbilityDef> GetDefs()
        {
            return new List<AbilityDef>()
            {
                new AbilityDef() { DefName="Move", AbilityClass = typeof(Ability_Move) },
                new AbilityDef() { DefName="Bite", AbilityClass = typeof(Ability_Bite) }
            };
        }
    }

    [DefOf]
    public static class AbilityDefOf
    {
        public static AbilityDef Move;
        public static AbilityDef Bite;
    }
}
