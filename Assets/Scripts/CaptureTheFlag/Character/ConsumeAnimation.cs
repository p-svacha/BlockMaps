using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// An item flying up and back down onto the character that consumes it. The effect comes when it lands.
    /// </summary>
    public class ConsumeAnimation : CharacterAnimation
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

        private Vector3 StartPosition;
        private bool IsGrowing;

        /// <param name="startPosition">Where the center of the item is at the start.</param>
        /// <param name="variantIndex">Which variant of the item it is, has no meaning for items without variants.</param>
        /// <param name="isGrowing">If true, the item gets bigger at the start because it wasn't visible before.</param>
        public ConsumeAnimation(CtfCharacter character, EntityDef itemDef, int variantIndex, Vector3 startPosition, bool isGrowing, System.Action onEffect, System.Action onEnd) : base(character, itemDef.RenderProperties.Model, onEffect, onEnd)
        {
            StartPosition = startPosition;
            IsGrowing = isGrowing;

            Materials = Materials.Select(m => new Material(m)).ToArray();
            CtfItem.SetMaterials(Materials, itemDef.GetCompProperties<CompProperties_CtfItem>().Rarity, itemDef.GetUiSprite(variantIndex));
        }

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
            float highestPoint = Mathf.Max(StartPosition.y, feetPosition.y + Character.WorldHeight) + HEIGHT_ABOVE_HEAD;
            Arc arc = new Arc(StartPosition, targetPosition, highestPoint - ((StartPosition.y + targetPosition.y) / 2f));

            // Spins once and looks at the camera at the start and the end
            Quaternion rotation = Quaternion.Euler(0f, Character.World.Camera.Camera.transform.eulerAngles.y + (progress * SPIN), 0f);

            // Scale
            float scale = Mathf.InverseLerp(1f, 1f - SHRINK_PROGRESS, progress);
            if (IsGrowing) scale = Mathf.Min(scale, Mathf.InverseLerp(0f, GROW_PROGRESS, progress));

            return Matrix4x4.TRS(arc.GetPosition(progress), rotation, Mathf.Lerp(MIN_SCALE, 1f, scale) * Vector3.one) * Matrix4x4.Translate(-Mesh.bounds.center);
        }
    }
}
