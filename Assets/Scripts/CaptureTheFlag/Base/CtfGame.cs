using BlockmapFramework;
using CaptureTheFlag.Network;
using CaptureTheFlag.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaptureTheFlag
{
    /// <summary>
    /// The god object of capture the flag handling all overarching systems like the main menu, loading screen, starting and stopping games, networking etc.
    /// </summary>
    public class CtfGame : GameLoop
    {
        /// <summary>
        /// The version of the game, shown in the main menu. Ends with "-dev" between two releases.
        /// </summary>
        public const string VERSION = "0.0.11-dev";

        /// <summary>
        /// If this is not a released version. Dev mode is only available then.
        /// </summary>
        public static bool IsDevVersion => VERSION.EndsWith("dev");

        [Header("UIs")]
        public UI_MainMenu MainMenuUI;
        public UI_Lobby LobbyUI;
        public CtfMatchUi MatchUI;
        public GameObject LoadingScreenOverlay;

        [Header("Misc")]
        public LineRenderer PathPreviewRenderer;

        // Current Match
        private CtfMatchLobby ActiveLobby;
        private CtfMatch ActiveMatch;

        // Multiplayer
        public List<ClientInfo> ServerClientInfos = new List<ClientInfo>(); // Infos of all clients connected to the CaptureTheFlag server.

        private void Start()
        {
            // Reset everything
            DefDatabaseRegistry.ClearAllDatabases();

            // Load defs
            DefDatabase<SkillDef>.AddDefs(SkillDefs.GetDefs());
            DefDatabase<ModifierDef>.AddDefs(ModifierDefs.GetDefs());
            DefDatabase<AbilityDef>.AddDefs(AbilityDefs.GetDefs());
            DefDatabase<NotificationDef>.AddDefs(NotificationDefs.GetDefs());
            DefDatabaseRegistry.AddAllGlobalDefs();
            DefDatabase<CharacterTypeDef>.AddDefs(CharacterTypeDefs.GetDefs());
            DefDatabase<EntityDef>.AddDefs(EntityDefs.GetCharacterDefs());
            DefDatabase<ItemCategoryDef>.AddDefs(ItemCategoryDefs.GetDefs());
            DefDatabase<ItemRarityDef>.AddDefs(ItemRarityDefs.GetDefs());
            DefDatabase<EntityDef>.AddDefs(PlaceableDefs.GetDefs());
            DefDatabase<EntityDef>.AddDefs(ItemDefs.GetDefs());

            DefDatabaseRegistry.ResolveAllReferences();
            DefDatabaseRegistry.OnLoadingDone();

            // Init materials
            MaterialManager.InitializeBlendableSurfaceMaterial();

            // Tooltip style
            Tooltip.Instance.Title.color = UiColors.IMPORTANT;
            Tooltip.Instance.Title.fontStyle = FontStyles.Bold;
            Tooltip.Instance.Text.color = UiColors.STANDARD;

            // Menu UIs
            MainMenuUI.Init(this);
            LobbyUI.Init(this);

            MatchUI.gameObject.SetActive(false);
            MainMenuUI.gameObject.SetActive(true);
            LobbyUI.gameObject.SetActive(false);
        }

        protected override void HandleInputs()
        {
            ActiveMatch?.HandleInputs();
        }
        protected override void Tick()
        {
            ActiveMatch?.Tick();
        }
        protected override void OnFrame() { }
        protected override void Render(float alpha)
        {
            ActiveMatch?.Render(alpha);
        }
        protected override void OnFixedUpdate()
        {
            ActiveMatch?.FixedUpdate();
        }

        public void StartSingleplayerLobby()
        {
            ActiveLobby = new CtfMatchLobby(MainMenuUI.DisplayNameInput.text);
            LobbyUI.SetData(ActiveLobby);

            GoToLobby();
        }
        public void StartMatch()
        {
            ActiveMatch = new CtfMatch(this);
            ActiveMatch.InitializeGame(ActiveLobby);
            MatchUI.Init(ActiveMatch);

            SwitchWindow(MatchUI.gameObject);
        }

        #region Window switch

        private void GoToLobby()
        {
            LobbyUI.InfoText.text = "";
            SwitchWindow(LobbyUI.gameObject);
        }

        /// <summary>
        /// Leaves the current match or lobby. In multiplayer, this also disconnects, so the other player gets informed.
        /// <br/>The info text tells the player why they are in the main menu, if it was not their own decision.
        /// </summary>
        public void GoToMainMenu(string infoText = "")
        {
            ActiveMatch?.Destroy();
            ActiveMatch = null;
            ActiveLobby = null;
            NetworkClient.Instance.Disconnect();
            NetworkServer.Instance.StopServer();
            MainMenuUI.InfoText.text = infoText;
            SwitchWindow(MainMenuUI.gameObject);
        }

        private void SwitchWindow(GameObject window)
        {
            MainMenuUI.gameObject.SetActive(window == MainMenuUI.gameObject);
            LobbyUI.gameObject.SetActive(window == LobbyUI.gameObject);
            MatchUI.gameObject.SetActive(window == MatchUI.gameObject);
        }

        #endregion

        #region Multiplayer

        public void HostAndConnectToServer()
        {
            NetworkServer.Instance.StartServer();
            ConnectToServer();
        }

        /// <summary>
        /// ----- Process of connecting to server and joining a lobby -----
        /// 1. ConnectToServer
        /// 2. OnConnectionToServerEstablished: Send NetworkMessage_ClientConnected
        /// 3. Receive NetworkMessage_ConnectedClientsInfo: Send NetworkMessage with Type ("RequestJoinLobby")
        /// 4. Receive NetworkMessage_LobbyState: Go to Lobby
        /// </summary>
        public void ConnectToServer()
        {
            NetworkClient.Instance.Game = this;
            NetworkClient.Instance.ServerIP = MainMenuUI.MultiplayerIpInput.text;
            NetworkClient.Instance.ConnectToServer(callback: OnConnectionToServerEstablished);
        }

        private void OnConnectionToServerEstablished()
        {
            // When connection to server has been established, inform all clients that a new client connected
            NetworkClient.Instance.SendMessage(new NetworkMessage_ClientConnected(MainMenuUI.DisplayNameInput.text));
        }


        /// <summary>
        /// Gets called when a new client has connected to the server.
        /// <br/>Contains information about all currently connected clients and if the newly connected client was ourselves.
        /// </summary>
        public void OnNewClientConnected(List<ClientInfo> infos, bool isSelf)
        {
            ServerClientInfos = infos;
            if (isSelf) NetworkClient.Instance.SendMessage(new NetworkMessage("RequestJoinLobby")); // Remove this once a lobby browser is implemented and instead show that browser
        }

        /// <summary>
        /// Gets called when receiving the information about the lobby we want to join / we are in.
        /// </summary>
        public void SetLobbyData(CtfMatchLobby lobby)
        {
            if (ActiveLobby == null) GoToLobby();
            else
            {
                // Tell if someone left, until someone else joins
                ClientInfo leftClient = ActiveLobby.Clients.FirstOrDefault(c => !lobby.Clients.Any(x => x.ClientId == c.ClientId));
                if (leftClient != null) LobbyUI.InfoText.text = $"{leftClient.DisplayName} left the lobby.";
                else if (lobby.Clients.Count > ActiveLobby.Clients.Count) LobbyUI.InfoText.text = "";
            }

            ActiveLobby = lobby;
            LobbyUI.SetData(ActiveLobby);
        }

        /// <summary>
        /// Gets called when the connection to the server is lost outside of a match, usually because the host left.
        /// </summary>
        public void OnLobbyClosed()
        {
            GoToMainMenu("The host closed the lobby.");
        }

        #endregion
    }
}
