using BlockmapFramework;
using BlockmapFramework.WorldGeneration;
using CaptureTheFlag.AI;
using CaptureTheFlag.Network;
using CaptureTheFlag.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    public class CtfMatch
    {
        public CtfGame Game { get; private set; }
        public World World { get; private set; }
        public CtfMatchLobby MatchInfo { get; private set; }
        public CtfMatchType MatchType => MatchInfo.MatchType;
        public MultiplayerMode MultiplayerMode => MatchType == CtfMatchType.Multiplayer ? MatchInfo.Settings.MultiplayerMode : MultiplayerMode.Simultaneous;

        // Rules
        public const int JAIL_TIME = 5; // Amount of turns a character spends in jail after being tagged
        public const int OWN_FLAG_TIME = 2; // Amount of turns after an opponent lost a flag until it gets placed automatically
        public const int OWN_FLAG_ZONE_TIME = 2; // Amount of turns characters can stay in their own flag zone if they were inside when it was created
        public static List<Color> PlayerColors = new List<Color>()
        {
            Color.blue,
            Color.red
        };

        private const int DEV_MODE_MODIFIER_TIME = 5; // Turns, only for modifiers that do something when they end
        private const float COUNTDOWN_LENGTH_BEFORE_PLAYER_TURN = 3f;

        // Match setting option
        public static List<WorldGenerator> WorldGenerators = new List<WorldGenerator>()
        {
            new WorldGenerator_Forest(),
            new WorldGenerator_Desert(),
        };
        public static Dictionary<string, int> MapSizes = new Dictionary<string, int>()
        {
            { "Tiny", 4 },
            { "Small", 5 },
            { "Standard", 6 },
            { "Big", 7 },
            { "Large", 8 },
        };

        // Elements
        public CtfMatchUi UI => Game.MatchUI;
        public LineRenderer PathPreview => Game.PathPreviewRenderer;
        private SightLines SightLines;
        private WorldGenerator WorldGenerator;

        public List<CtfCharacter> Characters;
        public CtfCharacter SelectedCharacter { get; private set; }
        public CtfCharacter HoveredCharacter => HelperFunctions.IsMouseOverUiExcept(UI.CharacterLabelsContainer) ? null : World?.HoveredEntity as CtfCharacter;
        private Entity HoveredSeeingPlaceable => LocalPlayer.Actor.Entities.FirstOrDefault(e => e == World.HoveredEntity && e.CanSee && e.HasComponent<Comp_Placeable>() && !HelperFunctions.IsMouseOverUi());
        private CtfCharacter FocusedCharacter => (UI.HoveredNotification?.Entity as CtfCharacter) ?? UI.HoveredPanelCharacter ?? HoveredCharacter ?? SelectedCharacter; // Whose sight lines are shown
        public CharacterAction HoveredAction { get; set; }
        public NavigationPath HoveredPath { get; private set; } // Path of the selected character to the hovered node, null if there is none
        public bool IsHoveredPathBlocked { get; private set; } // If a visible character is on the hovered node, so that the selected one can't go there
        public Entity VisionPreviewEntity { get; private set; } // Whose vision can be previewed with what is hovered right now, null if there is nothing to preview
        public BlockmapNode VisionPreviewNode { get; private set; } // From where
        private CtfCharacter LastNodePreviewCharacter; // Set while the shown preview is the one from a hovered node
        private bool IsVisionPreviewEnabled; // With the button
        public bool IsPreviewingVision => IsVisionPreviewEnabled || Input.GetKey(KeyCode.LeftAlt);
        private AbilityTargeting Targeting; // Only set while the player is choosing something for an ability
        public Action_UseAbility TargetingAction => Targeting?.Action;
        private HashSet<BlockmapNode> HighlightedNodes = new();

        // Path preview
        private const int PATH_SEARCH_NODES_PER_FRAME = 500;
        private const float PATH_PREVIEW_WIDTH = 0.1f;
        private readonly Color PATH_PREVIEW_COLOR = new Color(1f, 1f, 1f, 0.5f);
        private readonly Color PATH_PREVIEW_COLOR_LATER = new Color(1f, 0.85f, 0f, 0.5f);
        private readonly Color PATH_PREVIEW_COLOR_BLOCKED = new Color(1f, 0f, 0f, 0.5f);

        // Game attributes
        public Zone LocalPlayerZone => LocalPlayer.Territory;
        public Zone NeutralZone { get; private set; }
        public Zone OpponentZone => Opponent.Territory;

        public List<Player> Players;
        private bool LocalPlayerIsPlayer1;
        public Player LocalPlayer { get; private set; }
        public Player Opponent { get; private set; }

        public List<CtfItem> Items { get; private set; }

        // Match state
        public MatchState State { get; private set; }
        public bool IsMatchRunning => (State == MatchState.CountdownBeforePlayerTurn || State == MatchState.PlayerTurn || State == MatchState.WaitingForOtherPlayerTurn || State == MatchState.NpcTurn);
        public bool IsLoaded => IsMatchRunning || State == MatchState.MatchReadyToStart || State == MatchState.GameFinished;
        public int CurrentTick { get; private set; }
        public Random.State RandomState { get; private set; } // Only for ChooseRandomly(), the same for all clients
        public int Turn { get; private set; } // Starts at 1. A turn consists of the player turn and the NPC turn after it.
        private List<int> TurnStartTicks = new(); // In world ticks
        public TurnPhase CurrentPhase { get; private set; } // Characters can only act in their own phase of the player turn
        public string TurnLabel => CurrentPhase == TurnPhase.All ? $"Turn {Turn}" : $"Turn {Turn} - {CurrentPhase}";
        private float CountdownBeforePlayerTurn;

        // Notifications
        public List<Notification> Notifications { get; private set; } = new(); // All of this match, also the ones that the player removed from the list
        private HashSet<CtfCharacter> VisibleOpponents = new(); // Opponents that the local player saw in the last tick
        private HashSet<CtfCharacter> VisibleOpponentsInFlagZone = new();
        private Dictionary<CtfCharacter, BlockmapNode> LastSpottedNodes = new(); // Where the local player last saw each opponent in this phase
        private HashSet<CtfCharacter> OpponentsSpottedThisPhase = new(); // Gets cleared at the start of the player turn and the NPC turn
        private Dictionary<CtfCharacter, HashSet<CtfCharacter>> SpottedCharacters = new(); // Own characters that each opponent saw while the local player saw them too. Includes the ones already seen when the phase started
        private Dictionary<CtfCharacter, HashSet<CtfCharacter>> ToldSpottedCharacters = new(); // The ones of them that are named in the notification
        private HashSet<Entity> SpottedPlaceables = new(); // Of the opponent
        private int NumSeenNotifications; // How many there were when the local player ended their turn (or phase)
        public Dictionary<Player, Vector3> KnownFlagPositions { get; private set; } = new(); // Where the local player has last seen each flag, also while someone carried it. Empty for flags they haven't seen yet.

        // Display options
        public bool IsVisionCutoffEnabled { get; private set; }
        private bool IsVisionCutoffFromCharacter; // If it was enabled because the selected character is below a roof, and not by the player
        private bool IsSelectedCharacterBelowRoof;
        private int VisionCutoffAltitude;
        private int? CharacterCutoffAltitude; // The last altitude that was set because of the position of the selected character

        // Movement options
        public bool IsStopOnSightEnabled { get; private set; } = true; // If own characters stop moving when they spot an opponent or a trap

        // Options
        public bool DevMode { get; private set; }

        // Cache
        private Texture2D ReachableTileOverlay;

        // Multiplayer
        private const int DELAY_CHECK_INTERVAL = 30; // ticks
        private int ServerTick; // Everything that happens until this tick has already arrived
        private int TicksUntilDelayCheck = DELAY_CHECK_INTERVAL;
        private int LowestTicksBehind = int.MaxValue; // Since the last delay check
        private int TicksToCatchUp;
        private Queue<NetworkMessage> QueuedNetworkMessages = new(); // In the order of their ticks
        private bool IsWaitingForServer; // Or for the world to be updated
        private bool HasOpponentLeft;
        private DesyncChecker DesyncChecker;

        // Double click
        private float DoubleClickTimeThreshold = 0.5f;
        private float LastSelectClickTime = 0f;

        #region Initialize

        public CtfMatch(CtfGame game)
        {
            Game = game;

            // Load textures
            ReachableTileOverlay = MaterialManager.LoadTexture("CaptureTheFlag/Textures/ReachableTileOverlay");
        }

        public void InitializeGame(CtfMatchLobby matchInfo)
        {
            MatchInfo = matchInfo;
            LocalPlayerIsPlayer1 = (MatchType == CtfMatchType.Singleplayer) || (matchInfo.Clients[0].ClientId == NetworkClient.Instance.ClientId);

            // Network
            if (MatchType == CtfMatchType.Multiplayer)
            {
                NetworkClient.Instance.Match = this;
                DesyncChecker = new DesyncChecker(this);
            }

            // Create players
            Players = new List<Player>();
            Players.Add(new Player(matchInfo.Clients[0]));
            if (MatchType == CtfMatchType.Singleplayer) Players.Add(new AIPlayer(matchInfo.Clients[1]));
            if (MatchType == CtfMatchType.Multiplayer) Players.Add(new Player(matchInfo.Clients[1]));

            // Start world generation
            Items = new List<CtfItem>();
            Game.LoadingScreenOverlay.SetActive(true);
            WorldGenerator = WorldGenerators[matchInfo.Settings.WorldGeneratorIndex];
            WorldGenerator.StartGeneration(matchInfo.Settings.WorldSize, matchInfo.Settings.Seed, onDoneCallback: OnWorldGenerationDone);
            State = MatchState.Loading_GeneratingWorld;
        }

        private void OnWorldGenerationDone()
        {
            // Start world initialization
            World = WorldGenerator.World;
            World.SetVisionMode(VisionMode.MultiRay);
            World.Initialize();

            State = MatchState.Loading_CreatingCtfObjects;
            CreateCtfObjects(onDoneCallback: OnCreatingCtfObjectsDone);
        }

        private void OnCreatingCtfObjectsDone()
        {
            FinalizeMatchInitialization();

            if (MatchType == CtfMatchType.Singleplayer) StartGame(); // Instantly start the match in singleplayer
            if (MatchType == CtfMatchType.Multiplayer)
            {
                UI.ShowCenterNotification("Waiting for other player", Color.cyan);
                NetworkClient.Instance.SendMessage(new NetworkMessage("PlayerReadyToStartMatch")); // Inform the server that we are ready
            }
        }

        /// <summary>
        /// Gets called when the world is fully generated and initialized.
        /// <br/>Creates all CTF-specific entities, object, zones, etc. on the world.
        /// <br/>Calls a callback function once the vision of all newly placed objects is recalculated.
        /// </summary>
        private void CreateCtfObjects(System.Action onDoneCallback)
        {
            // Turn world into a CTF map
            CtfMapGenerator.CreateCtfMap(this, World, WorldGenerator, MatchInfo.Settings, onDoneCallback);

            // Set map zones
            NeutralZone = World.GetZone(id: 1);

            // Initialize players
            Players[0].InitializePlayer(World.GetActor(id: 1), World.GetZone(id: 0), World.GetZone(id: 3), World.GetZone(id: 5));
            Players[1].InitializePlayer(World.GetActor(id: 2), World.GetZone(id: 2), World.GetZone(id: 4), World.GetZone(id: 6));

            if (LocalPlayerIsPlayer1)
            {
                LocalPlayer = Players[0];
                Opponent = Players[1];
            }
            else
            {
                LocalPlayer = Players[1];
                Opponent = Players[0];
            }

            LocalPlayer.Opponent = Opponent;
            Opponent.Opponent = LocalPlayer;

            // Register all characters
            Characters = new List<CtfCharacter>();
            foreach (Player p in Players) Characters.AddRange(p.Characters);
        }

        /// <summary>
        /// Registers an item that got created during ctf match objects creation.
        /// </summary>
        public void RegisterItem(CtfItem item)
        {
            Items.Add(item);
        }

        /// <summary>
        /// Creates a new item on the given node during the match. Only for giving it to a character right afterwards.
        /// <br/>If there are several variants of it and none is given, a random one is chosen.
        /// </summary>
        public CtfItem CreateItem(EntityDef itemDef, BlockmapNode node, int? variantIndex = null)
        {
            if (variantIndex == null) variantIndex = ChooseRandomly(() => Random.Range(0, itemDef.RenderProperties.Variants.Count));
            CtfItem item = (CtfItem)World.SpawnEntity(itemDef, node, Direction.N, isMirrored: false, World.Gaia, updateWorld: false, variantIndex: variantIndex.Value);
            RegisterItem(item);
            item.OnMatchReady(this);
            return item;
        }

        /// <summary>
        /// Everything random that has an effect on the match while it is running has to be chosen with this, so that the result is the same for all clients.
        /// <br/>Within the given function, UnityEngine.Random continues the random values of the match, which only depend on the seed and on everything that was chosen before.
        /// </summary>
        public T ChooseRandomly<T>(System.Func<T> choose)
        {
            Random.State previousState = Random.state;
            Random.state = RandomState;
            T choice = choose();
            RandomState = Random.state;
            Random.state = previousState;
            return choice;
        }

        /// <summary>
        /// Gets called when everything is generated, created and initialized.
        /// <br/>After this function completes, the match should be immediately ready to start.
        /// </summary>
        private void FinalizeMatchInitialization()
        {
            // Vision
            World.ShowTextures(true);
            World.ShowGridOverlay(false);
            World.ShowTileBlending(true);
            World.SetActiveVisionActor(LocalPlayer.Actor);
            Game.LoadingScreenOverlay.SetActive(false);

            // Camera
            World.CameraJumpToFocusEntity(LocalPlayer.Flag);
            if (!LocalPlayer.IsInWest) World.Camera.SetAngle(World.Camera.CurrentAngle + 180f); // So that both players look towards the opponent

            // Notify match readiness
            foreach (Player p in Players) p.OnMatchReady(this);
            foreach (CtfItem item in Items) item.OnMatchReady(this);
            UI.OnMatchReady();
            SightLines = new SightLines(World.WorldObject.transform);

            State = MatchState.MatchReadyToStart;
        }

        private void StartGame()
        {
            UI.HideCenterNotification();
            CurrentTick = 0;
            InitRandomState();
            StartPlayerTurn();
        }

        #endregion

        #region Game Loop

        public void OnActionDone(CharacterAction action)
        {
            // Check game over
            if (IsMatchRunning && IsGameOver(out Player winner)) EndGame(won: winner == LocalPlayer);

            action.Character.UpdateOwnFlagZoneModifier();

            // Characters that are on the same node as an opponent get tagged if that's possible there
            if (action.Character.IsInWorld) TagCharactersOn(action.Character.OriginNode, action.Character.Owner);

            // Update possible actions for all characters
            foreach (CtfCharacter character in Characters) character.UpdatePossibleActions();


            // Update UI
            if (action.Character.Owner == LocalPlayer) UI.UpdateSelectionPanel(action.Character);
            if (SelectedCharacter == action.Character) RefreshSelectedCharacter(); // Reselect character to update highlighted nodes and actions
        }

        /// <summary>
        /// Tags all characters on a node that are there together with an opponent.
        /// <br/>If two flag carriers meet in neutral, both could be tagged. Then only the player that comes first tags.
        /// </summary>
        private void TagCharactersOn(BlockmapNode node, Player firstPlayer)
        {
            foreach (Player player in new Player[] { firstPlayer, firstPlayer.Opponent })
            {
                List<CtfCharacter> characters = GetCharacters(node);
                CtfCharacter tagger = characters.FirstOrDefault(c => c.Owner == player && c.CanTag);
                if (tagger == null) continue;

                foreach (CtfCharacter opponentCharacter in characters.Where(c => c.Owner == player.Opponent && c.CanBeTaggedOn(node))) TagCharacter(opponentCharacter, tagger);
            }
        }

        private void TagCharacter(CtfCharacter character, CtfCharacter tagger)
        {
            if (character.IsInJail) return; // Already happening right now, their movement just got stopped by it

            // Notification first, because the character is not on the map anymore afterwards
            if (character.Owner == LocalPlayer) AddNotification(character.IsCarryingOpponentFlag ? NotificationDefOf.OpponentFlagLost : NotificationDefOf.OwnCharacterTagged, character.WorldPosition, UiColors.GetColoredName(character), UiColors.GetColoredName(tagger));
            else AddNotification(NotificationDefOf.OpponentTagged, character.WorldPosition, UiColors.GetColoredName(tagger), UiColors.GetColoredName(character));

            if (character.IsCarryingOpponentFlag && tagger.CanHoldItemsIn(ItemSlot.Carry)) TakeBackFlag(character, tagger);
            character.AddModifier(ModifierDefOf.Jailed, JAIL_TIME);
        }

        /// <summary>
        /// The tagger gets their flag from the tagged character and leaves the item they carried behind.
        /// </summary>
        private void TakeBackFlag(CtfCharacter carrier, CtfCharacter tagger)
        {
            CtfItem flag = carrier.CarriedItem;
            ItemOrigin origin = new ItemOrigin(carrier.OriginNode, carrier.HeadPosition, isHidden: true); // Not the carrier, because they go to jail now
            carrier.DropItem(flag, carrier.OriginNode);
            if (tagger.CarriedItem != null) tagger.DropItem(tagger.CarriedItem, GetClosestNodeWithoutItem(tagger.OriginNode, ignoredItem: flag));
            tagger.TakeItem(flag, origin);
        }

        /// <summary>
        /// Gets called when a character picked up the flag of their opponent.
        /// </summary>
        public void OnFlagTaken(CtfCharacter carrier)
        {
            Player flagOwner = carrier.Opponent;
            if (flagOwner == LocalPlayer) AddNotification(NotificationDefOf.FlagTaken, carrier.WorldPosition);

            if (flagOwner.FlagZone == null) return; // Already taken before
            World.RemoveZone(flagOwner.FlagZone);
            flagOwner.FlagZone = null;
            foreach (CtfCharacter c in flagOwner.Characters) c.UpdateOwnFlagZoneModifier();
        }

        /// <summary>
        /// Gets called when a character picked up their own flag.
        /// </summary>
        public void OnFlagRecovered(CtfCharacter holder)
        {
            if (holder.Owner == LocalPlayer) AddNotification(NotificationDefOf.FlagRecovered, holder, UiColors.GetColoredName(holder));
        }

        /// <summary>
        /// Gives the flag of a player a new place with a new flag zone. That's where it lies or where the own character holding it is, or else the closest possible node in their territory.
        /// </summary>
        public void PlaceOwnFlag(Player player)
        {
            CtfFlag flag = player.Flag;
            CtfCharacter holder = flag.Holder;
            BlockmapNode startNode = holder != null ? holder.OriginNode : flag.OriginNode;
            BlockmapNode node = startNode;
            if (!CanPlaceFlagOn(player, node)) node = player.Territory.Nodes.OrderBy(n => Vector3.Distance(n.MeshCenterWorldPosition, startNode.MeshCenterWorldPosition)).First(n => CanPlaceFlagOn(player, n) && Pathfinder.HasRoamingArea(n, CtfMapGenerator.REQUIRED_SPAWN_ROAMING_AREA, onlyWithWayBack: true));

            if (holder == null) World.TakeOutOfWorld(flag, updateWorld: false);
            flag.SetPlaced();
            if (holder == null) World.PutIntoWorld(flag, node, updateWorld: false);
            else holder.DropItem(flag, node);

            player.FlagZone = CtfMapGenerator.AddFlagZone(World, flag, player.Territory);
            foreach (CtfCharacter c in player.Characters) c.UpdateOwnFlagZoneModifier();

            if (player == Opponent) OnOpponentFlagPlaced(node);
        }
        public void PlaceOwnFlagAutomatically(Player player)
        {
            PlaceOwnFlag(player);
            if (player == LocalPlayer) AddNotification(NotificationDefOf.FlagPlaced, LocalPlayer.Flag.WorldPosition);
        }

        /// <summary>
        /// Tells the local player that the opponent flag has a new place, but only where it is if they see it.
        /// </summary>
        private void OnOpponentFlagPlaced(BlockmapNode node)
        {
            if (node.IsVisibleBy(LocalPlayer.Actor))
            {
                World.SetZoneVisibility(Opponent.FlagZone, ZoneVisibility.VisibleForEveryone); // They don't have to find it anymore
                AddNotification(NotificationDefOf.OpponentFlagPlaced, Opponent.Flag.WorldPosition);
            }
            else AddNotification(NotificationDefOf.OpponentFlagPlaced, new List<Vector3>());
        }

        /// <summary>
        /// Gets called right before a character gets the effect of an item.
        /// <br/>The local player only gets to know which item it was, not what it did.
        /// </summary>
        public void OnItemConsumed(CtfCharacter character, EntityDef itemDef)
        {
            if (character.Owner != Opponent || !character.IsVisibleBy(LocalPlayer.Actor)) return;

            string verb = itemDef.GetCompProperties<CompProperties_CtfItem>().Category == ItemCategoryDefOf.Consumable ? "consumed" : "used";
            AddNotification(NotificationDefOf.OpponentConsumedItem, character.WorldPosition, UiColors.GetColoredName(character), verb, itemDef.LabelCapWord.WithArticle());
        }

        /// <summary>
        /// Gets called right before a character becomes invisible for their opponent.
        /// </summary>
        public void OnTurnInvisible(CtfCharacter character)
        {
            if (character.Owner != Opponent || !character.IsVisibleBy(LocalPlayer.Actor)) return;
            AddNotification(NotificationDefOf.OpponentTurnedInvisible, character.WorldPosition, UiColors.GetColoredName(character));
        }

        /// <summary>
        /// Gets called when a character walked onto a trap, before the trap has any effect.
        /// </summary>
        public void OnTrapTriggered(Entity trap, CtfCharacter victim)
        {
            if (victim.Owner == LocalPlayer) AddNotification(NotificationDefOf.OwnCharacterTrapped, trap.WorldPosition, UiColors.GetColoredName(victim), trap.LabelCapWord);
            else
            {
                AddNotification(NotificationDefOf.OpponentTrapped, trap.WorldPosition, UiColors.GetColoredName(victim), trap.LabelCapWord);
                OpponentsSpottedThisPhase.Add(victim); // The trap can also make them visible, but one notification is enough
            }
        }

        /// <summary>
        /// Destroys an entity or a whole wall column. The destroyer is null if it falls apart by itself.
        /// <br/>The local player gets to know it if it belongs to them or they see it, but not who it was.
        /// </summary>
        public void DestroyObject(IVisionTarget target, CtfCharacter destroyer = null)
        {
            Entity entity = target as Entity;
            Wall wall = target as Wall;
            List<IVisionTarget> targets = wall != null ? wall.Column.Walls.ToList<IVisionTarget>() : new List<IVisionTarget>() { target };

            // Notification
            bool isOwn = entity != null && entity.Actor == LocalPlayer.Actor;
            bool isDestroyedByLocalPlayer = destroyer != null && destroyer.Owner == LocalPlayer;
            if (!isDestroyedByLocalPlayer && (isOwn || targets.Any(t => t.IsVisibleBy(LocalPlayer.Actor))))
            {
                NotificationDef def = destroyer == null ? NotificationDefOf.ObjectFellApart : isOwn ? NotificationDefOf.PlaceableDestroyed : NotificationDefOf.ObjectDestroyed;
                string label = wall != null ? wall.LabelCapWord : entity.LabelCapWord;
                Vector3 position = wall != null ? wall.GetCenterWorldPosition() : entity.WorldPosition;
                AddNotification(def, position, isOwn ? $"Your {label}" : label.WithArticle().CapitalizeFirst());
            }

            World.DestroyObjects(targets, hitFrom: destroyer?.WorldPosition);
        }

        /// <summary>
        /// Gets called when the modifiers of any character change.
        /// </summary>
        public void OnModifiersChanged(CtfCharacter character)
        {
            UI.CharacterInfo.OnModifiersChanged(character);
            if (character.Owner == LocalPlayer) UI.UpdateSelectionPanel(character);
            if (SelectedCharacter == character) RefreshSelectedCharacter(); // Reselect character to update highlighted nodes and actions
        }

        private void StartCountdownToStartPlayerTurn()
        {
            State = MatchState.CountdownBeforePlayerTurn;
            CountdownBeforePlayerTurn = COUNTDOWN_LENGTH_BEFORE_PLAYER_TURN;
        }

        private void StartPlayerTurn()
        {
            Turn++;
            TurnStartTicks.Add(World.CurrentTick);
            foreach (CtfCharacter c in Characters) c.SetPhase(GetPhase(c));
            foreach (TurnComp comp in World.GetAllEntities().SelectMany(e => e.Components).OfType<TurnComp>().ToList()) comp.OnStartTurn(this);
            foreach (Player p in Players) p.OnStartTurn();
            StartPhase(Phases[0]);
        }

        /// <summary>
        /// All phases of a player turn in their order.
        /// </summary>
        private List<TurnPhase> Phases => MultiplayerMode switch
        {
            MultiplayerMode.Simultaneous => new List<TurnPhase>() { TurnPhase.All },
            MultiplayerMode.SemiSimultaneous => new List<TurnPhase>() { TurnPhase.Defend, TurnPhase.Attack },
            _ => throw new System.Exception($"Multiplayer mode {MultiplayerMode} not handled.")
        };

        /// <summary>
        /// Returns in which phase of the turn a character can act. Gets decided once at the start of the turn.
        /// </summary>
        private TurnPhase GetPhase(CtfCharacter character)
        {
            return MultiplayerMode switch
            {
                MultiplayerMode.Simultaneous => TurnPhase.All,
                MultiplayerMode.SemiSimultaneous => !character.IsInWorld || character.Owner.MapHalf.ContainsNode(character.OriginNode) ? TurnPhase.Defend : TurnPhase.Attack,
                _ => throw new System.Exception($"Multiplayer mode {MultiplayerMode} not handled.")
            };
        }

        private void StartPhase(TurnPhase phase)
        {
            CurrentPhase = phase;
            ResetSpottedThisPhase();

            // Skip the phase if nobody can do anything. If only one player can't, they still have to end it, because skipping it would tell the opponent.
            bool isSkipped = MatchType == CtfMatchType.Multiplayer && !Characters.Any(c => c.Phase == phase && c.CanAct);
            foreach (Player p in Players) p.TurnEnded = isSkipped;
            State = LocalPlayer.TurnEnded ? MatchState.WaitingForOtherPlayerTurn : MatchState.PlayerTurn;
            foreach (CtfCharacter c in Characters) c.UpdatePossibleActions();

            // Update UI
            UI.HideCenterNotification();
            if (phase != TurnPhase.All && !isSkipped) UI.ShowPhaseStart();
            UI.UpdateTurn();
            UI.UpdateSelectionPanels();
            if (SelectedCharacter != null) RefreshSelectedCharacter();
        }

        /// <summary>
        /// Ends the turn (or phase) of the local player. In multiplayer, they can take it back as long as the opponent hasn't ended theirs too.
        /// </summary>
        public void EndPlayerTurn()
        {
            if (State != MatchState.PlayerTurn) return;
            if (LocalPlayer.Characters.Any(x => x.IsInAction)) return;
            DeselectCharacter();
            NumSeenNotifications = Notifications.Count;

            if (MatchType == CtfMatchType.Singleplayer)
            {
                RespawnRemainingCharacters(LocalPlayer);
                StartNpcTurn();
            }
            if (MatchType == CtfMatchType.Multiplayer)
            {
                NetworkClient.Instance.SendMessage(new NetworkMessage_TurnEnded(this, hasEnded: true));
                State = MatchState.WaitingForOtherPlayerTurn;
            }

            // Update possible actions for all own characters to make sure player can no longer do actions when selecting characters
            foreach (CtfCharacter c in LocalPlayer.Characters) c.UpdatePossibleActions();
        }

        /// <summary>
        /// Lets the local player continue after they ended their turn (or phase). Happens once the message comes back from the server.
        /// </summary>
        public void ResumePlayerTurn()
        {
            if (!CanResumePlayerTurn) return;
            NetworkClient.Instance.SendMessage(new NetworkMessage_TurnEnded(this, hasEnded: false));
        }

        /// <summary>
        /// Characters for which the player didn't choose where to respawn do it on a random node, which is the same one for all clients.
        /// </summary>
        private void RespawnRemainingCharacters(Player player)
        {
            foreach (CtfCharacter c in player.Characters.Where(c => c.NeedsToRespawn))
            {
                BlockmapNode node = ChooseRandomly(() => player.GetRespawnNodes(c).RandomElement());
                new Action_UseAbility(c, AbilityDefOf.Respawn, target: null) { Choice = node }.Perform();
            }
        }

        /// <summary>
        /// Clears the list of notifications, except for the ones that came after the local player ended their turn (or phase). They stay until the end of the next one.
        /// </summary>
        private void RemoveSeenNotifications()
        {
            UI.RemoveNotifications(Notifications.Take(NumSeenNotifications).ToList());
        }

        /// <summary>
        /// Starts the turn where all bots and neutral characters make their move.
        /// </summary>
        public void StartNpcTurn()
        {
            RemoveSeenNotifications();
            State = MatchState.NpcTurn;
            ResetSpottedThisPhase();

            if (MatchType == CtfMatchType.Singleplayer) // There are no NPCs in multiplayer (yet)
            {
                UI.ShowCenterNotification("NPC Turn", Color.cyan);
                ((AIPlayer)Opponent).StartTurn();
            }
        }
        /// <summary>
        /// Ends the turn where all bots and neutral characters make their move.
        /// </summary>

        public void EndNpcTurn()
        {
            UI.HideCenterNotification();

            if (MatchType == CtfMatchType.Singleplayer) StartPlayerTurn();
            if (MatchType == CtfMatchType.Multiplayer)
            {
                if (MultiplayerMode == MultiplayerMode.Simultaneous) StartCountdownToStartPlayerTurn(); // Being the first to act matters
                else StartPlayerTurn();
            }
        }

        public void EndGame(bool won) => EndGame(won ? "You won!" : "You lost.");
        private void EndGame(string text)
        {
            StopTargeting();
            State = MatchState.GameFinished;
            World.Camera.Unfollow();
            VisionPreviewEntity = null;
            World.HideVisionPreview();
            SightLines.Hide();
            World.SetActiveVisionActor(null);
            UI.HideCenterNotification();
            UI.ShowEndGameScreen(text);
        }

        /// <summary>
        /// Removes everything that this match created in the scene.
        /// </summary>
        public void Destroy()
        {
            DeselectCharacter();
            World.Camera.Unfollow();
            World.Destroy();
        }

        /// <summary>
        /// A player wins as soon as one of their characters has brought the opponent flag to their own territory.
        /// </summary>
        private bool IsGameOver(out Player winner)
        {
            winner = Players.FirstOrDefault(p => p.Characters.Any(c => c.IsCarryingOpponentFlag && c.IsInOwnTerritory));
            return winner != null;
        }

        #endregion

        #region Update / Tick

        public void HandleInputs()
        {
            HelperFunctions.UnfocusNonInputUiElements();

            // V - Vision (debug)
            if (DevMode && Input.GetKeyDown(KeyCode.V))
            {
                if (World.ActiveVisionActor == LocalPlayer.Actor) World.SetActiveVisionActor(null);
                else if (World.ActiveVisionActor == null) World.SetActiveVisionActor(LocalPlayer.Opponent.Actor);
                else World.SetActiveVisionActor(LocalPlayer.Actor);
            }

            // Esc - Menu (while a context menu is open or while choosing a node for an ability, it only cancels that)
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (ContextMenu.Instance.IsShown) ContextMenu.Instance.Hide();
                else if (Targeting == null && IsLoaded) UI.MatchMenu.Toggle();
            }

            if (IsMatchRunning) HandleDisplayInputs();

            switch(State)
            {
                case MatchState.PlayerTurn:
                    HandlePlayerInputs();
                    break;
            }
        }

        /// <summary>
        /// In multiplayer, the clock of the server decides how many ticks are simulated.
        /// </summary>
        public void Tick()
        {
            if (HasOpponentLeft && (IsMatchRunning || State == MatchState.MatchReadyToStart)) EndGame("Your opponent left.");

            if (MatchType == CtfMatchType.Singleplayer || !IsMatchRunning)
            {
                IsWaitingForServer = false;
                SimulateTick();
                return;
            }

            int numExtraTicks = Mathf.CeilToInt(TicksToCatchUp / 10f);
            TicksToCatchUp -= numExtraTicks;

            int numTicks = 1 + numExtraTicks;
            IsWaitingForServer = true;
            for (int i = 0; i < numTicks && IsMatchRunning; i++)
            {
                if (CurrentTick >= ServerTick) break;
                IsWaitingForServer = false;
                SimulateTick();
            }

            UpdateDelay();
        }

        /// <summary>
        /// Keeps the match as close to the clock of the server as the connection allows, so that actions happen as soon as possible.
        /// <br/>Ticks that were never needed to bridge a gap between two messages of the server are only a delay, so they get caught up.
        /// </summary>
        private void UpdateDelay()
        {
            LowestTicksBehind = Mathf.Min(LowestTicksBehind, ServerTick - CurrentTick);

            TicksUntilDelayCheck--;
            if (TicksUntilDelayCheck > 0) return;

            TicksToCatchUp = LowestTicksBehind;
            LowestTicksBehind = int.MaxValue;
            TicksUntilDelayCheck = DELAY_CHECK_INTERVAL;
        }

        private void SimulateTick()
        {
            World?.Tick();

            if (IsMatchRunning)
            {
                CurrentTick++;
                foreach (CtfCharacter c in Characters) c.TickAnimation(); // After the world, because it can remove things from it

                if (MatchType == CtfMatchType.Multiplayer)
                {
                    while (IsMatchRunning && QueuedNetworkMessages.Count > 0 && QueuedNetworkMessages.Peek().Tick <= CurrentTick) HandleNetworkMessage(QueuedNetworkMessages.Dequeue());
                    if (IsMatchRunning) DesyncChecker.Tick();
                }
            }

            if (IsMatchRunning)
            {
                UpdateVisibleOpponents();
                UpdateSpottedPlaceables();
                UpdateOpponentFlagZone();
                UpdateKnownFlagPositions();
            }

            switch (State)
            {
                case MatchState.Loading_GeneratingWorld:
                    WorldGenerator.UpdateGeneration();
                    break;

                case MatchState.CountdownBeforePlayerTurn: // Multiplayer only
                    UpdateCountdownBeforePlayerTurn();
                    break;

                case MatchState.WaitingForOtherPlayerTurn: // Multiplayer only
                    if (Players.All(p => p.TurnEnded) && !Characters.Any(c => c.IsInAction))
                    {
                        foreach (Player p in Players) RespawnRemainingCharacters(p); // Not earlier, because players can still take back that they ended their turn
                        int nextPhaseIndex = Phases.IndexOf(CurrentPhase) + 1;
                        if (nextPhaseIndex < Phases.Count)
                        {
                            RemoveSeenNotifications();
                            StartPhase(Phases[nextPhaseIndex]);
                        }
                        else StartNpcTurn();
                    }
                    break;

                case MatchState.NpcTurn:
                    if (MatchType == CtfMatchType.Singleplayer)
                    {
                        AIPlayer opp = (AIPlayer)Opponent;
                        opp.TickTurn();
                        if (opp.TurnFinished) EndNpcTurn();
                    }
                    else EndNpcTurn(); // no NPCs in multiplayer (yet)
                    break;
            }
        }

        /// <summary>
        /// Tells the local player about opponents that just became visible, but only once per player turn and NPC turn for each.
        /// <br/>Also tells when a visible opponent sees another own character for the first time. Entering the flag zone is always told.
        /// <br/>Opponents that were out of sight for a moment but didn't move are not new.
        /// </summary>
        private void UpdateVisibleOpponents()
        {
            foreach (CtfCharacter opponent in Opponent.Characters)
            {
                bool isVisible = opponent.IsVisibleBy(LocalPlayer.Actor);
                bool isNewlyVisible = isVisible && VisibleOpponents.Add(opponent);
                if (!isVisible) VisibleOpponents.Remove(opponent);

                bool isStillThere = isNewlyVisible && LastSpottedNodes.TryGetValue(opponent, out BlockmapNode lastNode) && lastNode == opponent.OriginNode;
                if (isVisible) LastSpottedNodes[opponent] = opponent.OriginNode;

                bool isInFlagZone = isVisible && LocalPlayer.FlagZone != null && LocalPlayer.FlagZone.ContainsNode(opponent.OriginNode);
                bool isNewlyInFlagZone = isInFlagZone && VisibleOpponentsInFlagZone.Add(opponent) && !isStillThere;
                if (!isInFlagZone) VisibleOpponentsInFlagZone.Remove(opponent);

                List<CtfCharacter> seenCharacters = isVisible ? GetCharactersSeenBy(opponent) : new List<CtfCharacter>();
                bool hasSpottedNewCharacter = seenCharacters.Any(c => !SpottedCharacters[opponent].Contains(c));
                SpottedCharacters[opponent].UnionWith(seenCharacters);

                if (isNewlyInFlagZone)
                {
                    OpponentsSpottedThisPhase.Add(opponent); // One notification is enough
                    AddNotification(NotificationDefOf.OpponentInFlagZone, opponent, UiColors.GetColoredName(opponent));
                    StopCharactersSeeing(opponent);
                }
                else
                {
                    bool isNewlySpotted = isNewlyVisible && !isStillThere && OpponentsSpottedThisPhase.Add(opponent);
                    if (isNewlySpotted) StopCharactersSeeing(opponent);

                    if (isInFlagZone) continue; // Already told, and more important
                    if (hasSpottedNewCharacter || (isNewlySpotted && seenCharacters.Count > 0))
                    {
                        OpponentsSpottedThisPhase.Add(opponent);
                        ToldSpottedCharacters[opponent].UnionWith(seenCharacters);
                        AddNotification(NotificationDefOf.SpottedByOpponent, opponent, UiColors.GetColoredName(opponent), string.Join(", ", ToldSpottedCharacters[opponent].Select(c => UiColors.GetColoredName(c))));
                    }
                    else if (isNewlySpotted) AddNotification(NotificationDefOf.OpponentSpotted, opponent, UiColors.GetColoredName(opponent));
                }
            }
        }

        /// <summary>
        /// Returns all characters of the local player that the given opponent sees right now.
        /// </summary>
        private List<CtfCharacter> GetCharactersSeenBy(CtfCharacter opponent) => LocalPlayer.Characters.Where(c => c.IsVisibleBy(opponent)).ToList();

        /// <summary>
        /// Returns who sees whom between both players right now, as far as it is about the given character and the local player can know it.
        /// <br/>For an opponent, that's all own characters they see. For an own character, that's all visible opponents that see them.
        /// </summary>
        private List<(CtfCharacter Viewer, CtfCharacter Target)> GetSightsOf(CtfCharacter character)
        {
            if (character == null) return new List<(CtfCharacter, CtfCharacter)>();

            List<CtfCharacter> viewers = character.Owner == LocalPlayer ? Opponent.Characters : new List<CtfCharacter>() { character };
            return viewers.Where(v => v.IsVisible).SelectMany(v => GetCharactersSeenBy(v).Select(t => (v, t))).Where(s => character == s.v || character == s.t).ToList();
        }

        /// <summary>
        /// Lets the player be told again about everyone who gets spotted from now on.
        /// </summary>
        private void ResetSpottedThisPhase()
        {
            OpponentsSpottedThisPhase.Clear();
            foreach (CtfCharacter opponent in Opponent.Characters)
            {
                if (!VisibleOpponents.Contains(opponent)) LastSpottedNodes.Remove(opponent);
                ResetSpottedCharacters(opponent);
            }
        }

        /// <summary>
        /// Forgets which own characters the opponent has spotted, except for the ones that the local player sees them looking at right now.
        /// </summary>
        private void ResetSpottedCharacters(CtfCharacter opponent)
        {
            SpottedCharacters[opponent] = VisibleOpponents.Contains(opponent) ? GetCharactersSeenBy(opponent).ToHashSet() : new HashSet<CtfCharacter>();
            ToldSpottedCharacters[opponent] = new HashSet<CtfCharacter>();
        }

        /// <summary>
        /// Gets called when the player removed a notification from the list.
        /// </summary>
        public void OnNotificationDismissed(Notification notification)
        {
            if (notification.Def == NotificationDefOf.SpottedByOpponent) ResetSpottedCharacters((CtfCharacter)notification.Entity);
        }

        /// <summary>
        /// Tells the local player about traps and other placeables of the opponent when they see them for the first time.
        /// </summary>
        private void UpdateSpottedPlaceables()
        {
            foreach (Entity placeable in Opponent.Actor.Entities.Where(e => e.HasComponent<Comp_Placeable>()))
            {
                if (!placeable.IsVisibleBy(LocalPlayer.Actor) || !SpottedPlaceables.Add(placeable)) continue;

                NotificationDef def = placeable.HasComponent<Comp_Trap>() ? NotificationDefOf.TrapSpotted : NotificationDefOf.OpponentSpotted;
                AddNotification(def, placeable.WorldPosition, placeable.LabelCapWord);
                StopCharactersSeeing(placeable);
            }
        }

        /// <summary>
        /// Shows the flag zone of the opponent as soon as the local player has seen the flag in it, and tells them that they found it.
        /// </summary>
        private void UpdateOpponentFlagZone()
        {
            if (Opponent.FlagZone == null || Opponent.FlagZone.CanBeSeenBy(LocalPlayer.Actor)) return;
            if (!Opponent.Flag.IsVisibleBy(LocalPlayer.Actor)) return;

            World.SetZoneVisibility(Opponent.FlagZone, ZoneVisibility.VisibleForEveryone);
            AddNotification(NotificationDefOf.OpponentFlagFound, Opponent.Flag.WorldPosition);
        }

        private void UpdateKnownFlagPositions()
        {
            foreach (Player player in Players)
            {
                Entity flagOrHolder = player.Flag.IsInInventory ? player.Flag.Holder : player.Flag;
                if (flagOrHolder.IsVisibleBy(LocalPlayer.Actor)) KnownFlagPositions[player] = flagOrHolder.WorldPosition;
            }
        }

        /// <summary>
        /// Stops everyone who walks and sees the opponent or trap, so that the player can react. Only if the player turned it on.
        /// </summary>
        private void StopCharactersSeeing(Entity entity)
        {
            if (!IsStopOnSightEnabled) return;
            foreach (CtfCharacter c in LocalPlayer.Characters)
            {
                if (c.CurrentAction is not Action_Movement || !entity.IsVisibleBy(c)) continue;

                if (MatchType == CtfMatchType.Singleplayer) StopCharacter(c);
                else NetworkClient.Instance.SendMessage(new NetworkMessage_StopCharacter(c));
            }
        }

        private void StopCharacter(CtfCharacter character)
        {
            if (character.CurrentAction is Action_Movement) character.MovementComp.StopAtNextNode();
        }

        public void Render(float alpha)
        {
            World?.Render(IsWaitingForServer ? 1f : alpha); // Without new ticks, there is nothing to interpolate to

            if (IsMatchRunning)
            {
                if (Targeting != null) UpdateTargeting();
                else
                {
                    UpdateHoveredMove();
                    UpdateCharacterSelection();
                }
                UpdateVisionPreview();
                SightLines.Show(GetSightsOf(FocusedCharacter));
            }

            switch(State)
            {
                case MatchState.PlayerTurn:
                    if (Opponent.TurnEnded && !UI.IsShowingTimedCenterNotification) UI.ShowCenterNotification(CurrentPhase == TurnPhase.All ? "Opponent has ended their turn" : $"Opponent has ended their {CurrentPhase} phase", Color.cyan);
                    break;

                case MatchState.WaitingForOtherPlayerTurn: // Multiplayer only
                    if (!Opponent.TurnEnded && !UI.IsShowingTimedCenterNotification) UI.ShowCenterNotification($"You ended your {(CurrentPhase == TurnPhase.All ? "turn" : $"{CurrentPhase} phase")}, waiting for the other player", Color.cyan);
                    break;
            }
        }

        private void UpdateCountdownBeforePlayerTurn()
        {
            CountdownBeforePlayerTurn -= GameLoop.TickDeltaTime;
            if (CountdownBeforePlayerTurn <= 0)
            {
                UI.HideCenterNotification();
                StartPlayerTurn();
            }
            else
            {
                UI.ShowCenterNotification($"Next turn starts in {Mathf.CeilToInt(CountdownBeforePlayerTurn)}", Color.red);
            }
        }

        /// <summary>
        /// Gets called every frame during your turn.
        /// </summary>
        private void HandlePlayerInputs()
        {
            // Right click - Move along the previewed path, as far as possible in this turn
            if (Targeting == null && World.Camera.IsRightClick && HoveredPath != null && !IsHoveredPathBlocked && !SelectedCharacter.IsInAction)
            {
                BlockmapNode targetNode = SelectedCharacter.GetFurthestPossibleNode(HoveredPath, onlyVisible: false);
                if (targetNode == null) return;

                PerformPlayerAction(SelectedCharacter.PossibleMoves[targetNode]);
                UnhighlightNodes();
            }
        }

        /// <summary>
        /// Shows the path preview line to the currently hovered node and shows the cost in the character info.
        /// <br/>White is the part that the character would move with a right click, yellow the part that needs more turns. If the target is occupied, it is red.
        /// </summary>
        private void UpdateHoveredMove()
        {
            HoveredPath = null;
            if (SelectedCharacter == null) return;
            if (SelectedCharacter.IsInAction) return;

            PathPreview.gameObject.SetActive(false);

            // Search a bit further every frame, so that a big map never causes a lag
            if (SelectedCharacter.IsInWorld) SelectedCharacter.PathSearch.Continue(maxNodes: PATH_SEARCH_NODES_PER_FRAME);

            if (HelperFunctions.IsMouseOverUiExcept(UI.CharacterLabelsContainer)) return;
            HoveredAction = null;
            if (!SelectedCharacter.IsInWorld) return;

            // Check if there is a path to the hovered node
            BlockmapNode targetNode = World.HoveredNode;
            if (targetNode == null || targetNode == SelectedCharacter.OriginNode) return;
            if (!SelectedCharacter.PathSearch.HasPathTo(targetNode)) return;

            HoveredPath = SelectedCharacter.PathSearch.GetPath(targetNode);
            IsHoveredPathBlocked = !CanCharacterMoveOn(SelectedCharacter, targetNode, onlyVisible: true);
            PathPreview.gameObject.SetActive(true);

            // Someone is already there
            if (IsHoveredPathBlocked)
            {
                Pathfinder.ShowPathPreview(PathPreview, HoveredPath, PATH_PREVIEW_WIDTH, PATH_PREVIEW_COLOR_BLOCKED);
                return;
            }

            BlockmapNode reachableNode = SelectedCharacter.GetFurthestPossibleNode(HoveredPath, onlyVisible: true);
            if (reachableNode != null) HoveredAction = SelectedCharacter.PossibleMoves[reachableNode];
            Pathfinder.ShowPathPreview(PathPreview, HoveredPath, PATH_PREVIEW_WIDTH, PATH_PREVIEW_COLOR, reachableNode, PATH_PREVIEW_COLOR_LATER);
        }

        /// <summary>
        /// While holding Alt or with the button turned on, hovering a node shows what the selected character would see from there, no matter who stands on it.
        /// <br/>If nobody is selected, hovering an own character shows what they see right now. Hovering a character panel or an own placeable that can see always does.
        /// </summary>
        private void UpdateVisionPreview()
        {
            VisionPreviewEntity = null;
            VisionPreviewNode = null;

            CtfCharacter hoveredCharacter = UI.HoveredPanelCharacter ?? HoveredCharacter;
            Entity hoveredPlaceable = UI.HoveredPanelCharacter == null ? HoveredSeeingPlaceable : null;
            bool isFromHoveredNode = UI.HoveredPanelCharacter == null && hoveredPlaceable == null && SelectedCharacter != null && SelectedCharacter.IsInWorld;
            if (hoveredPlaceable != null)
            {
                VisionPreviewEntity = hoveredPlaceable;
                VisionPreviewNode = hoveredPlaceable.OriginNode;
            }
            else if (isFromHoveredNode)
            {
                BlockmapNode hoveredNode = hoveredCharacter?.GetLastSeenInfo(LocalPlayer.Actor)?.OriginNode ?? World.HoveredNode;
                if (hoveredNode != null && hoveredNode.IsPassable(SelectedCharacter, knownBy: LocalPlayer.Actor) && !HelperFunctions.IsMouseOverUiExcept(UI.CharacterLabelsContainer))
                {
                    VisionPreviewEntity = SelectedCharacter;
                    VisionPreviewNode = hoveredNode;
                }
            }
            else if (hoveredCharacter != null && hoveredCharacter.Owner == LocalPlayer && hoveredCharacter.IsInWorld)
            {
                VisionPreviewEntity = hoveredCharacter;
                VisionPreviewNode = hoveredCharacter.OriginNode;
            }

            if (IsPreviewingVision && VisionPreviewEntity != null)
            {
                World.ShowVisionPreview(VisionPreviewEntity, VisionPreviewNode);
                LastNodePreviewCharacter = isFromHoveredNode ? SelectedCharacter : null;
                return;
            }

            // Keep the last preview from a node, so that it doesn't flicker while moving the mouse over trees
            if (IsPreviewingVision && LastNodePreviewCharacter != null && LastNodePreviewCharacter == SelectedCharacter) return;

            World.HideVisionPreview();
            LastNodePreviewCharacter = null;
        }

        /// <summary>
        /// Gets called every frame instead of the default inputs while the player is choosing something for an ability.
        /// </summary>
        private void UpdateTargeting()
        {
            bool isMouseOverUi = HelperFunctions.IsMouseOverUiExcept(UI.CharacterLabelsContainer);
            Targeting.Update(isMouseOverUi);
            if (!isMouseOverUi) HoveredAction = Targeting.Action; // Shows the cost

            // Right click / Esc - Cancel
            if (Input.GetKeyDown(KeyCode.Escape) || (World.Camera.IsRightClick && !isMouseOverUi)) CancelTargeting();

            // Left click - Confirm
            else if (Input.GetMouseButtonDown(0) && Targeting.HoveredChoice != null) ConfirmTargeting();
        }

        private void UpdateCharacterSelection()
        {
            if (Input.GetMouseButtonDown(0) && !HelperFunctions.IsMouseOverUi())
            {
                CtfCharacter hoveredCharacter = HoveredCharacter;

                // Deselect character
                if (hoveredCharacter == null) DeselectCharacter();

                // Select character (or pan to when double clicking)
                else if (hoveredCharacter.Owner == LocalPlayer)
                {
                    if (Time.time - LastSelectClickTime < DoubleClickTimeThreshold) // Double click detected
                        World.CameraPanToFocusEntity(hoveredCharacter, duration: 0.5f, false);

                    else SelectCharacter(hoveredCharacter);

                    LastSelectClickTime = Time.time;
                }
            }
        }

        /// <summary>
        /// Gets called every frame while a match is running.
        /// </summary>
        private void HandleDisplayInputs()
        {
            // G - Toggle grid
            if (Input.GetKeyDown(KeyCode.G)) World.ToggleGridOverlay();

            // Alt + Scroll - Enable vision cutoff / change its altitude
            if (Input.GetKey(KeyCode.LeftAlt) && !HelperFunctions.IsMouseOverUiExcept(UI.CharacterLabelsContainer))
            {
                if (Input.mouseScrollDelta.y < 0) ChangeVisionCutoffAltitude(-1);
                if (Input.mouseScrollDelta.y > 0) ChangeVisionCutoffAltitude(1);
            }

            UpdateVisionCutoff();
        }

        private void UpdateVisionCutoff()
        {
            // Enable it when the selected character gets below a roof, disable it when they leave (except if the player enabled it)
            bool isBelowRoof = SelectedCharacter != null && SelectedCharacter.IsInWorld && World.GetNodes(SelectedCharacter.OriginNode.WorldCoordinates).Any(n => n.BaseAltitude > SelectedCharacter.OriginNode.MaxAltitude);
            if (isBelowRoof != IsSelectedCharacterBelowRoof)
            {
                IsSelectedCharacterBelowRoof = isBelowRoof;
                if (isBelowRoof && !IsVisionCutoffEnabled) SetVisionCutoff(true, isFromCharacter: true);
                else if (!isBelowRoof && IsVisionCutoffFromCharacter) SetVisionCutoff(false);
            }

            // Disabled
            if (!IsVisionCutoffEnabled)
            {
                if (World.DisplaySettings.IsVisionCutoffEnabled) World.SetVisionCutoffMode(VisionCutoffMode.Off);
                return;
            }

            // Follow the selected character. Only when their altitude changes, so that the player can still change it.
            if (SelectedCharacter != null && SelectedCharacter.IsInWorld)
            {
                int characterCutoffAltitude = GetVisionCutoffAltitude(SelectedCharacter.OriginNode);
                if (characterCutoffAltitude != CharacterCutoffAltitude) VisionCutoffAltitude = characterCutoffAltitude;
                CharacterCutoffAltitude = characterCutoffAltitude;
            }

            // Only update the world if something changed
            if (!World.DisplaySettings.IsVisionCutoffEnabled || World.DisplaySettings.VisionCutoffAltitude != VisionCutoffAltitude) World.EnableAbsoluteVisionCutoffAt(VisionCutoffAltitude);
        }

        /// <summary>
        /// Returns the altitude at which the world gets cut off to be able to see what is on the given node when it is below a roof.
        /// </summary>
        private int GetVisionCutoffAltitude(BlockmapNode targetNode)
        {
            int cutoffAltitude = targetNode.MaxAltitude + 3;

            // Cut lower if there is a low ceiling
            foreach (DynamicNode node in World.GetDynamicNodes(targetNode.WorldCoordinates))
                if (node.BaseAltitude > targetNode.MaxAltitude)
                    cutoffAltitude = Mathf.Min(cutoffAltitude, node.MinUndersideAltitude - 1);

            return cutoffAltitude;
        }

        private void InitRandomState()
        {
            Random.State previousState = Random.state;
            Random.InitState(MatchInfo.Settings.Seed);
            RandomState = Random.state;
            Random.state = previousState;
        }

        #endregion

        #region Actions

        public void SelectCharacter(CtfCharacter c)
        {
            if (!IsMatchRunning) return;
            if (SelectedCharacter == c) return;
            if (c.Owner != LocalPlayer) return;

            // Deselect previous
            DeselectCharacter();

            // Select new
            SelectedCharacter = c;

            RefreshSelectedCharacter();
        }
        private void DeselectCharacter()
        {
            StopTargeting();
            UnhighlightNodes();
            HoveredPath = null;
            PathPreview.gameObject.SetActive(false);
            if (IsVisionCutoffFromCharacter) SetVisionCutoff(false);
            IsSelectedCharacterBelowRoof = false;
            CharacterCutoffAltitude = null;
            if (SelectedCharacter != null)
            {
                UI.DeselectCharacter(SelectedCharacter);
                SelectedCharacter.ShowSelectionIndicator(false);
            }
            SelectedCharacter = null;
        }

        public void RefreshSelectedCharacter()
        {
            if (SelectedCharacter == null) return;

            StopTargeting();

            // UI
            UI.SelectCharacter(SelectedCharacter);
            SelectedCharacter.ShowSelectionIndicator(SelectedCharacter.IsInWorld);

            HighlightPossibleMoves();
        }

        private void HighlightPossibleMoves()
        {
            UnhighlightNodes();
            if (!SelectedCharacter.IsInAction)
            {
                HighlightNodes(SelectedCharacter.PossibleMoves.Select(x => x.Key).ToHashSet(), MultiOverlayColor.Green);
            }
        }

        private void HighlightNodes(HashSet<BlockmapNode> nodes, MultiOverlayColor color)
        {
            HighlightedNodes = nodes;
            HashSet<BlockmapNode> addedNodes = new HashSet<BlockmapNode>();
            foreach (BlockmapNode node in HighlightedNodes)
            {
                node.ShowMultiOverlay(ReachableTileOverlay, color);
                if (node is DynamicNode surfaceNode && surfaceNode.WaterNode != null) // Also highlight waternodes on top of surface nodes
                {
                    surfaceNode.WaterNode.ShowMultiOverlay(ReachableTileOverlay, color);
                    addedNodes.Add(surfaceNode.WaterNode);
                }
            }

            foreach (BlockmapNode node in addedNodes) HighlightedNodes.Add(node);
        }
        private void UnhighlightNodes()
        {
            foreach (BlockmapNode node in HighlightedNodes) node.HideMultiOverlay();
            HighlightedNodes.Clear();
        }

        /// <summary>
        /// Performs an ability of the local player. If something in the world needs to be chosen for it, the player has to do that first.
        /// </summary>
        public void UseAbility(Action_UseAbility action)
        {
            if (Targeting != null) CancelTargeting();

            if (action.NeedsChoice) StartTargeting(action);
            else PerformPlayerAction(action);
        }

        /// <summary>
        /// Starts to use an ability of the selected character, if possible right now.
        /// </summary>
        public void StartAbility(CtfCharacter character, AbilityDef def)
        {
            if (SelectedCharacter != character) return;

            Action_UseAbility action = character.ShownAbilities.FirstOrDefault(a => a.Def == def);
            if (action != null && action.CanPlayerStartNow()) UseAbility(action);
        }

        private void StartTargeting(Action_UseAbility action)
        {
            Targeting = new AbilityTargeting(action);
            HoveredPath = null;
            PathPreview.gameObject.SetActive(false);
            UnhighlightNodes();
            HighlightNodes(Targeting.Choices.OfType<BlockmapNode>().ToHashSet(), MultiOverlayColor.Yellow);

            // Without a position of the character, the nodes can be anywhere, so show the closest one
            if (!action.Character.IsInWorld) World.Camera.PanTo(0.5f, Targeting.Choices.OfType<BlockmapNode>().Select(n => n.MeshCenterWorldPosition).OrderBy(p => Vector3.Distance(p, World.Camera.CurrentPosition)).First());
        }
        private void ConfirmTargeting()
        {
            Action_UseAbility action = Targeting.Action;
            if (!action.CanPerformNow()) return;
            if (!action.GetChoices(onlyVisible: true).Contains(action.Choice)) return; // Another character can have changed something in the meantime

            StopTargeting();
            UnhighlightNodes();
            PerformPlayerAction(action);
        }
        private void CancelTargeting()
        {
            Targeting.Action.Choice = null;
            StopTargeting();
            HighlightPossibleMoves();
        }
        private void StopTargeting()
        {
            if (Targeting == null) return;
            Targeting.End();
            Targeting = null;
        }

        /// <summary>
        /// All actions that the local player takes need to be sent to this function.
        /// </summary>
        public void PerformPlayerAction(CharacterAction action)
        {
            if (MatchType == CtfMatchType.Singleplayer) action.Perform();
            if (MatchType == CtfMatchType.Multiplayer) PerformMultiplayerAction(action);
        }

        /// <summary>
        /// Tells the local player that something happened. Must only contain what they are allowed to know.
        /// <br/>The text arguments replace the placeholders in the text of the def.
        /// </summary>
        public void AddNotification(NotificationDef def, List<Vector3> positions, params string[] textArguments)
        {
            AddNotification(new Notification(def, string.Format(def.Text, textArguments), positions, Turn));
        }
        public void AddNotification(NotificationDef def, Vector3 position, params string[] textArguments)
        {
            AddNotification(def, new List<Vector3>() { position }, textArguments);
        }
        public void AddNotification(NotificationDef def, Entity entity, params string[] textArguments) // Leads to where the entity was last seen
        {
            List<Vector3> positions = entity.IsInWorld ? new List<Vector3>() { entity.WorldPosition } : new List<Vector3>();
            AddNotification(new Notification(def, string.Format(def.Text, textArguments), positions, Turn, entity));
        }
        private void AddNotification(Notification notification)
        {
            Notifications.Add(notification);
            UI.AddNotification(notification);
        }

        public void ToggleDevMode() => SetDevMode(!DevMode);
        public void SetDevMode(bool active)
        {
            DevMode = active;

            UI.OnSetDevMode(DevMode);
            foreach (Player p in Players) p.OnSetDevMode(DevMode);

            if (!DevMode) World.SetActiveVisionActor(LocalPlayer.Actor);
        }

        /// <summary>
        /// Returns if an item can be added to a slot of a character out of nothing (or the opponent flag from where it is), which is only possible in dev mode. Not synced in multiplayer.
        /// </summary>
        public bool CanAddItemInDevMode(CtfCharacter character, ItemSlot slot)
        {
            return DevMode && MatchType == CtfMatchType.Singleplayer && character.IsInWorld && character.CanHoldItemsIn(slot) && character.GetItem(slot) == null;
        }
        public void AddItemInDevMode(CtfCharacter character, EntityDef itemDef)
        {
            CtfItem item = itemDef == EntityDefOf.Flag ? character.Opponent.Flag : CreateItem(itemDef, character.OriginNode);
            World.AddToInventory(item, character, updateWorld: false);

            foreach (CtfCharacter c in Characters) c.UpdatePossibleActions(); // Without the flag zone, others can go to more nodes too
            if (SelectedCharacter == character) RefreshSelectedCharacter();
        }

        /// <summary>
        /// Returns if modifiers of a character can be added and removed out of nothing, which is only possible in dev mode. Not synced in multiplayer.
        /// </summary>
        public bool CanChangeModifiersInDevMode => DevMode && MatchType == CtfMatchType.Singleplayer && IsMatchRunning;

        /// <summary>
        /// Adds a modifier to a character that stays until it gets removed again, except if something has to happen when it ends. If the character already has it, it ends now.
        /// </summary>
        public void ToggleModifierInDevMode(CtfCharacter character, ModifierDef def)
        {
            if (character.HasModifier(def))
            {
                character.RemoveModifier(def);
                def.EndEffect?.Invoke(character);
            }
            else character.AddModifier(def, def.EndEffect != null ? DEV_MODE_MODIFIER_TIME : Modifier.NO_LIMIT);

            if (SelectedCharacter == character) RefreshSelectedCharacter();
        }

        /// <summary>
        /// Without a selected character, the cutoff starts slightly above the ground that the camera is looking at.
        /// </summary>
        public void ToggleVisionCutoff()
        {
            SetVisionCutoff(!IsVisionCutoffEnabled);

            if (IsVisionCutoffEnabled && SelectedCharacter == null)
            {
                BlockmapNode node = World.GetGroundNode(World.GetWorldCoordinates(World.Camera.CurrentPosition));
                if (node != null) VisionCutoffAltitude = GetVisionCutoffAltitude(node); // The camera can also look outside of the world
            }
        }
        private void SetVisionCutoff(bool enabled, bool isFromCharacter = false)
        {
            IsVisionCutoffEnabled = enabled;
            IsVisionCutoffFromCharacter = isFromCharacter;
            CharacterCutoffAltitude = null;
        }

        /// <summary>
        /// If the cutoff is not enabled yet, it only gets enabled at the default altitude.
        /// </summary>
        public void ChangeVisionCutoffAltitude(int change)
        {
            if (!IsVisionCutoffEnabled)
            {
                ToggleVisionCutoff();
                return;
            }

            VisionCutoffAltitude = Mathf.Clamp(VisionCutoffAltitude + change, 0, World.MAX_ALTITUDE);
        }

        public void ToggleVisionPreview() => IsVisionPreviewEnabled = !IsVisionPreviewEnabled;
        public void ToggleStopOnSight()
        {
            IsStopOnSightEnabled = !IsStopOnSightEnabled;
        }

        #endregion

        #region Getters

        public List<CtfCharacter> GetCharacters(BlockmapNode node)
        {
            return node.Entities.Where(x => x is CtfCharacter).Select(x => (CtfCharacter)x).ToList();
        }

        /// <summary>
        /// Returns the closest node to walk to from the given one (or itself) that has no item on it, so that items don't get dropped on top of each other.
        /// <br/>Only if there is none, like on a small roof, it can also be somewhere that is reached by climbing or through a closed door.
        /// </summary>
        public BlockmapNode GetClosestNodeWithoutItem(BlockmapNode startNode, CtfItem ignoredItem = null)
        {
            return SearchNodeWithoutItem(startNode, ignoredItem, onlyWalking: true) ?? SearchNodeWithoutItem(startNode, ignoredItem, onlyWalking: false) ?? startNode;
        }
        private BlockmapNode SearchNodeWithoutItem(BlockmapNode startNode, CtfItem ignoredItem, bool onlyWalking)
        {
            Queue<BlockmapNode> queue = new Queue<BlockmapNode>();
            HashSet<BlockmapNode> visited = new HashSet<BlockmapNode>() { startNode };
            queue.Enqueue(startNode);

            while (queue.Count > 0)
            {
                BlockmapNode node = queue.Dequeue();
                if (!node.Entities.Any(e => e is CtfItem && e != ignoredItem)) return node;

                foreach (Transition t in node.Transitions)
                {
                    if (onlyWalking && (t is not AdjacentWalkTransition || t is InteractTransition)) continue;
                    if (t.To is not WaterNode && t.To.IsPassable() && visited.Add(t.To)) queue.Enqueue(t.To);
                }
            }

            return null;
        }

        /// <summary>
        /// Returns if the flag of a player can get a new place on the given node. Not in water, because not everyone can swim.
        /// </summary>
        public bool CanPlaceFlagOn(Player player, BlockmapNode node) => HasSpaceForFlagZone(player, node) && node is not WaterNode && node.IsPassable() && !node.Entities.Any(e => e is CtfItem && e != player.Flag);

        /// <summary>
        /// Returns if a flag zone around the given node would be completely inside of the territory of the player.
        /// </summary>
        public bool HasSpaceForFlagZone(Player player, BlockmapNode node)
        {
            int size = Mathf.FloorToInt(CtfMapGenerator.FLAG_ZONE_RADIUS);
            Zone territory = player.Territory;
            Vector2Int coordinates = node.WorldCoordinates;
            return coordinates.x - size >= territory.MinX && coordinates.x + size <= territory.MaxX && coordinates.y - size >= territory.MinY && coordinates.y + size <= territory.MaxY;
        }

        /// <summary>
        /// Returns if an item can be thrown onto the given node, so that it can be picked up again and doesn't lie on top of another one.
        /// </summary>
        public bool CanItemLandOn(BlockmapNode node) => node.IsPassable() && !node.Entities.Any(e => e is CtfItem) && Pathfinder.HasRoamingArea(node, CtfMapGenerator.REQUIRED_SPAWN_ROAMING_AREA, onlyWithWayBack: true);

        /// <summary>
        /// Returns how many turns ago the given world tick was. 0 = in this turn.
        /// </summary>
        public int GetTurnsSince(int worldTick) => Turn - Mathf.Max(1, TurnStartTicks.Count(t => t <= worldTick)); // Everything before the match counts as turn 1

        public CtfCharacter GetCharacterById(int id) => Characters.First(c => c.Id == id);

        public Player GetPlayerByClientId(string clientId) => Players.First(p => p.ClientId == clientId);

        /// <summary>
        /// Returns if this character can still do something before the turn is over, now or in a later phase.
        /// </summary>
        public bool CanStillActThisTurn(CtfCharacter character) => State != MatchState.NpcTurn && Phases.IndexOf(character.Phase) >= Phases.IndexOf(CurrentPhase);

        /// <summary>
        /// Returns if the local player has ended their turn (or phase), but can still take it back.
        /// </summary>
        public bool CanResumePlayerTurn => State == MatchState.WaitingForOtherPlayerTurn && LocalPlayer.TurnEnded && !Opponent.TurnEnded;

        /// <summary>
        /// Checks and returns if a character can stop on a given node.
        /// </summary>
        /// <param name="onlyVisible">If true, opponents that the player can't see right now are ignored.</param>
        public bool CanCharacterMoveOn(CtfCharacter sourceCharacter, BlockmapNode target, bool onlyVisible = false)
        {
            // Can't be on same node as any other friendly character
            foreach (CtfCharacter otherCharacter in sourceCharacter.Owner.Characters)
            {
                if (otherCharacter == sourceCharacter) continue;
                if (IsCharacterOnOrMovingTowards(otherCharacter, target)) return false;
            }

            // Additionally, can't be on same node as opponent character in neutral zone, except to tag them
            if (NeutralZone.ContainsNode(target))
            {
                foreach (CtfCharacter otherCharacter in sourceCharacter.Opponent.Characters)
                {
                    if (onlyVisible && !otherCharacter.IsVisibleBy(sourceCharacter.Actor)) continue;
                    if (otherCharacter.CanBeTaggedOn(target)) continue;
                    if (IsCharacterOnOrMovingTowards(otherCharacter, target)) return false;
                }
            }

            return true;
        }

        private bool IsCharacterOnOrMovingTowards(CtfCharacter character, BlockmapNode node)
        {
            if (character.OriginNode == node) return true;
            if (character.IsInAction && character.CurrentAction.TargetNode == node) return true;
            return false;
        }

        #endregion

        #region Network

        /// <summary>
        /// All actions that players take in a multiplayer game need to be sent to this function.
        /// <br/>They only get performed once they come back from the server, at the same tick for everyone.
        /// </summary>
        private void PerformMultiplayerAction(CharacterAction action)
        {
            if (State != MatchState.PlayerTurn) return;
            NetworkClient.Instance.SendMessage(action.GetNetworkAction());
        }

        /// <summary>
        /// Gets called by the NetworkClient when a message about this match arrives.
        /// <br/>Everything that belongs to a tick must not be handled here, but in HandleNetworkMessage.
        /// </summary>
        public void OnNetworkMessageReceived(NetworkMessage message)
        {
            switch (message.MessageType)
            {
                case "StartMatch":
                    StartGame();
                    break;

                case "MatchClock":
                    ServerTick = message.Tick;
                    break;

                case "ClientLeftMatch":
                    OnOpponentLeft();
                    break;

                default:
                    QueuedNetworkMessages.Enqueue(message);
                    break;
            }
        }

        /// <summary>
        /// Gets called at the tick of the message, which is the same for all clients.
        /// </summary>
        private void HandleNetworkMessage(NetworkMessage message)
        {
            switch (message.MessageType)
            {
                case "CharacterAction":
                    PerformActionFromNetwork((NetworkMessage_CharacterAction)message);
                    break;

                case "StopCharacter":
                    StopCharacter(GetCharacterById(((NetworkMessage_StopCharacter)message).CharacterId));
                    break;

                case "TurnEnded":
                    SetTurnEnded((NetworkMessage_TurnEnded)message);
                    break;

                case "MatchSummary":
                    DesyncChecker.OnSummaryReceived((NetworkMessage_MatchSummary)message);
                    break;

                default:
                    throw new System.Exception($"NetworkMessage type '{message.MessageType}' not handled.");
            }
        }

        /// <summary>
        /// A player ended their turn (or phase) or took it back, which is too late once both have ended it.
        /// </summary>
        private void SetTurnEnded(NetworkMessage_TurnEnded message)
        {
            if (message.Turn != Turn || message.Phase != CurrentPhase) return;
            if (State != MatchState.PlayerTurn && State != MatchState.WaitingForOtherPlayerTurn) return;

            Player player = GetPlayerByClientId(message.SenderId);
            player.TurnEnded = message.HasEnded;
            if (player == LocalPlayer) State = message.HasEnded ? MatchState.WaitingForOtherPlayerTurn : MatchState.PlayerTurn;
            foreach (CtfCharacter c in player.Characters) c.UpdatePossibleActions();

            // Update UI
            if (!message.HasEnded && !UI.IsShowingTimedCenterNotification) UI.HideCenterNotification();
            if (player == LocalPlayer && SelectedCharacter != null) RefreshSelectedCharacter();
        }

        /// <summary>
        /// Performs the action if it's still possible, because something else can have happened first.
        /// </summary>
        private void PerformActionFromNetwork(NetworkMessage_CharacterAction message)
        {
            CtfCharacter character = GetCharacterById(message.CharacterId);
            if (!character.IsOurTurn) return;

            CharacterAction action = message.CreateAction(character);
            if (action != null && action.CanPerformNow()) action.Perform();
            else if (character == SelectedCharacter) RefreshSelectedCharacter();
        }

        public void OnOpponentLeft()
        {
            HasOpponentLeft = true;
        }

        public void OnDesync()
        {
            AddNotification(NotificationDefOf.Desync, new List<Vector3>()); // Happened nowhere on the map
        }

        #endregion
    }

    public enum CtfMatchType
    {
        Singleplayer,
        Multiplayer
    }
}
