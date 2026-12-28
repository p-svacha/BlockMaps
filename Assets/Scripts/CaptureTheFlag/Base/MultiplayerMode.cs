using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// How the turns of the players work in multiplayer. Each mode splits the player turn into phases, see CtfMatch.Phases and CtfMatch.GetPhase().
    /// </summary>
    public enum MultiplayerMode
    {
        /// <summary>
        /// Both players act with all characters at the same time.
        /// </summary>
        [Description("Simultaneous")]
        Simultaneous,

        /// <summary>
        /// Both players act at the same time, first with the characters that start the turn in their own half of the map, then with the others.
        /// </summary>
        [Description("Semi-Simultaneous")]
        SemiSimultaneous
    }

    /// <summary>
    /// A part of the player turn, in which only some characters can act. The names are shown to the player.
    /// </summary>
    public enum TurnPhase
    {
        /// <summary>
        /// The only phase if the turn is not split up. All characters can act.
        /// </summary>
        All,

        /// <summary>
        /// For characters that start the turn in their own half of the map.
        /// </summary>
        Defend,

        /// <summary>
        /// For characters that start the turn in the half of the opponent.
        /// </summary>
        Attack
    }
}
