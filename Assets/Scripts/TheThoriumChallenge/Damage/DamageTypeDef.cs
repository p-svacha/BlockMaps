using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TheThoriumChallenge
{
    public class DamageTypeDef : Def
    {
        /// <summary>
        /// How effective this type of damage is vs all creature classes.
        /// </summary>
        public Dictionary<CreatureClassDef, Effectiveness> Effectivess { get; init; }
    }

    public static class DamageTypeDefs
    {
        public static List<DamageTypeDef> GetDefs()
        {
            return new List<DamageTypeDef>()
            {
                new DamageTypeDef()
                {
                    DefName = "Pierce",
                    Label = "pierce",
                    Description = "Damage that punctures the target.",
                    Effectivess = new Dictionary<CreatureClassDef, Effectiveness>()
                    {
                        { CreatureClassDefOf.Squishy, Effectiveness.Normal },
                        { CreatureClassDefOf.Insect, Effectiveness.Normal },
                    }
                }
            };
        }
    }

    [DefOf]
    public static class DamageTypeDefOf
    {
        public static DamageTypeDef Pierce;
    }
}
