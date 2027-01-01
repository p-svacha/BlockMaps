using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Brings a character back onto the map after jail, on a node the player chooses.
    /// </summary>
    public class Ability_Respawn : Ability
    {
        public override List<Entity> GetTargets(CtfCharacter character) => new List<Entity>() { null };

        public override HashSet<IVisionTarget> GetChoices(CtfCharacter character, Entity target, bool onlyVisible) => character.Owner.GetRespawnNodes(character).ToHashSet<IVisionTarget>();

        public override void Perform(CtfCharacter character, Entity target, IVisionTarget choice, System.Action callback)
        {
            character.Respawn((BlockmapNode)choice);
            callback();
        }
    }
}
