using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
        public ItemRarityDef Rarity => ItemComp.Rarity;
        public ItemSlot Slot => Category.Slot;
        public CharacterTypeDef UsableBy => ItemComp.UsableBy;
        public string UsableByText => $"Only for {UsableBy.Label}s";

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

        public override void OnDeregister()
        {
            if (Match != null) Match.Items.Remove(this);
        }

        #endregion

        #region Actions

        /// <summary>
        /// The effect that gets triggered when the given character uses this item. They don't have to hold it.
        /// </summary>
        public virtual void TriggerUseEffect(CtfCharacter character)
        {
            if (ItemComp.GivenModifiers.Count > 0) character.AddModifier(character.Match.ChooseRandomly(() => ItemComp.GivenModifiers.RandomElement()), ItemComp.ModifierTurns); // First, because it can raise the maximum
            character.AddEnergy(ItemComp.EnergyRestored);
            character.AddActionPoints(ItemComp.ActionPointsRestored);
        }

        /// <summary>
        /// Returns the modifier that the given character has as long as they hold this item, or null if there is none.
        /// </summary>
        protected virtual ModifierDef GetModifierWhileHeld(CtfCharacter holder) => Category.WorksWhileHeld ? ItemComp.GivenModifiers.FirstOrDefault() : null;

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
        public virtual void OnDropped(CtfCharacter character)
        {
            ModifierDef modifier = GetModifierWhileHeld(character);
            if (modifier != null && character.HasModifier(modifier)) character.RemoveModifier(modifier); // Can already have ended
        }

        #endregion

        #region Getters

        /// <summary>
        /// The text with everything about this item that is shown in its tooltip below the name.
        /// </summary>
        public string TooltipText
        {
            get
            {
                string smallGap = "<size=50%>\n</size>";
                string text = $"{UiColors.SetColor(Category.LabelCap, ItemRarityDefOf.Common.Color)}\n{smallGap}{Description}\n{smallGap}{UiColors.SetColor(Rarity.LabelCap, Rarity.Color)}";
                if (Category.RequiredInteraction > SkillValues.INTERACTION_ITEM_SLOT[Slot]) text += "\n" + UiColors.SetColor(SkillDefOf.Interaction.GetRequirementText((int)Category.RequiredInteraction), UiColors.NOT_INTERACTABLE); // Else everyone who can hold it can also use it
                if (UsableBy != null) text += "\n" + UiColors.SetColor(UsableByText, UiColors.NOT_INTERACTABLE);
                return text;
            }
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
