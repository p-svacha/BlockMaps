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
        public List<Modifier> Modifiers { get; private set; } = new();
        public int JailTime => IsInJail ? GetModifier(ModifierDefOf.Jailed).TurnsLeft : 0;
        public bool IsInJail => HasModifier(ModifierDefOf.Jailed);
        public bool IsInvisible { get; private set; } // Not calculated from the modifiers each time because vision checks it very often
        public Dictionary<BlockmapNode, Action_Movement> PossibleMoves { get; private set; }
        public List<Action_UseAbility> ShownAbilities { get; private set; } // Abilities that have a button right now, also the ones that are not available
        public CharacterAction CurrentAction { get; private set; }

        // Movement speed (only affects how fast it looks, not the cost)
        private const float MOVEMENT_SPEED = 2f;
        private const float FAST_FORWARD_MOVEMENT_SPEED = 25f;
        private bool IsFastForwarded;

        // How transparent invisible characters are for their owner
        private const float INVISIBLE_TRANSPARENCY = 0.5f;

        // Item
        public CtfItem HeldItem => Inventory.Count == 0 ? null : (CtfItem)Inventory[0];
        public List<CtfItem> ItemsOnNode => OriginNode.Entities.OfType<CtfItem>().ToList();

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
            CountDownModifiers();

            // Base action point and stamina regeneration
            ActionPoints = CanAct ? MaxActionPoints : 0;
            Stamina += StaminaRegeneration;
            if (Stamina > MaxStamina) Stamina = MaxStamina;

            RefreshLabelText();
            UpdatePossibleActions();
        }

        public void SetCurrentAction(CharacterAction action)
        {
            CurrentAction = action;
        }

        #endregion

        #region Actions

        public void UpdatePossibleActions()
        {
            PossibleMoves = GetPossibleMoves();
            ShownAbilities = GetShownAbilities();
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

        #region Modifiers

        /// <summary>
        /// Adds a modifier to this character for the given amount of turns, or until it gets removed with Modifier.NO_LIMIT.
        /// <br/>If the character already has it, only its duration gets restarted.
        /// </summary>
        public void AddModifier(ModifierDef def, int turns)
        {
            float previousVisionRange = VisionRange;

            if (HasModifier(def)) GetModifier(def).SetTurnsLeft(turns);
            else Modifiers.Add(new Modifier(def, turns));

            OnModifiersChanged(previousVisionRange);
        }

        public void RemoveModifier(ModifierDef def)
        {
            float previousVisionRange = VisionRange;

            Modifiers.Remove(GetModifier(def));

            OnModifiersChanged(previousVisionRange);
        }

        /// <summary>
        /// Reduces the remaining turns of all modifiers by 1 and removes the ones that have ended.
        /// </summary>
        private void CountDownModifiers()
        {
            if (Modifiers.Count == 0) return;

            float previousVisionRange = VisionRange;

            bool wasInJail = IsInJail;
            Modifiers = Modifiers.Where(m => !m.CountDown()).ToList();
            if (wasInJail && !IsInJail) Owner.OnCharacterGotReleasedFromJail(this);

            OnModifiersChanged(previousVisionRange);
        }

        /// <summary>
        /// Updates everything that depends on modifiers.
        /// </summary>
        private void OnModifiersChanged(float previousVisionRange)
        {
            // Vision
            if (VisionRange != previousVisionRange) UpdateVision();

            // Invisibility
            bool isInvisible = Modifiers.Any(m => m.Def.MakesInvisible);
            if (isInvisible != IsInvisible)
            {
                IsInvisible = isInvisible;
                OnHiddenChanged();
            }

            // Actions and UI
            UpdatePossibleActions();
            RefreshLabelText();
            Match.UI.CharacterInfo.OnModifiersChanged(this);
        }

        #endregion

        #region Visibility

        protected override bool IsHiddenFrom(Actor actor) => IsInvisible && actor == Opponent.Actor;

        public override void SetVisibility(Actor player)
        {
            base.SetVisibility(player);

            // Show to the owner that this character is invisible
            if (IsInvisible && IsVisibleBy(player))
            {
                foreach (Material m in MeshRenderer.materials) m.SetFloat("_Transparency", INVISIBLE_TRANSPARENCY);
            }
        }

        #endregion

        #region Item

        protected override void OnEntityAddedToInventory(Entity entity)
        {
            if (Match == null) return; // Items have no effect outside of a match (in the editor)
            ((CtfItem)entity).OnPickedUp(this);
        }

        protected override void OnEntityRemovedFromInventory(Entity entity)
        {
            if (Match == null) return;
            ((CtfItem)entity).OnDropped(this);
        }

        /// <summary>
        /// Puts the held item on the node this character is on.
        /// </summary>
        public void DropHeldItem()
        {
            CtfItem item = HeldItem;
            World.DropFromInventory(item, OriginNode, updateWorld: false);
            World.UpdateVisionOfNearbyEntitiesDelayed(OriginNode.MeshCenterWorldPosition, callback: item.UpdateVisibility);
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

        // Modifiers
        public bool HasModifier(ModifierDef def) => Modifiers.Any(m => m.Def == def);
        public Modifier GetModifier(ModifierDef def) => Modifiers.First(m => m.Def == def);
        public bool CanAct => !Modifiers.Any(m => m.Def.PreventsActing);

        // Skills
        public int GetBaseSkillLevel(SkillDef def) => CtfComp.GetBaseSkillLevel(def);
        /// <summary>
        /// Returns the level (0-3) of a skill including all modifiers.
        /// </summary>
        public int GetSkillLevel(SkillDef def)
        {
            int level = GetBaseSkillLevel(def);
            foreach (Modifier modifier in Modifiers) level += modifier.Def.GetSkillChange(def); // No LINQ because pathfinding calls this very often
            return Mathf.Clamp(level, 0, SkillDef.MAX_LEVEL);
        }

        // Attributes from general skills
        public override bool CanMove => GetSkillLevel(SkillDefOf.Speed) > 0;
        public override float MovementSpeed => IsFastForwarded ? FAST_FORWARD_MOVEMENT_SPEED : MOVEMENT_SPEED;
        public override float WalkingAptitude => SkillValues.WALKING_APTITUDE[GetSkillLevel(SkillDefOf.Speed)];
        public float StaminaRegeneration => SkillValues.STAMINA_REGENERATION[GetSkillLevel(SkillDefOf.Stamina)];
        public override float VisionRange => SkillValues.VISION_RANGE[GetSkillLevel(SkillDefOf.Vision)];
        public bool CanHoldItems => GetSkillLevel(SkillDefOf.Interaction) >= SkillValues.INTERACTION_HOLD_ITEMS;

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
            return new EntityInfoEntry(def.LabelCap, GetSkillLevel(def).ToString(), GetSkillDetailsText(def));
        }

        /// <summary>
        /// Returns a text explaining a skill, its current level and all modifiers changing it.
        /// </summary>
        public string GetSkillDetailsText(SkillDef def)
        {
            string text = def.GetDetailsText(GetSkillLevel(def));

            List<Modifier> skillModifiers = Modifiers.Where(m => m.Def.GetSkillChange(def) != 0).ToList();
            if (skillModifiers.Count > 0) text += "\n";
            foreach (Modifier modifier in skillModifiers) text += $"\n{UiColors.Highlight(modifier.Def.GetSkillChange(def).ToString("+0;-0"))} from {modifier.Def.Label}";

            return text;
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
        /// Returns all abilities that are shown for this character right now, including the ones that are not available.
        /// </summary>
        private List<Action_UseAbility> GetShownAbilities()
        {
            bool isOurTurn = (Match.State == MatchState.PlayerTurn || (Owner is AIPlayer && Match.State == MatchState.NpcTurn));
            if (!isOurTurn || !CanAct) return new List<Action_UseAbility>();

            List<Action_UseAbility> abilities = new List<Action_UseAbility>();
            foreach (AbilityDef def in DefDatabase<AbilityDef>.AllDefs)
            {
                foreach (Entity target in def.Ability.GetTargets(this)) abilities.Add(new Action_UseAbility(this, def, target));
            }
            return abilities;
        }

        /// <summary>
        /// Returns the action to use an ability that doesn't need a target.
        /// </summary>
        public Action_UseAbility GetAbility(AbilityDef def) => ShownAbilities.First(a => a.Def == def);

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
