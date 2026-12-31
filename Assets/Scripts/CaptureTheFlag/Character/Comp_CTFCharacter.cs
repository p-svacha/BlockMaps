using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    public class Comp_CtfCharacter : EntityComp
    {
        private CompProperties_CtfCharacter Props => (CompProperties_CtfCharacter)props;

        public CharacterTypeDef Type => Props.Type;
        public Sprite Avatar => Props.Avatar;
        public float MaxActionPoints => Props.MaxActionPoints;
        public float MaxEnergy => Props.MaxEnergy;
        public int GetBaseSkillLevel(SkillDef def) => Props.SkillLevels[def];
        public bool HasSpecialAbility(AbilityDef def) => Props.SpecialAbilities.Contains(def);
    }
}
