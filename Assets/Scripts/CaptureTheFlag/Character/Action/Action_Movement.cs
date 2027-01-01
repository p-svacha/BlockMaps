using BlockmapFramework;
using CaptureTheFlag.Network;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// An action for default moving from one node to another.
    /// </summary>
    public class Action_Movement : CharacterAction
    {
        private NavigationPath Path; // Null if the steps were given directly
        private List<PathStep> Steps;

        public BlockmapNode Target { get; private set; }
        public override BlockmapNode TargetNode => Target;

        public Action_Movement(CtfCharacter c, NavigationPath path, float cost) : base(c, cost)
        {
            Path = path;
            Target = path.Target;
        }

        /// <summary>
        /// Creates a movement that was planned by someone else, who may have known other things about the world.
        /// </summary>
        public Action_Movement(CtfCharacter c, List<PathStep> steps) : base(c, steps.Aggregate(0f, (sum, s) => sum + s.Cost)) // Not Sum(), because that rounds differently than a PathSearch
        {
            Steps = steps;
            Target = steps.Last().Node;
        }

        public override string GetUnavailableReason()
        {
            if (!Match.CanCharacterMoveOn(Character, Target)) return "Someone is already there";

            return base.GetUnavailableReason();
        }

        protected override void OnStartPerform()
        {
            // Subscribe to OnStopMoving so we know when character is done moving
            Character.MovementComp.OnStopMoving += OnCharacterStoppedMoving;

            // Start movement of character entity
            Character.MovementComp.MoveAlong(GetSteps());
        }

        public override void DoPause()
        {
            Character.MovementComp.PauseMovement();
        }
        public override void DoUnpause()
        {
            Character.MovementComp.UnpauseMovement();
        }

        private void OnCharacterStoppedMoving()
        {
            Character.MovementComp.OnStopMoving -= OnCharacterStoppedMoving;

            // Only pay for what was really walked, which can be less if something stopped the character or if something was not in the way anymore
            Cost = Character.MovementComp.WalkedCost;
            PayCost();

            EndAction();
        }

        /// <summary>
        /// Returns what the character is going to walk. Only created when needed, because most possible movements never get used.
        /// </summary>
        private List<PathStep> GetSteps() => Steps ??= Path.GetSteps(Character);

        public override NetworkMessage_CharacterAction GetNetworkAction()
        {
            return new NetworkMessage_MoveCharacter(Character, GetSteps());
        }
    }
}
