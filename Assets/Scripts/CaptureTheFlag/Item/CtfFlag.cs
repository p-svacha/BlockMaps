using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// The flag of a player, which is the only item that belongs to someone. Has its own model instead of the one that all other items share.
    /// <br/>It is either placed (with a flag zone around it), or dropped from when an opponent took it until it has a new place.
    /// </summary>
    public class CtfFlag : CtfItem
    {
        private const int PLACED_STATE = 0;
        private const int DROPPED_STATE = 1;

        public bool IsPlaced => StateIndex == PLACED_STATE;

        /// <summary>
        /// The amount of turns until the flag gets placed automatically. Null while it is placed or an opponent has it.
        /// </summary>
        public int? TurnsUntilPlaced { get; private set; }

        #region Actions

        protected override ModifierDef GetModifierWhileHeld(CtfCharacter holder)
        {
            return holder.Actor == Actor ? ModifierDefOf.HoldingOwnFlag : base.GetModifierWhileHeld(holder);
        }

        protected override int GetModifierTurnsWhileHeld(CtfCharacter holder)
        {
            return holder.Actor == Actor ? TurnsUntilPlaced.Value : base.GetModifierTurnsWhileHeld(holder);
        }

        public override void OnPickedUp(CtfCharacter character)
        {
            base.OnPickedUp(character);
            if (character.Actor == Actor) Match.OnFlagRecovered(character);
            else
            {
                TurnsUntilPlaced = null;
                States.SetState(DROPPED_STATE);
                Match.OnFlagTaken(character);
            }
        }

        public override void OnDropped(CtfCharacter character)
        {
            base.OnDropped(character);
            if (character.Actor != Actor) TurnsUntilPlaced = CtfMatch.OWN_FLAG_TIME;
        }

        /// <summary>
        /// Gets called right before the flag is put on its new place.
        /// </summary>
        public void SetPlaced()
        {
            TurnsUntilPlaced = null;
            States.SetState(PLACED_STATE);
        }

        /// <summary>
        /// Gets called at the start of each turn. Returns if the time is over, so that the flag has to be placed now.
        /// </summary>
        public bool CountDown()
        {
            if (TurnsUntilPlaced == null) return false;

            TurnsUntilPlaced--;
            return TurnsUntilPlaced == 0;
        }

        #endregion

        #region Render

        protected override void OnGameObjectInitialized() { } // No rarity color and texture

        protected override void SetMeshObjectTransform(Vector3 position, Quaternion rotation) // Stands still
        {
            MeshObject.transform.position = GetPositionInThrow(position);
            MeshObject.transform.rotation = rotation;
        }

        #endregion
    }
}
