using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag.Network
{
    /// <summary>
    /// Message that a moving character should stop at the next node.
    /// </summary>
    [System.Serializable]
    public class NetworkMessage_StopCharacter : NetworkMessage
    {
        public int CharacterId;

        public NetworkMessage_StopCharacter(CtfCharacter character) : base("StopCharacter")
        {
            CharacterId = character.Id;
        }
    }
}
