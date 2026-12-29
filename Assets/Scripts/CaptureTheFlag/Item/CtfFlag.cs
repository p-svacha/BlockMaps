using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// The flag of a player, which is the only item that belongs to someone. Has its own model instead of the one that all other items share.
    /// </summary>
    public class CtfFlag : CtfItem
    {
        protected override void OnGameObjectInitialized() { } // No rarity color and texture

        protected override ModifierDef GetModifierWhileHeld(CtfCharacter holder)
        {
            return holder.Actor == Actor ? ModifierDefOf.HoldingOwnFlag : base.GetModifierWhileHeld(holder);
        }

        protected override int GetModifierTurnsWhileHeld(CtfCharacter holder)
        {
            return holder.Actor == Actor ? CtfMatch.OWN_FLAG_TIME : base.GetModifierTurnsWhileHeld(holder);
        }

        public override void OnPickedUp(CtfCharacter character)
        {
            base.OnPickedUp(character);
            if (character.Actor == Actor) Match.OnFlagRecovered(character);
            else Match.OnFlagTaken(character);
        }

        protected override void SetMeshObjectTransform(Vector3 position, Quaternion rotation) // Stands still
        {
            MeshObject.transform.position = GetPositionInThrow(position);
            MeshObject.transform.rotation = rotation;
        }
    }
}
