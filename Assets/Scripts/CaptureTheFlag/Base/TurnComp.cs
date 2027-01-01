using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// A component that does something at the start of each turn. Works for all entities, also for the ones that don't belong to a player.
    /// </summary>
    public abstract class TurnComp : EntityComp
    {
        /// <summary>
        /// Gets called once per turn, before anything happens for the players and their characters.
        /// <br/>Happens at the same tick for all clients, so everything random has to be chosen with CtfMatch.ChooseRandomly().
        /// </summary>
        public abstract void OnStartTurn(CtfMatch match);
    }
}
