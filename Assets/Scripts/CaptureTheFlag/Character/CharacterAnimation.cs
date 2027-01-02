using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// A short animation with a model that only exists while a character does something with it, like swinging a tool. Its effect happens at a certain moment of it.
    /// <br/>Runs by ticks, so that the effect comes at the same time for everyone. The model is only drawn for those who can see the animation.
    /// </summary>
    public abstract class CharacterAnimation
    {
        // Timing in seconds
        protected abstract float Duration { get; }
        protected abstract float EffectTime { get; }

        protected CtfCharacter Character { get; private set; }
        protected Mesh Mesh { get; private set; }
        protected Material[] Materials { get; set; }
        private System.Action OnEffect;
        private System.Action OnEnd;
        private float ElapsedTime;
        private bool HasTriggeredEffect;

        public bool IsDone => ElapsedTime >= Duration;
        public bool IsPartOfAction => OnEnd != null; // Else it just plays while the character can already do something else

        public CharacterAnimation(CtfCharacter character, GameObject model, System.Action onEffect, System.Action onEnd)
        {
            Character = character;
            Mesh = model.GetComponent<MeshFilter>().sharedMesh;
            Materials = model.GetComponent<MeshRenderer>().sharedMaterials;
            OnEffect = onEffect;
            OnEnd = onEnd;
        }

        public void Tick()
        {
            ElapsedTime += GameLoop.TickDeltaTime;
            if (HasTriggeredEffect || ElapsedTime < EffectTime) return;

            HasTriggeredEffect = true;
            OnEffect();
        }

        /// <summary>
        /// Jumps to the end, so that everything that is left happens in the next tick.
        /// </summary>
        public void Skip()
        {
            ElapsedTime = Duration;
        }

        /// <summary>
        /// Needs to be called when the animation is done or gets stopped. If the effect hasn't happened yet, it doesn't anymore.
        /// </summary>
        public virtual void End() => OnEnd?.Invoke();

        /// <summary>
        /// Returns if everything that is needed to see this animation is visible for the given actor.
        /// </summary>
        public virtual bool IsVisibleBy(Actor actor) => Character.IsVisibleBy(actor);

        /// <summary>
        /// Draws the model for this frame.
        /// </summary>
        /// <param name="alpha">How much of the next tick has already passed.</param>
        public void Render(float alpha)
        {
            Matrix4x4 transform = GetTransform(Mathf.Min(ElapsedTime + (alpha * GameLoop.TickDeltaTime), Duration));
            for (int i = 0; i < Materials.Length; i++) Graphics.DrawMesh(Mesh, transform, Materials[i], layer: 0, camera: null, submeshIndex: i);
        }

        /// <summary>
        /// Returns where the model is at the given time since the start.
        /// </summary>
        protected abstract Matrix4x4 GetTransform(float time);
    }
}
