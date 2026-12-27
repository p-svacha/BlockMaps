using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Does the same as climbing the ladder by moving to its other end, but is easier to find and also shows the cost.
    /// </summary>
    public class Ability_UseLadder : Ability
    {
        public override List<Entity> GetTargets(CtfCharacter character)
        {
            BlockmapNode node = character.OriginNode;
            return node.SourceLadders.Values.Concat(node.TargetLadders.Values).Where(l => l.GetTransition(from: node) != null).ToList<Entity>();
        }

        public override string GetUnavailableReason(CtfCharacter character, Entity target)
        {
            if (character.ClimbingSkill < ((Ladder)target).ClimbSkillRequirement) return "Unable to climb ladders";

            Transition transition = GetTransition(character, target);
            if (transition == null || !transition.CanPass(character)) return "Unable to get to the other end";
            if (!character.Match.CanCharacterMoveOn(character, transition.To)) return "Someone is at the other end";
            if (!character.CanStandOn(transition.To)) return "Not allowed to stand at the other end";

            return null;
        }

        public override string GetLabel(CtfCharacter character, Entity target) => ((Ladder)target).Bottom == character.OriginNode ? "Climb up ladder" : "Climb down ladder";
        public override float GetCost(CtfCharacter character, Entity target) => GetTransition(character, target).GetMovementCost(character);
        public override BlockmapNode GetTargetNode(CtfCharacter character, Entity target) => GetTransition(character, target).To;

        public override void Perform(CtfCharacter character, Entity target, System.Action callback)
        {
            // Subscribe to OnTargetReached so we know when character is done moving
            void OnTargetReached()
            {
                character.MovementComp.OnTargetReached -= OnTargetReached;
                callback();
            }
            character.MovementComp.OnTargetReached += OnTargetReached;

            // Start movement of character entity
            character.MovementComp.MoveAlong(new NavigationPath(GetTransition(character, target)));
        }

        public override void Pause(CtfCharacter character) => character.MovementComp.PauseMovement();
        public override void Unpause(CtfCharacter character) => character.MovementComp.UnpauseMovement();

        private Transition GetTransition(CtfCharacter character, Entity target) => ((Ladder)target).GetTransition(from: character.OriginNode);
    }
}
