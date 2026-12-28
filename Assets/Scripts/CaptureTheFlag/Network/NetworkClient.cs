using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
using UnityEngine;

namespace CaptureTheFlag.Network
{
    /// <summary>
    /// Sends NetworkMessages to the server and passes the ones that come from there on to the game or the match.
    /// </summary>
    public class NetworkClient : MonoBehaviour
    {
        public static NetworkClient Instance { get; private set; }

        public string ServerIP = "127.0.0.1";
        public int ServerPort = 7777;

        public string ClientId => Connection.LocalId;
        private NetworkConnection Connection; // Null if not connected

        public CtfGame Game;
        public CtfMatch Match { get; set; }

        // Connecting
        private volatile TcpClient NewlyConnectedClient; // Gets set on another thread
        private System.Action OnConnectionCallback;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        #region Connect / Disconnect

        /// <summary>
        /// Connect to the specified server IP and port.
        /// </summary>
        public void ConnectToServer(System.Action callback)
        {
            Disconnect();

            try
            {
                OnConnectionCallback = callback;
                TcpClient client = new TcpClient();
                client.BeginConnect(ServerIP, ServerPort, OnConnect, client);
            }
            catch (Exception e)
            {
                Debug.LogError("[Client] Failed to connect to server: " + e.Message);
            }
        }

        /// <summary>
        /// THIS RUNS IN ANOTHER THREAD.
        /// </summary>
        private void OnConnect(IAsyncResult ar)
        {
            TcpClient client = (TcpClient)ar.AsyncState;
            try
            {
                client.EndConnect(ar);
                NewlyConnectedClient = client;
            }
            catch (Exception e)
            {
                Debug.LogError("[Client] Connection error: " + e.Message);
            }
        }

        public void Disconnect()
        {
            if (Connection != null) Connection.Close();
            Connection = null;
            Match = null;
        }

        private void OnDestroy()
        {
            Disconnect();
        }

        #endregion

        private void Update()
        {
            if (NewlyConnectedClient != null)
            {
                Connection = new NetworkConnection(NewlyConnectedClient);
                NewlyConnectedClient = null;
                Debug.Log("[Client] Connected to server.");
                OnConnectionCallback?.Invoke();
            }

            if (Connection == null) return;

            bool isClosed = Connection.IsClosed; // Check first, so that nothing that arrived before gets lost
            while (Connection != null && Connection.TryReceive(out NetworkMessage message)) HandleMessage(message);

            if (isClosed && Connection != null)
            {
                Debug.LogWarning("[Client] Connection to server lost.");
                bool isInMatch = Match != null;
                if (isInMatch) Match.OnOpponentLeft();
                Disconnect();
                if (!isInMatch) Game.OnLobbyClosed();
            }
        }

        /// <summary>
        /// Send a NetworkMessage to the server, which will then broadcast it to all clients.
        /// </summary>
        public void SendMessage(NetworkMessage message)
        {
            if (Connection == null)
            {
                Debug.LogWarning("[Client] Not connected to a server!");
                return;
            }

            Connection.Send(message);
        }

        private void HandleMessage(NetworkMessage message)
        {
            message.IsSentBySelf = (message.SenderId == ClientId);

            switch (message.MessageType)
            {
                case "ConnectedClientsInfo":
                    NetworkMessage_ConnectedClientsInfo clientInfosMessage = (NetworkMessage_ConnectedClientsInfo)message;
                    List<ClientInfo> clientInfos = new List<ClientInfo>();
                    for (int i = 0; i < clientInfosMessage.ClientIds.Length; i++)
                        clientInfos.Add(new ClientInfo(clientInfosMessage.ClientIds[i], clientInfosMessage.ClientDisplayNames[i]));
                    Game.OnNewClientConnected(clientInfos, isSelf: clientInfosMessage.NewlyConnectedClientId == ClientId);
                    break;

                case "LobbyState":
                    Game.SetLobbyData(new CtfMatchLobby(Game.ServerClientInfos, (NetworkMessage_LobbyState)message));
                    break;

                case "InitializeMultiplayerMatch":
                    Game.StartMatch();
                    break;

                default:
                    Match.OnNetworkMessageReceived(message);
                    break;
            }
        }
    }
}
