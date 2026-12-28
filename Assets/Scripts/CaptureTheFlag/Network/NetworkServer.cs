using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using BlockmapFramework;
using UnityEngine;

namespace CaptureTheFlag.Network
{
    /// <summary>
    /// Forwards messages between all clients and owns the clock of the match, that all clients follow.
    /// <br/>Doesn't know anything about what happens in a match.
    /// </summary>
    public class NetworkServer : MonoBehaviour
    {
        public static NetworkServer Instance { get; private set; }

        public int Port = 7777;
        private TcpListener ServerListener;
        private ConcurrentQueue<TcpClient> NewClients = new ConcurrentQueue<TcpClient>(); // Gets filled on another thread
        private List<NetworkConnection> Connections = new List<NetworkConnection>();

        /// <summary>
        /// Dictionary holding all information of connected clients that have confirmed their connection by sending a NetworkMessage_ClientConnected.
        /// </summary>
        public Dictionary<NetworkConnection, ClientInfo> ConnectedClients = new Dictionary<NetworkConnection, ClientInfo>();

        public CtfMatchLobby Lobby; // Currently only one lobby supported

        // Match
        private bool IsInMatch; // Starts when the match gets loaded
        private HashSet<NetworkConnection> ClientsReadyForMatch = new HashSet<NetworkConnection>();
        private bool IsMatchClockRunning;
        private int MatchTick;
        private float MatchClockAccumulator;

