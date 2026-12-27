using BlockmapFramework;
using CaptureTheFlag.AI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    public class CtfCharacter : MovingEntity
    {
        public CtfMatch Match;
        public Player Owner { get; private set; }
        public Player Opponent { get; private set; }

        // Components
        public Comp_CtfCharacter CtfComp { get; private set; }

        // Current stats
        public float ActionPoints { get; private set; }
        public float Stamina { get; private set; }
        public float StaminaRatio => Stamina / MaxStamina;
        public int JailTime { get; private set; }
        public bool IsInJail => JailTime > 0;
        public Dictionary<BlockmapNode, Action_Movement> PossibleMoves { get; private set; }
        public List<SpecialCharacterAction> PossibleSpecialActions { get; private set; } // Actions that can be performed via button
        public CharacterAction CurrentAction { get; private set; }

        // Movement speed (only affects how fast it looks, not the cost)
        private const float MOVEMENT_SPEED = 2f;
        private const float FAST_FORWARD_MOVEMENT_SPEED = 25f;
        private bool IsFastForwarded;

        // Item
        public CtfItem HeldItem => Inventory.Count == 0 ? null : (CtfItem)Inventory[0];

        // UI
        public UI_CharacterLabel UI_Label;

        #region Init

        protected override void OnCompInitialized(EntityComp comp)
        {
            base.OnCompInitialized(comp);

            if (comp is Comp_CtfCharacter ctf) CtfComp = ctf;
        }

        #endregion

        #region Game Loop

        public void OnMatchReady(CtfMatch match, Player player, Player opponent)
        {
            Match = match;
            ActionPoints = MaxActionPoints;
            Stamina = MaxStamina;
            Owner = player;
            Opponent = opponent;

            // Create label
            UI_Label = GameObject.Instantiate(match.UI.CharacterLabelPrefab, match.UI.CharacterLabelsContainer.transform);
            UI_Label.Init(this);
        }

        public void OnStartTurn()
        {
            // Base action point and stamina regeneration
            ActionPoints = MaxActionPoints;
            Stamina += StaminaRegeneration;
            if (Stamina > MaxStamina) Stamina = MaxStamina;

            // No movement if in jail
            if(IsInJail)
            {
                JailTime--;
                if (JailTime == 0) Owner.OnCharacterGotReleasedFromJail(this);
            }
            if (IsInJail) ActionPoints = 0;

            RefreshLabelText();
            UpdatePossibleActions();
        }

        public void SetCurrentAction(CharacterAction action)
        {
            CurrentAction = action;
        }

        #endregion

        #region Actions

        public void SetJailTime(int turns)
        {
            JailTime = turns;
            RefreshLabelText();
        }

        public void UpdatePossibleActions()
        {
            PossibleMoves = GetPossibleMoves();
            PossibleSpecialActions = GetSpecialActions();
        }

        public void ReduceActionAndStamina(float amount)
        {
            ActionPoints -= amount;
            Stamina -= amount;
        }

        /// <summary>
        /// Lets this character move very fast, so that the player doesn't have to wait for characters they can't see.
        /// </summary>
        public void SetFastForward(bool value)
        {
            IsFastForwarded = value;
        }

        public void AddStamina(float amount)
        {
            Stamina = Mathf.Clamp(Stamina + amount, 0f, MaxStamina);
        }

        public void SetActionPointsToZero()
        {
            ActionPoints = 0;
        }

        public void RefreshLabelText()
        {
            UI_Label.SetLabelText(GetLabelText());
        }

        #endregion

        #region Item

        protected override void OnEntityAddedToInventory(Entity entity)
        {
            if (Match != null) Match.UI.CharacterInfo.RefreshItemDisplay();
        }

        #endregion

        #region Getters

        public Vector2Int WorldCoordinates => OriginNode.WorldCoordinates;
        public bool IsInAction => CurrentAction != null;
        public BlockmapNode Node => OriginNode;
        public bool IsVisibleByOpponent => IsVisibleBy(Owner.Opponent.Actor);
        public bool IsInOwnTerritory => Owner.Territory.ContainsNode(OriginNode);
        public bool IsInNeutralTerritory => Match.NeutralZone.ContainsNode(OriginNode);
        public bool IsInOpponentTerritory => Owner.Opponent.Territory.ContainsNode(OriginNode);

        // General
        public Sprite Avatar => CtfComp.Avatar;
        public float MaxActionPoints => CtfComp.MaxActionPoints;

        public float MaxStamina => CtfComp.MaxStamina;
        public int GetSkillLevel(SkillDef def) => CtfComp.GetBaseSkillLevel(def);

        // Attributes from general skills
        public override bool CanMove => GetSkillLevel(SkillDefOf.Speed) > 0;
        public override float MovementSpeed => IsFastForwarded ? FAST_FORWARD_MOVEMENT_SPEED : MOVEMENT_SPEED;
        public override float WalkingAptitude => SkillValues.WALKING_APTITUDE[GetSkillLevel(SkillDefOf.Speed)];
        public float StaminaRegeneration => SkillValues.STAMINA_REGENERATION[GetSkillLevel(SkillDefOf.Stamina)];
        public override float VisionRange => SkillValues.VISION_RANGE[GetSkillLevel(SkillDefOf.Vision)];
        public bool CanHoldItems => GetSkillLevel(SkillDefOf.Interaction) >= SkillValues.INTERACTION_HOLD_ITEMS;
        public bool CanUseItems => GetSkillLevel(SkillDefOf.Interaction) >= SkillValues.INTERACTION_USE_ITEMS;
        public bool CanUseDoors => GetSkillLevel(SkillDefOf.Interaction) >= SkillValues.INTERACTION_USE_DOORS;

        // Attributes from movement skills
        public override ClimbingCategory ClimbingSkill => SkillValues.CLIMBING_CATEGORY[GetSkillLevel(SkillDefOf.Climbing)];
        public override float ClimbingAptitude => SkillValues.CLIMBING_APTITUDE[GetSkillLevel(SkillDefOf.Climbing)];
        public override bool CanSwim => GetSkillLevel(SkillDefOf.Swimming) > 0;
        public override float SwimmingAptitude => SkillValues.SWIMMING_APTITUDE[GetSkillLevel(SkillDefOf.Swimming)];
        public override int MaxHopUpDistance => SkillValues.HOP_UP_DISTANCE[GetSkillLevel(SkillDefOf.Vaulting)];
        public override int MaxHopDownDistance => SkillValues.HOP_DOWN_DISTANCE[GetSkillLevel(SkillDefOf.Vaulting)];
        public override float HoppingAptitude => SkillValues.HOPPING_APTITUDE[GetSkillLevel(SkillDefOf.Vaulting)];
        public override int MaxSlope => SkillValues.MAX_SLOPE[GetSkillLevel(SkillDefOf.Hiking)];
        public override int MaxStairSlope => SkillValues.MAX_STAIR_SLOPE[GetSkillLevel(SkillDefOf.Hiking)];

        /// <summary>
        /// Returns a skill of this character in the form that is displayed in the UI.
        /// </summary>
        public EntityInfoEntry GetSkillInfo(SkillDef def)
        {
            int level = GetSkillLevel(def);
            return new EntityInfoEntry(def.LabelCap, level.ToString(), def.GetDetailsText(level));
        }

        /// <summary>
        /// Returns a list of possible moves that this character can undertake with default movement within this turn with their remaining action points.
        /// </summary>
        private Dictionary<BlockmapNode, Action_Movement> GetPossibleMoves()
        {
            bool isOurTurn = (Match.State == MatchState.PlayerTurn || (Owner is AIPlayer && Match.State == MatchState.NpcTurn));
            if (!isOurTurn) return new Dictionary<BlockmapNode, Action_Movement>();

            Dictionary<BlockmapNode, Action_Movement> movements = new Dictionary<BlockmapNode, Action_Movement>();

            Dictionary<BlockmapNode, float> priorityQueue = new Dictionary<BlockmapNode, float>();
            HashSet<BlockmapNode> visited = new HashSet<BlockmapNode>();
            Dictionary<BlockmapNode, float> nodeCosts = new Dictionary<BlockmapNode, float>();
            Dictionary<BlockmapNode, NavigationPath> nodePaths = new Dictionary<BlockmapNode, NavigationPath>();

            // Start with origin node
            priorityQueue.Add(OriginNode, 0f);
            nodeCosts.Add(OriginNode, 0f);
            nodePaths.Add(OriginNode, new NavigationPath(OriginNode));

            while(priorityQueue.Count > 0)
            {
                BlockmapNode currentNode = priorityQueue.OrderBy(x => x.Value).First().Key;
                priorityQueue.Remove(currentNode);

                if (visited.Contains(currentNode)) continue;
                visited.Add(currentNode);

                foreach(Transition t in currentNode.Transitions)
                {
                    BlockmapNode targetNode = t.To;
                    float transitionCost = t.GetMovementCost(this);
                    float totalCost = nodeCosts[currentNode] + transitionCost;

                    if (totalCost > ActionPoints) continue; // not reachable with current action points
                    if (totalCost > Stamina) continue; // not reachable with current stamina
                    if (!t.CanPass(this)) continue; // transition not passable for this character
                    if (!t.To.IsExploredBy(Actor)) continue; // node not explored

                    // Node has not yet been visited or cost is lower than previously lowest cost => Update
                    if(!nodeCosts.ContainsKey(targetNode) || totalCost < nodeCosts[targetNode])
                    {
                        // Update cost to this node
                        nodeCosts[targetNode] = totalCost;

                        // Update path to this node.
                        NavigationPath path = new NavigationPath(nodePaths[currentNode]);
                        path.AddTransition(t);
                        nodePaths[targetNode] = path;

                        // Add target node to queue to continue search
                        if(!priorityQueue.ContainsKey(targetNode) || priorityQueue[targetNode] > totalCost) 
                            priorityQueue[targetNode] = totalCost;

                        // Check if we can stand on that tile (different check than IsPassable - a node can be passable but not eligible to stand on)
                        if (!CanStandOn(targetNode)) continue;

                        // Add target node to possible moves
                        movements[targetNode] = new Action_Movement(this, nodePaths[targetNode], nodeCosts[targetNode]);
                    }
                }
            }

            return movements;
        }

        /// <summary>
        /// Returns a list of all actions that can be performed via button.
        /// </summary>
        private List<SpecialCharacterAction> GetSpecialActions()
        {
            bool isOurTurn = (Match.State == MatchState.PlayerTurn || (Owner is AIPlayer && Match.State == MatchState.NpcTurn));
            if (!isOurTurn) return new List<SpecialCharacterAction>();

            List<SpecialCharacterAction> actions = new List<SpecialCharacterAction>();

            // Go to jail
            if(!IsInJail) actions.Add(new Action_GoToJail(this));

            // Door interaction
            if (CanUseDoors)
            {
                foreach (Door door in World.GetNearbyEntities(WorldPosition, maxDistance: 2f).Where(e => e is Door && e.IsExploredBy(Actor)))
                {
                    actions.Add(new Action_InteractWithDoor(this, door));
                }
            }
            
            // Ladder transition
            if(ClimbingSkill != ClimbingCategory.None)
            {
                foreach (Ladder ladder in OriginNode.SourceLadders.Values)
                {
                    Transition targetTransition = ladder.GetTransition(from: OriginNode);
                    if (targetTransition != null) actions.Add(new Action_UseLadder(this, targetTransition));
                }

                foreach (Ladder ladder in OriginNode.TargetLadders.Values)
                {
                    Transition targetTransition = ladder.GetTransition(from: OriginNode);
                    if(targetTransition != null) actions.Add(new Action_UseLadder(this, targetTransition));
                }
            }

            return actions;
        }

        /// <summary>
        /// Returns if this character can stand on / stop on the given node. This is independent from IsPassable, a node can be passable but not able to stand on.
        /// </summary>
        public bool CanStandOn(BlockmapNode targetNode)
        {
            if (Owner.FlagZone.ContainsNode(targetNode)) return false; // Can't stand in own flag zone

            return true;
        }

        public string GetLabelText()
        {
            string text = LabelCap;

            if(Match.DevMode && Owner is AIPlayer aiPlayer)
            {
                text = aiPlayer.GetDevModeLabel(this);
            }
            else
            {
                if (IsInJail) text += $" (Jailed for {JailTime} turns)";
            }
            
            return text;
        }

        #endregion
    }
}
