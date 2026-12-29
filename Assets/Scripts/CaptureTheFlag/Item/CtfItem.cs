using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    public class CtfItem : Entity
    {
        // Context
        protected CtfMatch Match;
        new public CtfCharacter Holder => (CtfCharacter)base.Holder;

        // Components
        public Comp_CtfItem ItemComp { get; private set; }
        public ItemCategoryDef Category => ItemComp.Category;
        public ItemRarityDef Rarity => Def.GetCompProperties<CompProperties_CtfItem>().Rarity; // Not from the comp, because ghost markers don't have any

        // Animation
        private const float ROTATION_SPEED = 20f;
        private float RotationOffset;
        private const float BOB_SPEED = 2f;
        private const float BOB_HEIGHT = 0.1f;
        private float BobOffset;

        #region Init

        protected override void OnCompInitialized(EntityComp comp)
        {
            base.OnCompInitialized(comp);

            if (comp is Comp_CtfItem item) ItemComp = item;
        }

        protected override void OnGameObjectInitialized()
        {
            // Set rarity color and item texture on model
            MeshRenderer.materials[0].color = Rarity.Color;
            MeshRenderer.materials[1].mainTexture = UiSprite.texture;
        }

        public void OnMatchReady(CtfMatch match)
        {
            Match = match;
        }

        #endregion

        #region Actions

        /// <summary>
        /// The effect that gets triggered when this item is used.
        /// </summary>
        public virtual void TriggerUseEffect()
        {
            Holder.AddStamina(ItemComp.StaminaRestored);
            Holder.AddActionPoints(ItemComp.ActionPointsRestored);
            if (ItemComp.GivenModifier != null) Holder.AddModifier(ItemComp.GivenModifier, ItemComp.ModifierTurns);
        }

        /// <summary>
        /// Returns the modifier that the given character has as long as they hold this item, or null if there is none.
        /// </summary>
        protected virtual ModifierDef GetModifierWhileHeld(CtfCharacter holder) => Category == ItemCategoryDefOf.Passive ? ItemComp.GivenModifier : null;

        /// <summary>
        /// The amount of turns that the modifier lasts while holding this item.
        /// </summary>
        protected virtual int GetModifierTurnsWhileHeld(CtfCharacter holder) => Modifier.NO_LIMIT;

        /// <summary>
        /// Gets called when a character starts holding this item.
        /// </summary>
        public virtual void OnPickedUp(CtfCharacter character)
        {
            ModifierDef modifier = GetModifierWhileHeld(character);
            if (modifier != null) character.AddModifier(modifier, GetModifierTurnsWhileHeld(character));
        }

        /// <summary>
        /// Gets called when a character stops holding this item.
        /// </summary>
        public void OnDropped(CtfCharacter character)
        {
            ModifierDef modifier = GetModifierWhileHeld(character);
            if (modifier != null && character.HasModifier(modifier)) character.RemoveModifier(modifier); // Can already have ended
        }

        #endregion

        #region Render

        public override void Render(float alpha)
        {
            UpdateMeshObjectTransform();
        }

        protected override void SetMeshObjectTransform(Vector3 position, Quaternion rotation)
        {
            // Rotate the object
            RotationOffset += ROTATION_SPEED * Time.deltaTime;
            if (RotationOffset > 360) RotationOffset -= 360;
            MeshObject.transform.rotation = Quaternion.Euler(rotation.eulerAngles + new Vector3(0, RotationOffset, 0));

            // Bob up and down
            BobOffset += BOB_SPEED * Time.deltaTime;
            float bobHeight = Mathf.Sin(BobOffset) * BOB_HEIGHT;
            MeshObject.transform.position = new Vector3(position.x, position.y + bobHeight, position.z);
        }

        #endregion
    }
}
