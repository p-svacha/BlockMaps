using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace CaptureTheFlag.Network
{
    /// <summary>
    /// One end of a TCP connection that sends and receives NetworkMessages.
    /// <br/>Data arrives on other threads, but is only collected there. Everything else must be called from the main thread.
    /// </summary>
    public class NetworkConnection
    {
        private const int LENGTH_PREFIX_SIZE = 4; // Each message starts with its length

        private TcpClient Client;
        private NetworkStream Stream;
        private ConcurrentQueue<string> Inbox = new ConcurrentQueue<string>();

        public string LocalId { get; private set; }
        public string RemoteId { get; private set; }

        private volatile bool isClosed;
        /// <summary>
        /// If nothing more will arrive. There can still be messages that were not taken out with TryReceive yet.
        /// </summary>
        public bool IsClosed => isClosed;

        public NetworkConnection(TcpClient client)
        {
            Client = client;
            Client.NoDelay = true; // Send small messages immediately
            Stream = client.GetStream();
            LocalId = client.Client.LocalEndPoint.ToString();
            RemoteId = client.Client.RemoteEndPoint.ToString();

            ReceiveNextMessage();
        }

        public void Send(NetworkMessage message)
        {
            if (isClosed) return;

            // Wrap the message so that the receiver knows its type
            NetworkMessageWrapper wrapper = new NetworkMessageWrapper
            {
                TypeName = message.GetType().AssemblyQualifiedName,
                Json = JsonUtility.ToJson(message)
            };
            byte[] data = Encoding.UTF8.GetBytes(JsonUtility.ToJson(wrapper));

            try
            {
                Stream.Write(BitConverter.GetBytes(data.Length), 0, LENGTH_PREFIX_SIZE);
                Stream.Write(data, 0, data.Length);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Network] Sending '{message.MessageType}' to {RemoteId} failed: {e.Message}");
                Close();
            }
        }

        /// <summary>
        /// Takes the oldest message that has arrived out of the inbox. Returns false if there is none.
        /// </summary>
        public bool TryReceive(out NetworkMessage message)
        {
            message = null;
            if (!Inbox.TryDequeue(out string json)) return false;

            NetworkMessageWrapper wrapper = JsonUtility.FromJson<NetworkMessageWrapper>(json);
            Type type = Type.GetType(wrapper.TypeName);
            if (type == null || !typeof(NetworkMessage).IsAssignableFrom(type)) throw new Exception($"Received unknown message type {wrapper.TypeName}. Both games need to have the same version.");

            message = (NetworkMessage)JsonUtility.FromJson(wrapper.Json, type);
            return true;
        }

        public void Close()
        {
            isClosed = true;
            Client.Close();
        }

        #region Receive (other threads)

        private void ReceiveNextMessage()
        {
            byte[] lengthPrefix = new byte[LENGTH_PREFIX_SIZE];
            Read(lengthPrefix, 0, onDone: () =>
            {
                byte[] data = new byte[BitConverter.ToInt32(lengthPrefix, 0)];
                Read(data, 0, onDone: () =>
                {
                    Inbox.Enqueue(Encoding.UTF8.GetString(data));
                    ReceiveNextMessage();
                });
            });
        }

        /// <summary>
        /// Reads until the buffer is full, because data can arrive in several parts.
        /// </summary>
        private void Read(byte[] buffer, int offset, Action onDone)
        {
            try
            {
                Stream.BeginRead(buffer, offset, buffer.Length - offset, ar =>
                {
                    try
                    {
                        int bytesRead = Stream.EndRead(ar);
                        if (bytesRead <= 0) isClosed = true; // The other side has disconnected
                        else if (offset + bytesRead < buffer.Length) Read(buffer, offset + bytesRead, onDone);
                        else onDone();
                    }
                    catch (Exception e)
                    {
                        OnReadFailed(e);
                    }
                }, null);
            }
            catch (Exception e)
            {
                OnReadFailed(e);
            }
        }

        private void OnReadFailed(Exception e)
        {
            if (!isClosed) Debug.LogWarning($"[Network] Connection to {RemoteId} lost: {e.Message}");
            isClosed = true;
        }

        #endregion
    }
}
