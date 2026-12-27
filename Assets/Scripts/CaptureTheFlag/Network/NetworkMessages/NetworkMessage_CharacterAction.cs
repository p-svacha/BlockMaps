using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag.Network
{
    /// <summary>
    /// Base class for network messages that are used to inform the server that a character has issued a CharacterAction on the given tick.
    /// </summary>
    public class NetworkMessage_CharacterAction : NetworkMessage
    {
        public int Tick;
        public int CharacterId;
        public int TargetId;
        public string AbilityDefName;

        public NetworkMessage_CharacterAction(string messageType, int characterId, int targetId, string abilityDefName = "") : base(messageType)
        {
            CharacterId = characterId;
            TargetId = targetId;
            AbilityDefName = abilityDefName;
        }
    }
}
