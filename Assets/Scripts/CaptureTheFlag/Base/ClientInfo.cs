using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CaptureTheFlag.Network;

namespace CaptureTheFlag
{
    public class ClientInfo
    {
        public NetworkConnection Connection { get; private set; } // Only set on the server
        public string ClientId { get; private set; }
        public string DisplayName { get; private set; }

        public ClientInfo(NetworkConnection connection, string displayName)
        {
            Connection = connection;
            ClientId = connection.RemoteId;
            DisplayName = displayName;
        }

        public ClientInfo(string clientId, string displayName)
        {
            ClientId = clientId;
            DisplayName = displayName;
        }

        public ClientInfo(string displayName)
        {
            DisplayName = displayName;
        }
    }
}
