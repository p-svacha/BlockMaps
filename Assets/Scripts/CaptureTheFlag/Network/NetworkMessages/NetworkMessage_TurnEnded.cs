using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag.Network
{
    /// <summary>
    /// Message that a player has ended the current phase of their turn, or that they want to continue it.
    /// </summary>
    [System.Serializable]
    public class NetworkMessage_TurnEnded : NetworkMessage
    {
        public bool HasEnded;
        public int Turn;
        public TurnPhase Phase;

        public NetworkMessage_TurnEnded(CtfMatch match, bool hasEnded) : base("TurnEnded")
        {
            HasEnded = hasEnded;
            Turn = match.Turn;
            Phase = match.CurrentPhase;
        }
    }
}
