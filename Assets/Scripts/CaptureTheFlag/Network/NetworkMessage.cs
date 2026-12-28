using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag.Network
{
    [System.Serializable]
    public class NetworkMessage
    {
        public string SenderId;
        public string MessageType;

        /// <summary>
        /// The tick of the match at which all clients have to handle this message. Gets set by the server.
        /// </summary>
        public int Tick;

        public NetworkMessage(string messageType)
        {
            MessageType = messageType;
        }

        // This will NOT be serialized into JSON. It's purely local state.
        [System.NonSerialized]
        public bool IsSentBySelf;
    }
}
