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
        /// <summary>
        /// Exact order of nodes that are traversed for this movement, including the origin and target node.
        /// </summary>
        public NavigationPath Path { get; private set; }
        public BlockmapNode Target => Path.Target;
        public override BlockmapNode TargetNode => Target;

        public Action_Movement(CtfCharacter c, NavigationPath path, float cost) : base(c, cost)
        {
            Path = path;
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
            Character.MovementComp.MoveAlong(Path);

            // If something blocks the path later, stop instead of taking another one that can be much longer
            Character.MovementComp.OnNewPath += Character.MovementComp.StopAtNextNode;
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
            Character.MovementComp.OnNewPath -= Character.MovementComp.StopAtNextNode;

            // Don't pay for the rest of the path if the character got stopped before the target
            if (Character.OriginNode != Target) Cost -= Path.GetCost(Character);

            EndAction();
        }

        public override NetworkMessage_CharacterAction GetNetworkAction()
        {
            return new NetworkMessage_MoveCharacter(Character, Path);
        }
    }
}