        private void Awake()
        {
            // Make this a singleton for easy global access
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        #region Start / Stop

        /// <summary>
        /// Starts the server listening for incoming clients.
        /// </summary>
        public void StartServer()
        {
            StopServer();

            try
            {
                ServerListener = new TcpListener(IPAddress.Any, Port);
                ServerListener.Start();
                Debug.Log("[Server] Server started. Listening on port " + Port);

                // Begin listening asynchronously
                ServerListener.BeginAcceptTcpClient(OnClientConnect, ServerListener);
            }
            catch (Exception e)
            {
                Debug.LogError("[Server] Failed to start server: " + e.Message);
            }
        }

        /// <summary>
        /// Callback for when a new client connects.
        /// <br/>THIS RUNS IN ANOTHER THREAD.
        /// </summary>
        private void OnClientConnect(IAsyncResult ar)
        {
            TcpListener listener = (TcpListener)ar.AsyncState;
            try
            {
                NewClients.Enqueue(listener.EndAcceptTcpClient(ar));

                // Continue listening for more clients
                listener.BeginAcceptTcpClient(OnClientConnect, listener);
            }
            catch (ObjectDisposedException) { } // Server was stopped
            catch (Exception e)
            {
                Debug.LogError("[Server] Error accepting client: " + e.Message);
            }
        }

        public void StopServer()
        {
            if (ServerListener != null) ServerListener.Stop();
            ServerListener = null;

            foreach (NetworkConnection connection in Connections) connection.Close();
            Connections.Clear();
            ConnectedClients.Clear();
            NewClients.Clear();
            Lobby = null;
            EndMatch();
        }

        private void OnDestroy()
        {
            StopServer();
        }

        #endregion

        #region Update

        private void Update()
        {
            while (NewClients.TryDequeue(out TcpClient newClient))
            {
                NetworkConnection connection = new NetworkConnection(newClient);
                Connections.Add(connection);
                Debug.Log("[Server] Client connected: " + connection.RemoteId);
            }

            foreach (NetworkConnection connection in Connections.ToList())
            {
                bool isClosed = connection.IsClosed; // Check first, so that nothing that arrived before gets lost
                while (connection.TryReceive(out NetworkMessage message)) HandleMessage(connection, message);
                if (isClosed) OnClientDisconnected(connection);
            }

            if (IsMatchClockRunning) UpdateMatchClock();
        }

        /// <summary>
        /// Tells all clients how far they may simulate the match.
        /// <br/>Since messages arrive in the order they were sent, clients then already have everything that happens until that tick.
        /// </summary>
        private void UpdateMatchClock()
        {
            MatchClockAccumulator += Time.unscaledDeltaTime;
            int numTicks = (int)(MatchClockAccumulator / GameLoop.TickDeltaTime);
            if (numTicks == 0) return;

            MatchClockAccumulator -= numTicks * GameLoop.TickDeltaTime;
            MatchTick += numTicks;
            BroadcastMessageToLobby(new NetworkMessage("MatchClock") { Tick = MatchTick });
        }

        private void HandleMessage(NetworkConnection sender, NetworkMessage message)
        {
            message.SenderId = sender.RemoteId;
            if (message.MessageType != "MatchSummary") Debug.Log($"[Server] Received message '{message.MessageType}' from {message.SenderId}."); // Sent all the time

            switch (message.MessageType)
            {
                // Register the client and send the info of all currently connected clients to everyone
                case "ClientConnected":
                    ConnectedClients.Add(sender, new ClientInfo(sender, ((NetworkMessage_ClientConnected)message).DisplayName));
                    NetworkMessage clientsInfo = new NetworkMessage_ConnectedClientsInfo(ConnectedClients.Values.Select(c => c.ClientId).ToArray(), ConnectedClients.Values.Select(c => c.DisplayName).ToArray(), message.SenderId);
                    foreach (NetworkConnection client in ConnectedClients.Keys) client.Send(clientsInfo);
                    break;

                // Add the client to the lobby and send the new lobby state to everyone in it
                case "RequestJoinLobby":
                    if (Lobby == null) Lobby = new CtfMatchLobby(ConnectedClients[sender]);
                    else Lobby.Clients.Add(ConnectedClients[sender]);
                    BroadcastMessageToLobby(Lobby.ToNetworkMessage());
                    break;

                case "LobbyState":
                    Lobby = new CtfMatchLobby(ConnectedClients.Values.ToList(), (NetworkMessage_LobbyState)message);
                    BroadcastMessageToLobby(message);
                    break;

                case "InitializeMultiplayerMatch":
                    IsInMatch = true;
                    BroadcastMessageToLobby(message);
                    break;

                // Start the match as soon as everyone has loaded it
                case "PlayerReadyToStartMatch":
                    ClientsReadyForMatch.Add(sender);
                    if (Lobby.Clients.All(c => ClientsReadyForMatch.Contains(c.Connection))) StartMatch();
                    break;

                // Everything else happens within the match, at a tick that no client has simulated yet
                default:
                    message.Tick = MatchTick + 1;
                    BroadcastMessageToLobby(message);
                    break;
            }
        }

        #endregion

        #region Match

        private void StartMatch()
        {
            BroadcastMessageToLobby(new NetworkMessage("StartMatch"));
            MatchTick = 0;
            MatchClockAccumulator = 0f;
            IsMatchClockRunning = true;
        }

        private void EndMatch()
        {
            IsInMatch = false;
            IsMatchClockRunning = false;
            ClientsReadyForMatch.Clear();
        }

        #endregion

        private void OnClientDisconnected(NetworkConnection connection)
        {
            Debug.Log("[Server] Client disconnected: " + connection.RemoteId);
            connection.Close();
            Connections.Remove(connection);

            if (!ConnectedClients.Remove(connection, out ClientInfo client)) return;
            if (Lobby == null || !Lobby.Clients.Remove(client)) return;

            // Inform the others in the lobby
            if (Lobby.Clients.Count == 0) Lobby = null;
            else if (IsInMatch) BroadcastMessageToLobby(new NetworkMessage("ClientLeftMatch"));
            else BroadcastMessageToLobby(Lobby.ToNetworkMessage());
            EndMatch();
        }

        private void BroadcastMessageToLobby(NetworkMessage message)
        {
            foreach (ClientInfo client in Lobby.Clients) client.Connection.Send(message);
        }
    }
}
