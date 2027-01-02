using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// A single swing of a tool (like a hammer) by a character.
    /// </summary>
    public class ToolSwing : CharacterAnimation
    {
        // Timing in seconds
        private const float WINDUP_TIME = 0.28f;
        private const float HIT_TIME = 0.42f;
        private const float DURATION = 0.65f;
        private const float GROW_TIME = 0.1f; // At the start and the end
        protected override float Duration => DURATION;
        protected override float EffectTime => HIT_TIME;

        // Angles in degrees, 0 is straight up and 90 straight ahead
        private const float START_ANGLE = -10f;
        private const float WINDUP_ANGLE = -80f;
        private const float HIT_ANGLE = 95f;
        private const float END_ANGLE = 75f;

        private static readonly Vector3 HAND_POSITION = new Vector3(0.28f, 0.55f, 0.15f); // When looking along the z axis

        /// <param name="tool">A model that stands upright, with (0,0,0) where it is held.</param>
        public ToolSwing(CtfCharacter character, GameObject tool, System.Action onHit, System.Action onEnd) : base(character, tool, onHit, onEnd) { }

        protected override Matrix4x4 GetTransform(float time)
        {
            Vector2 lookDirection = HelperFunctions.GetDirectionVectorFloat(Character.Rotation);
            Quaternion direction = Quaternion.LookRotation(new Vector3(lookDirection.x, 0f, lookDirection.y));
            Vector3 position = Character.MeshObject.transform.position + (direction * HAND_POSITION);
            Quaternion rotation = direction * Quaternion.Euler(GetAngle(time), 0f, 0f);
            float scale = Mathf.Clamp01(Mathf.Min(time, DURATION - time) / GROW_TIME);

            return Matrix4x4.TRS(position, rotation, scale * Vector3.one);
        }

        private float GetAngle(float time)
        {
            if (time < WINDUP_TIME) return Mathf.SmoothStep(START_ANGLE, WINDUP_ANGLE, time / WINDUP_TIME);
            if (time < HIT_TIME) return Mathf.Lerp(WINDUP_ANGLE, HIT_ANGLE, Mathf.Pow((time - WINDUP_TIME) / (HIT_TIME - WINDUP_TIME), 2f)); // Gets faster
            return Mathf.SmoothStep(HIT_ANGLE, END_ANGLE, (time - HIT_TIME) / (DURATION - HIT_TIME));
        }
    }
}
