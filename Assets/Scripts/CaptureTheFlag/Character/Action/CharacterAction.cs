using BlockmapFramework;
using CaptureTheFlag.Network;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// A character action represents the process of something a character does, like moving, using items or interacting with objects.
    /// </summary>
    public abstract class CharacterAction
    {
        public CtfMatch Match => Character.Match;

        /// <summary>
        /// The actor who will perform this action.
        /// </summary>
        public CtfCharacter Character { get; private set; }

        /// <summary>
        /// The amount of action points that get reduced when performing this action.
        /// </summary>
        public float Cost { get; protected set; }

        /// <summary>
        /// The amount of energy that gets reduced when performing this action, which is usually the same as the action points. Negative if it restores energy.
        /// </summary>
        public virtual float EnergyCost => Cost;

        /// <summary>
        /// The node the character will be on after this action, or null if it doesn't move them.
        /// </summary>
        public virtual BlockmapNode TargetNode => null;

        /// <summary>
        /// The performing state of this action.
        /// </summary>
        public CharacterActionState State { get; private set; }
        public bool IsPending => State == CharacterActionState.Pending;
        public bool IsDone => State == CharacterActionState.Done;
        public bool IsPaused => State == CharacterActionState.Paused;

        public CharacterAction(CtfCharacter c, float cost)
        {
            Character = c;
            Cost = cost;
            State = CharacterActionState.Pending;
        }

        /// <summary>
        /// Returns the reason why this action can't be performed right now, or null if it can.
        /// </summary>
        public virtual string GetUnavailableReason()
        {
            // Check if character is currently performing another action
            if (Character.IsInAction) return "Already doing something";

            // Check if character has enough action points and energy remaining
            if (Character.ActionPoints < Cost) return "Not enough action points";
            if (Character.Energy < EnergyCost) return "Not enough energy";

            return null;
        }
        public bool CanPerformNow() => GetUnavailableReason() == null;

        /// <summary>
        /// Start performing this action.
        /// </summary>
        public void Perform()
        {
            State = CharacterActionState.Performing;
            Character.SetCurrentAction(this);
            OnStartPerform();
        }
        protected abstract void OnStartPerform();

        /// <summary>
        /// Takes the cost from the character. Each action decides when that happens.
        /// </summary>
        protected void PayCost()
        {
            Character.ReduceActionAndEnergy(Cost, EnergyCost);
        }

        public void PauseAction()
        {
            if (State != CharacterActionState.Performing) throw new System.Exception("Can only pause an action that is currently being performed.");
            DoPause();
            State = CharacterActionState.Paused;
        }
        public  void UnpauseAction()
        {
            if (State != CharacterActionState.Paused) throw new System.Exception("Can only unpause an action that is currently paused.");
            DoUnpause();
            State = CharacterActionState.Performing;
        }
        public abstract void DoPause();
        public abstract void DoUnpause();

        protected void EndAction()
        {
            Character.SetCurrentAction(null);
            State = CharacterActionState.Done;

            Match.OnActionDone(this);
            if(Match.State != MatchState.GameFinished) Character.Owner.OnActionDone(this);
        }

        #region Multiplayer

        public abstract NetworkMessage_CharacterAction GetNetworkAction();

        #endregion
    }
}
