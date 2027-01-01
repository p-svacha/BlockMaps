using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    public class AIPlayer : Player
    {
        public bool TurnFinished { get; private set; }

        // AI Behaviour
        private const float DEFEND_PERIMETER_RADIUS = 60; // Transition cost
        private const int BORDER_WIDTH = 10; // Tiles
        private const float FRONT_WIDTH = 15; // Tiles to both sides of the flag
        private const float FLAG_ZONE_RING_WIDTH = 4; // Tiles
        private const float FLAG_ZONE_GUARD_DISTANCE = 10; // Tiles from the edge of the zone

        private const int MIN_DEFENDERS = 2;

        private List<CtfCharacter> ShuffledCharacters;
        private int CurrentCharacterIndex; // Resets each turn - each character performs all actions before the next one starts (except for direct tags, which always go first)
        private CharacterAction CurrentAction; // Actions are performed one after the other

        private Dictionary<AICharacterRole, int> RoleProbabilities = new Dictionary<AICharacterRole, int>()
        {
            { AICharacterRole.Attacker, 6 },
            { AICharacterRole.Defender, 2 },
        };
        private Dictionary<CtfCharacter, AICharacter> AICharacters = new Dictionary<CtfCharacter, AICharacter>();

        /// <summary>
        /// Used to track if the last positions of opponents that were marked to be searched for in case they disappeared in our territory.
        /// </summary>
        private Dictionary<CtfCharacter, BlockmapNode> LastPositionsToBeChecked = new Dictionary<CtfCharacter, BlockmapNode>();
        /// <summary>
        /// Stores for each opponent character, if and what position we should check where to character has been last seen.
        /// <br/>If we don't need to check the last position of the character (because we don't know it, or we see them, or we already checked), it is null.
        /// </summary>
        public Dictionary<CtfCharacter, BlockmapNode> OpponentPositionsToCheckForDefense = new Dictionary<CtfCharacter, BlockmapNode>();

        /// <summary>
        /// All opponents that disappeared since our last turn at a position where they could be tagged.
        /// </summary>
        private HashSet<CtfCharacter> JustLostOpponents = new HashSet<CtfCharacter>();

        /// <summary>
        /// The ways of opponents that were guessed this turn, so that they are only calculated once for the whole team.
        /// </summary>
        private Dictionary<(CtfCharacter, BlockmapNode, bool), NavigationPath> GuessedPaths = new Dictionary<(CtfCharacter, BlockmapNode, bool), NavigationPath>();

        /// <summary>
        /// Where the own flag is, or was before someone took it.
        /// </summary>
        public BlockmapNode OwnFlagNode { get; private set; }

        /// <summary>
        /// The nodes that defenders patrol: around the own flag, or along the border of the own territory while an opponent has it.
        /// </summary>
        public List<BlockmapNode> DefendPerimeterNodes { get; private set; }

        /// <summary>
        /// The most important part of the nodes to patrol: between the own flag and neutral, and right around the flag zone.
        /// </summary>
        public List<BlockmapNode> FrontNodes { get; private set; }

        /// <summary>
        /// The part of the front on land close to the flag zone, where we wait while an opponent is inside the zone.
        /// </summary>
        public List<BlockmapNode> FlagZoneGuardNodes { get; private set; }

        /// <summary>
        /// All nodes of the own territory that are close to neutral.
        /// </summary>
        public List<BlockmapNode> OwnBorderNodes { get; private set; }

        /// <summary>
        /// All neutral nodes that are close to the opponent territory.
        /// </summary>
        public List<BlockmapNode> OpponentBorderNodes;

        // Camera follow
        private CharacterAction CurrentFollowedAction; // which action is currently being followed with the camera
        private Queue<CharacterAction> ActionsToFollow = new Queue<CharacterAction>(); // queue containing all character actions that are visible to local player and awaiting to be followed by camera, one after the other


        public AIPlayer(ClientInfo info) : base(info) { }

        public override bool IsOurTurn => base.IsOurTurn || Match.State == MatchState.NpcTurn;

        #region Game Loop

        public override void OnMatchReady(CtfMatch game)
        {
            base.OnMatchReady(game);

            // Assign a weighted-random role to all characters
            for (int i = 0; i < Characters.Count; i++)
            {
                AICharacterRole randomRole = HelperFunctions.GetWeightedRandomElement(RoleProbabilities);
                AICharacters.Add(Characters[i], new AICharacter(this, Characters[i], randomRole));
            }

            foreach (CtfCharacter opp in OpponentCharacters)
            {
                LastPositionsToBeChecked.Add(opp, null);
                OpponentPositionsToCheckForDefense.Add(opp, null);
            }

            // Calculate some important things once that will be used for the whole game
            OpponentBorderNodes = GetBorderNodes(Match.NeutralZone, Opponent.Territory);
            OwnBorderNodes = GetBorderNodes(Territory, Match.NeutralZone);
            UpdateDefendPerimeter();
        }

        /// <summary>
        /// Returns all nodes in a zone that are close to another zone.
        /// </summary>
        private List<BlockmapNode> GetBorderNodes(Zone zone, Zone otherZone)
        {
            return zone.Nodes.Where(n => HelperFunctions.GetSides().Any(d => otherZone.WorldCoordinates.Contains(n.WorldCoordinates + HelperFunctions.GetDirectionVectorInt(d, BORDER_WIDTH)))).ToList();
        }

        private void UpdateDefendPerimeter()
        {
            if (Opponent.Characters.Any(c => c.IsCarryingOpponentFlag))
            {
                DefendPerimeterNodes = OwnBorderNodes;
                FrontNodes = OwnBorderNodes;
            }
            else if (Flag.IsInWorld && (Flag.OriginNode != OwnFlagNode || DefendPerimeterNodes == OwnBorderNodes))
            {
                OwnFlagNode = Flag.OriginNode;
                DefendPerimeterNodes = OwnFlagNode.GetNodesInRange(DEFEND_PERIMETER_RADIUS).Where(n => (FlagZone == null || !FlagZone.ContainsNode(n)) && Territory.ContainsNode(n)).ToList();
                FrontNodes = DefendPerimeterNodes.Where(n => IsInFront(n)).ToList();
                FlagZoneGuardNodes = FrontNodes.Where(n => n is not WaterNode && GetDistanceToFlagZone(n) <= FLAG_ZONE_GUARD_DISTANCE).ToList();
            }
        }

        private bool IsInFront(BlockmapNode node)
        {
            if (GetDistanceToFlagZone(node) <= FLAG_ZONE_RING_WIDTH) return true;

            Vector2Int fromFlag = node.WorldCoordinates - OwnFlagNode.WorldCoordinates;
            bool isTowardsNeutral = IsInWest ? fromFlag.x >= 0 : fromFlag.x <= 0;
            return isTowardsNeutral && Mathf.Abs(fromFlag.y) <= FRONT_WIDTH;
        }

        private float GetDistanceToFlagZone(BlockmapNode node) => Vector2Int.Distance(node.WorldCoordinates, OwnFlagNode.WorldCoordinates) - CtfMapGenerator.FLAG_ZONE_RADIUS;

        public void StartTurn()
        {
            // Reset
            TurnFinished = false;
            CurrentCharacterIndex = -1;
            CurrentAction = null;
            ActionsToFollow.Clear();
            CurrentFollowedAction = null;
            JustLostOpponents.Clear();
            GuessedPaths.Clear();
            ShuffledCharacters = Characters.GetShuffledList();

            UpdateDefendPerimeter();
            foreach (AICharacter c in AICharacters.Values) c.OnPlayerStartsTurn();
            MakeSureThereAreEnoughDefenders();

            // See if we should check any last known position of an opponent
            foreach(CtfCharacter opponentCharacter in OpponentCharacters)
            {
                // Last known node of an opponent is somewhere they can be tagged, but we don't see them anymore => flag them that we should search them
                LastSeenInfo lastSeenInfo = opponentCharacter.GetLastSeenInfo(Actor);

                if (lastSeenInfo != null)
                {
                    if (lastSeenInfo.OriginNode != LastPositionsToBeChecked[opponentCharacter] &&
                        lastSeenInfo.OriginNode != null &&
                        !opponentCharacter.IsVisibleBy(Actor) &&
                        opponentCharacter.CanBeTaggedOn(lastSeenInfo.OriginNode))
                    {
                        Debug.Log($"[AI] Marking {opponentCharacter.LabelCap}'s last position ({lastSeenInfo.OriginNode}) to be checked for search.");
                        JustLostOpponents.Add(opponentCharacter);
                        LastPositionsToBeChecked[opponentCharacter] = lastSeenInfo.OriginNode;
                        OpponentPositionsToCheckForDefense[opponentCharacter] = lastSeenInfo.OriginNode;
                    }
                }

                // Last known position of an opponent character is flagged that we should check but now they're visible again => stop searching
                if(OpponentPositionsToCheckForDefense[opponentCharacter] != null && opponentCharacter.IsVisibleBy(Actor))
                {
                    UnmarkOpponentCharactersLastPositionToBeChecked(opponentCharacter);
                }
            }
        }

        /// <summary>
        /// Gets called every frame during the AI's turn.
        /// </summary>
        public void TickTurn()
        {
            UpdateCharacterActions();
            UpdateCameraFollow();
        }

        private void UpdateCharacterActions()
        {
            // Get a new action if the current one is null or done.
            // Characters are iterated through one by one
            if (CurrentAction == null || CurrentAction.IsDone)
            {
                // If any character can tag an opponent directly, always do that first, no matter whose turn it is
                AICharacter tagger = GetCharacterThatCanTag();
                if (tagger != null)
                {
                    PerformAction(tagger.GetNextAction());
                    return;
                }

                CharacterAction nextAction = CurrentCharacterIndex > -1 ? AICharacters[ShuffledCharacters[CurrentCharacterIndex]].GetNextAction() : null;

                if (nextAction == null) // Character is done for this turn => go to next character
                {
                    CurrentCharacterIndex++;

                    if (CurrentCharacterIndex == ShuffledCharacters.Count) TurnFinished = true; // If it was last character turn is done
                    else nextAction = AICharacters[ShuffledCharacters[CurrentCharacterIndex]].GetNextAction();
                }

                // Start performing next action immediately
                if (nextAction != null) PerformAction(nextAction);
            }
        }
        private void PerformAction(CharacterAction action)
        {
            if (!action.CanPerformNow()) throw new System.Exception($"The action chosen for {action.Character.LabelCap} can't be performed: {action.GetUnavailableReason()}. {AICharacters[action.Character].DevModeText}");

            CurrentAction = action;
            action.Perform();
            action.Character.SetFastForward(true); // Speed up enemy characters so player doesn't have to wait for long
        }
        private void UpdateCameraFollow()
        {
            // Check if we should queue-follow an action
            foreach (CtfCharacter character in Characters.Where(c => c.IsInAction))
            {
                CharacterAction action = character.CurrentAction;
                if (action == CurrentFollowedAction) continue;

                // Character is newly visible
                if (action.Character.IsVisible && !ActionsToFollow.Contains(action))
                {
                    action.PauseAction();
                    ActionsToFollow.Enqueue(action);
                }
            }

            // Update the currently followed action
            if (CurrentFollowedAction != null)
            {
                // Wait for camera
                if (World.Camera.FollowedEntity == CurrentFollowedAction.Character)
                {
                    // Unpause action if camera arrived at character
                    if (CurrentFollowedAction.IsPaused)
                    {
                        CurrentFollowedAction.Character.SetFastForward(false);
                        CurrentFollowedAction.UnpauseAction();
                    }

                    // Stop following if character moves out of vision or if action is done
                    else if (CurrentFollowedAction.IsDone || !CurrentFollowedAction.Character.IsVisible)
                    {
                        World.Camera.Unfollow();
                        CurrentFollowedAction.Character.SetFastForward(true); // Speed up enemy characters so player doesn't have to wait for long
                        CurrentFollowedAction = null;
                    }
                }
            }
            else if (ActionsToFollow.Count > 0) // Get next action to follow
            {
                CurrentFollowedAction = ActionsToFollow.Dequeue();

                // If character went out of vision while waiting in queue, just unpause and go next
                if (!CurrentFollowedAction.Character.IsVisible)
                {
                    if (CurrentFollowedAction.IsPaused) CurrentFollowedAction.UnpauseAction(); // Abilities can already be done
                    CurrentFollowedAction = null;
                }

                // Else Pan to character
                else World.CameraPanToFocusEntity(CurrentFollowedAction.Character, duration: 1f, followAfterPan: true, unbreakableFollow: true);
            }
        }

        public override void OnCharacterGotSentToJail(CtfCharacter c)
        {
            AICharacters[c].OnSentToJail();
        }

        public override void OnCharacterGotReleasedFromJail(CtfCharacter c)
        {
            base.OnCharacterGotReleasedFromJail(c);
            AICharacters[c].OnReleasedFromJail();
        }

        #endregion

        #region Logic

        /// <summary>
        /// If there are not enough defenders outside of jail, the attackers closest to the own flag become some.
        /// </summary>
        private void MakeSureThereAreEnoughDefenders()
        {
            List<AICharacter> freeCharacters = AICharacters.Values.Where(c => c.Character.IsInWorld).ToList();
            int numMissing = MIN_DEFENDERS - freeCharacters.Count(c => c.Role == AICharacterRole.Defender);
            if (numMissing <= 0) return;

            List<AICharacter> closestAttackers = freeCharacters.Where(c => c.Role == AICharacterRole.Attacker).OrderBy(c => Vector2Int.Distance(c.Character.OriginNode.WorldCoordinates, OwnFlagNode.WorldCoordinates)).Take(numMissing).ToList();
            foreach (AICharacter c in closestAttackers) c.SetRole(AICharacterRole.Defender, "because there are not enough defenders");
        }

        public void UnmarkOpponentCharactersLastPositionToBeChecked(CtfCharacter c)
        {
            Debug.Log($"[AI] Marking {c.LabelCap}'s last position to be no longer checked for search.");
            OpponentPositionsToCheckForDefense[c] = null;
        }

        /// <summary>
        /// Returns the character that can tag an opponent right now with the cheapest move, or null if no one can. The opponent with our flag always goes first.
        /// </summary>
        private AICharacter GetCharacterThatCanTag()
        {
            AICharacter cheapestTagger = null;
            float cheapestCost = float.MaxValue;

            foreach (CtfCharacter c in ShuffledCharacters)
            {
                if (c.IsCarryingOpponentFlag || AICharacters[c].GetCaptureFlagMove() != null) continue; // The flag is more important, so don't waste the action points of that character

                Action_Movement tagMove = AICharacters[c].GetTagMove(out CtfCharacter target);
                if (tagMove == null) continue;

                float cost = target.IsCarryingOpponentFlag ? 0f : tagMove.Cost;
                if (cost < cheapestCost)
                {
                    cheapestTagger = AICharacters[c];
                    cheapestCost = cost;
                }
            }

            return cheapestTagger;
        }

        /// <summary>
        /// Returns the node where an opponent can be tagged right now or where they disappeared since our last turn, or null if we don't know any.
        /// </summary>
        public BlockmapNode GetPositionToDefend(CtfCharacter opponent)
        {
            if (!opponent.IsInWorld) return null;
            if (opponent.IsVisibleByOpponent) return opponent.CanBeTagged ? opponent.OriginNode : null;
            return JustLostOpponents.Contains(opponent) ? LastPositionsToBeChecked[opponent] : null;
        }

        /// <summary>
        /// Guesses the way of an opponent with what we know: home if they have our flag, are already at it or if we expect it, else to our flag. Returns null if there is no way.
        /// </summary>
        public NavigationPath GuessPath(CtfCharacter opponent, BlockmapNode from, bool goesHome)
        {
            goesHome = goesHome || opponent.IsCarryingOpponentFlag || (FlagZone != null && FlagZone.ContainsNode(from));

            if (!GuessedPaths.TryGetValue((opponent, from, goesHome), out NavigationPath path))
            {
                path = goesHome ? GetPathHome(opponent, from) : Pathfinder.GetPath(opponent, from, OwnFlagNode, knownBy: Actor);
                GuessedPaths.Add((opponent, from, goesHome), path);
            }
            return path;
        }

        /// <summary>
        /// Returns the fastest path of an opponent to their territory, or null if there is none.
        /// </summary>
        private NavigationPath GetPathHome(CtfCharacter opponent, BlockmapNode from)
        {
            const int NODES_PER_STEP = 200;

            PathSearch search = new PathSearch(from, opponent, knownBy: Actor);
            int numChecked = 0;
            while (true)
            {
                search.Continue(maxNodes: NODES_PER_STEP);
                if (search.FoundNodes.Count == numChecked) return null; // Nothing left to search

                for (; numChecked < search.FoundNodes.Count; numChecked++)
                {
                    if (Opponent.Territory.ContainsNode(search.FoundNodes[numChecked])) return search.GetPath(search.FoundNodes[numChecked]);
                }
            }
        }

        public List<CtfCharacter> OpponentCharacters => Opponent.Characters;
        public List<CtfCharacter> VisibleOpponentCharacters => Opponent.Characters.Where(c => c.IsVisibleByOpponent).ToList();

        /// <summary>
        /// Returns all other characters that are on the map.
        /// </summary>
        public List<AICharacter> GetTeammates(AICharacter c) => AICharacters.Values.Where(t => t != c && t.Character.IsInWorld).ToList();

        public string GetDevModeLabel(CtfCharacter c)
        {
            return $"{c.LabelCap}: {AICharacters[c].DevModeText}";
        }
        public string GetDecisionText(CtfCharacter c) => AICharacters[c].GetDecisionText();

        #endregion
    }
}
