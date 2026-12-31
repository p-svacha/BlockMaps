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
        public ItemCategoryDef Category => Def.GetCompProperties<CompProperties_CtfItem>().Category; // Not from the comp, because ghost markers don't have any
        public ItemRarityDef Rarity => Def.GetCompProperties<CompProperties_CtfItem>().Rarity;
        public ItemSlot Slot => Category.Slot;
        public CharacterTypeDef UsableBy => Def.GetCompProperties<CompProperties_CtfItem>().UsableBy;
        public string UsableByText => $"Only for {UsableBy.Label}s";

        // Animation
        private const float ROTATION_SPEED = 20f;
        private float RotationOffset;
        private const float BOB_SPEED = 2f;
        private const float BOB_HEIGHT = 0.1f;
        private float BobOffset;

        // Throw
        private const float THROW_SPEED = 10f; // Tiles per second
        private const float THROW_HEIGHT = 0.3f; // Highest point of the curve, relative to the distance
        private Vector3 ThrowStartPosition;
        private float ThrowStartTime = float.MinValue;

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
            if (ItemComp.GivenModifier != null) character.AddModifier(ItemComp.GivenModifier, ItemComp.ModifierTurns); // First, because it can raise the maximum
            character.AddEnergy(ItemComp.EnergyRestored);
            character.AddActionPoints(ItemComp.ActionPointsRestored);
        }

        /// <summary>
        /// Returns the modifier that the given character has as long as they hold this item, or null if there is none.
        /// </summary>
        protected virtual ModifierDef GetModifierWhileHeld(CtfCharacter holder) => Category.WorksWhileHeld ? ItemComp.GivenModifier : null;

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

        #region Render

        /// <summary>
        /// Lets this item fly from the given position to where it lies now. Only visual, it already is there.
        /// </summary>
        public void ShowThrow(Vector3 startPosition)
        {
            ThrowStartPosition = startPosition;
            ThrowStartTime = Time.time;
        }

        /// <summary>
        /// Returns where on its way to the given position this item is while it is flying.
        /// </summary>
        protected Vector3 GetPositionInThrow(Vector3 position)
        {
            float distance = Vector3.Distance(ThrowStartPosition, position);
            float progress = (Time.time - ThrowStartTime) * THROW_SPEED;
            if (progress >= distance) return position;

            progress /= distance;
            return Vector3.Lerp(ThrowStartPosition, position, progress) + new Vector3(0f, 4f * progress * (1f - progress) * distance * THROW_HEIGHT, 0f);
        }

        public override void Render(float alpha)
        {
            UpdateMeshObjectTransform();
        }

        protected override void SetMeshObjectTransform(Vector3 position, Quaternion rotation)
        {
            position = GetPositionInThrow(position);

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
