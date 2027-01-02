using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// An item flying from its origin up and back down onto the character that takes or consumes it.
    /// </summary>
    public class ItemAnimation : CharacterAnimation
    {
        private const float DURATION = 0.75f; // In seconds
        private const float HEIGHT_ABOVE_HEAD = 0.9f; // Highest point of the curve
        private const float LANDING_HEIGHT = 0.5f; // Relative to the height of the character
        private const float GROW_PROGRESS = 0.2f; // Part of the way in which it grows at the start
        private const float SHRINK_PROGRESS = 0.3f; // Part of the way in which it shrinks at the end
        private const float MIN_SCALE = 0.15f;
        private const float SPIN = 360f; // In degrees

        protected override float Duration => DURATION;
        protected override float EffectTime => DURATION;

        private ItemOrigin Origin;

        /// <param name="variantIndex">Which variant of the item it is, has no meaning for items without variants.</param>
        /// <param name="owner">Gives the color to items that belong to someone, has no meaning for others.</param>
        /// <param name="onLanded">Gets called when the item arrives, but not if the character gets stopped before.</param>
        public ItemAnimation(CtfCharacter character, EntityDef itemDef, int variantIndex, Actor owner, ItemOrigin origin, System.Action onLanded, System.Action onEnd) : base(character, itemDef.RenderProperties.Model, onLanded, onEnd)
        {
            Origin = origin;

            Materials = Materials.Select(m => new Material(m)).ToArray();
            int ownerColorIndex = itemDef.RenderProperties.PlayerColorMaterialIndex;
            if (ownerColorIndex != -1) Materials[ownerColorIndex].color = owner.Color;
            else CtfItem.SetMaterials(Materials, itemDef.GetCompProperties<CompProperties_CtfItem>().Rarity, itemDef.GetUiSprite(variantIndex));
        }

        public override bool IsVisibleBy(Actor actor) => base.IsVisibleBy(actor) && Origin.Target.IsVisibleBy(actor);

        public override void End()
        {
            foreach (Material material in Materials) GameObject.Destroy(material);
            base.End();
        }

        protected override Matrix4x4 GetTransform(float time)
        {
            float progress = time / DURATION;

            // Position
            Vector3 feetPosition = Character.MeshObject.transform.position;
            Vector3 targetPosition = feetPosition + new Vector3(0f, Character.WorldHeight * LANDING_HEIGHT, 0f);
            float highestPoint = Mathf.Max(Origin.Position.y, feetPosition.y + Character.WorldHeight) + HEIGHT_ABOVE_HEAD;
            Arc arc = new Arc(Origin.Position, targetPosition, highestPoint - ((Origin.Position.y + targetPosition.y) / 2f));

            // Spins once and looks at the camera at the start and the end
            Quaternion rotation = Quaternion.Euler(0f, Character.World.Camera.Camera.transform.eulerAngles.y + (progress * SPIN), 0f);

            // Scale
            float scale = Mathf.InverseLerp(1f, 1f - SHRINK_PROGRESS, progress);
            if (Origin.IsHidden) scale = Mathf.Min(scale, Mathf.InverseLerp(0f, GROW_PROGRESS, progress));

            return Matrix4x4.TRS(arc.GetPosition(progress), rotation, Mathf.Lerp(MIN_SCALE, 1f, scale) * Vector3.one) * Matrix4x4.Translate(-Mesh.bounds.center);
        }
    }
}
