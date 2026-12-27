using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TheThoriumChallenge
{
    public class CompProperties_Creature : CompProperties
    {
        public CompProperties_Creature()
        {
            CompClass = typeof(Comp_Creature);
        }

        /// <summary>
        /// The abilities the creature will have learned when spawned.
        /// </summary>
        public List<AbilityDef> InternalizedAbilities { get; init; }

        /// <summary>
        /// The classes the creature has.
        /// </summary>
        public List<CreatureClassDef> Classes { get; init; }

        /// <summary>
        /// The maximum HP the creature has per level.
        /// </summary>
        public float HPPerLevel { get; init; } = 1f;

        /// <summary>
        /// Reduces the time that moving costs. The higher the value, the less time it costs.
        /// </summary>
        public float MovementSpeed { get; init; } = 1f;

        /// <summary>
        /// The damage of bite-based abilities per level.
        /// </summary>
        public float BiteStrengthPerLevel { get; init; } = 0f;

        /// <summary>
        /// How many XP the creature gives per level.
        /// </summary>
        public int XpPerLevel { get; init; } = 0;

        public override CompProperties Clone()
        {
            return new CompProperties_Creature()
            {
                CompClass = this.CompClass,
                InternalizedAbilities = new List<AbilityDef>(this.InternalizedAbilities),
                Classes = new List<CreatureClassDef>(this.Classes),
                HPPerLevel = this.HPPerLevel,
                MovementSpeed = this.MovementSpeed,
                BiteStrengthPerLevel = this.BiteStrengthPerLevel,
                XpPerLevel = this.XpPerLevel
            };
        }
    }
}
