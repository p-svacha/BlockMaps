using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag.Network
{
    /// <summary>
    /// Base class for messages that a player wants a character to do something.
    /// </summary>
    [System.Serializable]
    public abstract class NetworkMessage_CharacterAction : NetworkMessage
    {
        public int CharacterId;

        public NetworkMessage_CharacterAction(CtfCharacter character) : base("CharacterAction")
        {
            CharacterId = character.Id;
        }

        /// <summary>
        /// Creates the action for the given character, or returns null if it's no longer possible.
        /// <br/>Must only depend on things that are the same for all clients, so not on what a player has explored.
        /// </summary>
        public abstract CharacterAction CreateAction(CtfCharacter character);
    }
}
