using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    public class Comp_CtfItem : EntityComp
    {
        private CompProperties_CtfItem Props => (CompProperties_CtfItem)props;

        public ItemCategoryDef Category => Props.Category;
        public ItemRarityDef Rarity => Props.Rarity;
        public float UseCost => Props.UseCost;
        public float StaminaRestored => Props.StaminaRestored;
        public float ActionPointsRestored => Props.ActionPointsRestored;
        public ModifierDef GivenModifier => Props.GivenModifier;
        public int ModifierTurns => Props.ModifierTurns;
        public EntityDef PlacedEntity => Props.PlacedEntity;
    }
}
