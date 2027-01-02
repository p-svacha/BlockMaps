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
        public TurnPhase Phase { get; private set; } // The phase of the current turn in which this character can act

        // Components
        public Comp_CtfCharacter CtfComp { get; private set; }

        // Current stats
        public float ActionPoints { get; private set; }
        public float Energy { get; private set; }
        public float EnergyRatio => Energy / MaxEnergy;
        public List<Modifier> Modifiers { get; private set; } = new();
        public int JailTime => IsInJail ? GetModifier(ModifierDefOf.Jailed).TurnsLeft : 0;
        public bool IsInJail => HasModifier(ModifierDefOf.Jailed);
        public bool NeedsToRespawn => !IsInWorld && !IsInJail; // Jail time is over, but no tile has been chosen yet
        public PathSearch PathSearch { get; private set; } // All paths from the current node, null when not in the world
        public Dictionary<BlockmapNode, Action_Movement> PossibleMoves { get; private set; }
        public List<Action_UseAbility> ShownAbilities { get; private set; } // Abilities that have a button right now, also the ones that are not available
        public Dictionary<AbilityDef, int> Cooldowns { get; private set; } = new(); // Turns until abilities can be used again, only has the ones that can't be used right now
        public CharacterAction CurrentAction { get; private set; }

        private const int MAX_PREVIEW_TURNS = 99;
        private const int MAX_NODES_TO_MOVE_AWAY = 200; // How many nodes are searched for a free one
        private const float THROW_SPEED = 12f; // Tiles per second
        private const float THROW_ARC_HEIGHT = 0.3f; // Relative to the distance
        private const float MIN_THROW_TIME = 0.35f; // In seconds, so that it can also be seen over short distances

        // Movement speed (only affects how fast it looks, not the cost)
        private const float MOVEMENT_SPEED = 2f;
        private const float FAST_FORWARD_MOVEMENT_SPEED = 25f;
        private const int MAX_HOP_UP_DISTANCE = 2;
        private const int MAX_HOP_DOWN_DISTANCE = 4;
        private const float HOPPING_APTITUDE = 1.5f;
        private bool IsFastForwarded;

        private CharacterAnimation Animation; // Null if there is none at the moment

        // Items
        public CtfItem CarriedItem => GetItem(ItemSlot.Carry);
        public bool IsCarryingOpponentFlag => CarriedItem == Opponent.Flag;
        public bool IsHoldingOwnFlag => CarriedItem == Owner.Flag;
        public List<CtfItem> ItemsOnNode => OriginNode.Entities.OfType<CtfItem>().ToList();
        public List<CtfItem> ItemsToPickUp => ItemsOnNode.Where(i => i != Owner.Flag || Owner.FlagZone == null).ToList(); // Once the own flag has a zone, it stays there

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
            Energy = MaxEnergy;
            Owner = player;
            Opponent = opponent;

            // Create label
            UI_Label = GameObject.Instantiate(match.UI.CharacterLabelPrefab, match.UI.CharacterLabelsContainer.transform);
            UI_Label.Init(this);
        }

        /// <summary>
        /// Gets called after the modifiers of all characters have been counted down.
        /// </summary>
        public void OnStartTurn()
        {
            // Base action point and energy regeneration
            ActionPoints = ActionPointsPerTurn;
            Energy += EnergyRegeneration;
            if (Energy > MaxEnergy) Energy = MaxEnergy;

            CountDownCooldowns();
            RefreshLabelText();
        }

        public void StartCooldown(AbilityDef def)
        {
            if (def.CooldownTurns > 0) Cooldowns[def] = def.CooldownTurns;
        }

        private void CountDownCooldowns()
        {
            foreach (AbilityDef def in Cooldowns.Keys.ToList())
            {
                Cooldowns[def]--;
                if (Cooldowns[def] == 0) Cooldowns.Remove(def);
            }
        }

        /// <summary>
        /// Sets in which phase of this turn this character can act.
        /// </summary>
        public void SetPhase(TurnPhase phase)
        {
            Phase = phase;
        }

        public void SetCurrentAction(CharacterAction action)
        {
            CurrentAction = action;
        }

        #endregion

        #region Actions

        public void UpdatePossibleActions()
        {
            // A single step can never cost more than what is available in a turn
            PathSearch = IsInWorld ? new PathSearch(OriginNode, this, onlyExploredNodes: true, maxTransitionCost: Mathf.Min(MaxActionPoints, MaxEnergy)) : null;

            PossibleMoves = GetPossibleMoves();
            ShownAbilities = GetShownAbilities();
        }

        /// <summary>
        /// The result is rounded to the one decimal that the player sees, so that something can never be too expensive by an amount that isn't shown.
        /// </summary>
        public void ReduceActionAndEnergy(float actionPoints, float energy)
        {
            ActionPoints = RoundToShownValue(ActionPoints - actionPoints);
            Energy = RoundToShownValue(Energy - energy);
        }
        private float RoundToShownValue(float value) => Mathf.Round(value * 10f) / 10f;

        /// <summary>
        /// Lets this character move very fast, so that the player doesn't have to wait for characters they can't see.
        /// </summary>
        public void SetFastForward(bool value)
        {
            IsFastForwarded = value;
        }

        public void AddEnergy(float amount)
        {
            Energy = Mathf.Clamp(Energy + amount, 0f, MaxEnergy);
        }

        public void AddActionPoints(float amount)
        {
            if (!CanAct) return;

            ActionPoints = Mathf.Clamp(ActionPoints + amount, 0f, MaxActionPoints);
        }

        /// <summary>
        /// Lets this character swing a tool towards the given position. onHit gets called when it hits, and onEnd at the end, also if the character gets stopped before.
        /// </summary>
        public void SwingTool(GameObject tool, Vector3 position, System.Action onHit, System.Action onEnd)
        {
            SetRotation(HelperFunctions.GetDirection8FromAngle(Mathf.Atan2(position.x - WorldPosition.x, position.z - WorldPosition.z) * Mathf.Rad2Deg));
            StartAnimation(new ToolSwing(this, tool, onHit, onEnd));
        }

        /// <summary>
        /// Lets an item fly onto this character, who gets its effect when it lands. The item itself must already be gone. onEnd gets called at the end, also if the character gets stopped before.
        /// </summary>
        public void ConsumeItem(EntityDef itemDef, int variantIndex, ItemOrigin origin, System.Action onEnd)
        {
            StartAnimation(new ItemAnimation(this, itemDef, variantIndex, World.Gaia, origin, onLanded: () => TriggerItemEffect(itemDef), onEnd));
        }

        /// <summary>
        /// Gives an item to this character. They hold it immediately, but it is shown flying to them first. onEnd gets called at the end, also if the character gets stopped before. Not needed if it isn't part of an action.
        /// </summary>
        public void TakeItem(CtfItem item, ItemOrigin origin, System.Action onEnd = null)
        {
            StartAnimation(new ItemAnimation(this, item.Def, item.Variant, item.Actor, origin, onLanded: () => { }, onEnd)); // First, so that the item isn't drawn on the character yet
            World.AddToInventory(item, this, updateWorld: false);
        }

        private void TriggerItemEffect(EntityDef itemDef)
        {
            Match.OnItemConsumed(this, itemDef); // First, because the character can become invisible
            itemDef.GetCompProperties<CompProperties_CtfItem>().TriggerUseEffect(this);
        }

        private void StartAnimation(CharacterAnimation animation)
        {
            if (Animation != null) EndAnimation(); // Not all of them are part of an action that prevents doing something else
            Animation = animation;
        }

        /// <summary>
        /// Gets called every tick of the match.
        /// </summary>
        public void TickAnimation()
        {
            if (Animation == null || IsAnimationPaused) return;

            if (IsFastForwarded && !Animation.IsVisibleBy(World.ActiveVisionActor)) Animation.Skip(); // Nobody has to wait for what they don't see
            Animation.Tick();
            if (Animation != null && Animation.IsDone) EndAnimation(); // Its effect can also have stopped it
        }

        private void EndAnimation()
        {
            CharacterAnimation animation = Animation;
            Animation = null;
            UpdateAttachments();
            animation.End();
        }

        /// <summary>
        /// Ends whatever this character is doing right now, because they don't stay where they are.
        /// </summary>
        private void StopCurrentAction()
        {
            if (MovementComp.IsMoving) MovementComp.Stop();
            if (Animation != null) EndAnimation();
        }

        /// <summary>
        /// The immediate effect of the jailed modifier. To send a character to jail, add that modifier instead of calling this.
        /// <br/>Jail is not a place, the character is just not on the map anymore.
        /// </summary>
        public void MoveToJail()
        {
            if (!IsInWorld) return; // Already in jail, only the time starts again

            StopCurrentAction(); // Can get tagged while walking past an opponent

            // Leave all held items behind
            if (IsHoldingOwnFlag) Match.PlaceOwnFlagAutomatically(Owner);
            foreach (CtfItem item in Inventory.ToList()) DropItem(item, Match.GetClosestNodeWithoutItem(OriginNode));

            World.TakeOutOfWorld(this, updateWorld: false);

            // Inform player
            Owner.OnCharacterGotSentToJail(this);
        }

        /// <summary>
        /// Brings this character back onto the map after jail. They can't act anymore in this turn.
        /// </summary>
        public void Respawn(BlockmapNode node)
        {
            World.PutIntoWorld(this, node, updateWorld: false);
            AddModifier(ModifierDefOf.Respawned, turns: 1);
        }

        /// <summary>
        /// Adds the modifier for being in the own flag zone if this character was inside when it was created, and removes it as soon as they are not in it anymore.
        /// </summary>
        public void UpdateOwnFlagZoneModifier()
        {
            bool hasModifier = HasModifier(ModifierDefOf.InOwnFlagZone);
            if (IsInOwnFlagZone && !hasModifier) AddModifier(ModifierDefOf.InOwnFlagZone, CtfMatch.OWN_FLAG_ZONE_TIME);
            if (!IsInOwnFlagZone && hasModifier) RemoveModifier(ModifierDefOf.InOwnFlagZone);
        }

        /// <summary>
        /// Teleports this character to the closest node outside of the own flag zone.
        /// </summary>
        public void MoveOutOfOwnFlagZone()
        {
            if (!IsInOwnFlagZone) return;

            Teleport(Owner.Territory.Nodes.OrderBy(n => Vector3.Distance(n.MeshCenterWorldPosition, WorldPosition)).First(n => !Owner.FlagZone.ContainsNode(n) && Match.GetCharacters(n).Count == 0 && CanBePutOn(n)));
        }

        /// <summary>
        /// Stops this character and teleports them to the closest other node, because something gets placed on the given one.
        /// </summary>
        public void MoveAwayFrom(BlockmapNode node)
        {
            StopCurrentAction(); // Can also be on the way to the node or away from it

            PathSearch search = new PathSearch(OriginNode, this, useRealWorld: true);
            search.Continue(maxNodes: MAX_NODES_TO_MOVE_AWAY);
            BlockmapNode closestNode = search.FoundNodes.FirstOrDefault(n => n != node && CanStopOn(n));
            if (closestNode == null) closestNode = World.GetAllNodes().OrderBy(n => Vector3.Distance(n.MeshCenterWorldPosition, WorldPosition)).First(n => n != node && CanBePutOn(n)); // Can't walk anywhere
            Teleport(closestNode);
        }

        public void RefreshLabelText()
        {
            UI_Label.SetLabelText(GetLabelText());
        }

        #endregion

        #region Modifiers

        /// <summary>
        /// Adds a modifier to this character for the given amount of turns, or until it gets removed with Modifier.NO_LIMIT.
        /// <br/>If the character already has it, its duration gets restarted and its immediate effect happens again.
        /// </summary>
        public void AddModifier(ModifierDef def, int turns)
        {
            float previousVisionRange = VisionRange;

            if (HasModifier(def)) GetModifier(def).SetTurnsLeft(turns);
            else Modifiers.Add(new Modifier(def, turns));

            if (def.PreventsActing) ActionPoints = 0;
            def.ImmediateEffect?.Invoke(this);

            OnModifiersChanged(previousVisionRange);
        }

        public void RemoveModifier(ModifierDef def)
        {
            float previousVisionRange = VisionRange;

            Modifiers.Remove(GetModifier(def));

            OnModifiersChanged(previousVisionRange);
        }

        /// <summary>
        /// Reduces the remaining turns of all modifiers by 1 and removes the ones that have ended, which are returned.
        /// </summary>
        public List<Modifier> CountDownModifiers()
        {
            if (Modifiers.Count == 0) return new List<Modifier>();

            float previousVisionRange = VisionRange;

            List<Modifier> endedModifiers = Modifiers.Where(m => m.CountDown()).ToList();
            Modifiers = Modifiers.Except(endedModifiers).ToList();

            OnModifiersChanged(previousVisionRange);
            return endedModifiers;
        }

        /// <summary>
        /// Updates everything that depends on modifiers.
        /// </summary>
        private void OnModifiersChanged(float previousVisionRange)
        {
            // Vision
            SetVisionModeOverride(GetVisionModeFromModifiers());
            if (VisionRange != previousVisionRange || SeesInvisible != CurrentVision.SeesInvisible) UpdateVision();

            if (Animation == null) UpdateAttachments(); // Else when it ends, because an item can still be flying to the character
            VisibilityMode newVisibilityMode = GetVisibilityModeFromModifiers();
            if (newVisibilityMode == VisibilityMode.Invisible && VisibilityMode != VisibilityMode.Invisible) Match.OnTurnInvisible(this);
            SetVisibilityMode(newVisibilityMode);

            // Actions and UI
            UpdatePossibleActions();
            RefreshLabelText();
            Match.OnModifiersChanged(this);
        }

        private void UpdateAttachments()
        {
            SetAttachments(Modifiers.Where(m => m.Def.Attachment != null).Select(m => new Attachment(m.Def.Attachment, m.Def.AttachmentHasOpponentColor ? Opponent.Actor.Color : Actor.Color)).ToList());
        }

        private VisionMode? GetVisionModeFromModifiers()
        {
            return Modifiers.Select(m => m.Def.VisionModeOverride).FirstOrDefault(v => v != null) ?? Def.VisionModeOverride;
        }

        private VisibilityMode GetVisibilityModeFromModifiers()
        {
            if (Modifiers.Any(m => m.Def.VisibilityMode == VisibilityMode.Revealed)) return VisibilityMode.Revealed; // Wins over invisible
            if (Modifiers.Any(m => m.Def.VisibilityMode == VisibilityMode.Invisible)) return VisibilityMode.Invisible;
            return Def.VisibilityMode;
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
        /// Puts a held item on the given node and shows it flying there.
        /// </summary>
        public void DropItem(CtfItem item, BlockmapNode node)
        {
            World.DropFromInventory(item, node, updateWorld: true);
            ShowThrow(item, THROW_SPEED);
        }

        /// <summary>
        /// Where things are held, as long as they are not drawn on the character.
        /// </summary>
        public Vector3 HeadPosition => WorldPosition + new Vector3(0f, WorldHeight, 0f);

        /// <summary>
        /// Lets an entity that this character has just put somewhere fly there from their head. Only visual, and only for those who see the character, so that invisible ones aren't given away.
        /// </summary>
        public void ShowThrow(Entity entity, float speed, bool isGrowing = false)
        {
            if (!IsVisible) return;

            speed = Mathf.Min(speed, Vector3.Distance(HeadPosition, entity.WorldPosition) / MIN_THROW_TIME);
            entity.ShowFlight(OriginNode, HeadPosition, speed, THROW_ARC_HEIGHT, isGrowing);
        }

        #endregion

        #region Render

        public override void Render(float alpha)
        {
            base.Render(alpha);
            if (Animation != null && Match.IsMatchRunning && Animation.IsVisibleBy(World.ActiveVisionActor)) Animation.Render(IsAnimationPaused ? 0f : alpha); // After the match, it would be stuck
        }

        #endregion

        #region Getters

        public Vector2Int WorldCoordinates => OriginNode.WorldCoordinates;
        public bool IsInAction => CurrentAction != null;
        private bool IsAnimationPaused => Animation.IsPartOfAction && CurrentAction.IsPaused;
        public bool IsInCurrentPhase => Phase == Match.CurrentPhase;
        public bool IsOurTurn => Owner.IsOurTurn && IsInCurrentPhase;
        public override bool CanStopOn(BlockmapNode node) => Match.CanCharacterMoveOn(this, node);
        /// <summary>
        /// Returns if this character can be placed on a node without walking there and without getting stuck.
        /// </summary>
        public bool CanBePutOn(BlockmapNode node) => node.IsPassable(this) && CanStopOn(node) && Pathfinder.HasRoamingArea(node, CtfMapGenerator.REQUIRED_SPAWN_ROAMING_AREA, this);
        public BlockmapNode Node => OriginNode;
        public bool IsVisibleByOpponent => IsVisibleBy(Owner.Opponent.Actor);
        public bool IsInOwnTerritory => IsInWorld && Owner.Territory.ContainsNode(OriginNode);
        public bool IsInOwnFlagZone => IsInWorld && Owner.FlagZone != null && Owner.FlagZone.ContainsNode(OriginNode);
        public bool IsInNeutralTerritory => IsInWorld && Match.NeutralZone.ContainsNode(OriginNode);
        public bool IsInOpponentTerritory => IsInWorld && Owner.Opponent.Territory.ContainsNode(OriginNode);

        // General
        public CharacterTypeDef Type => CtfComp.Type;
        public Sprite Avatar => CtfComp.Avatar;
        public float MaxActionPoints => CtfComp.MaxActionPoints + Modifiers.Sum(m => m.Def.ActionPointsPerTurnChange);
        public float ActionPointsPerTurn => CanAct && IsInWorld ? MaxActionPoints : 0;

        public float MaxEnergy => CtfComp.MaxEnergy;

        // Modifiers
        public bool HasModifier(ModifierDef def) => Modifiers.Any(m => m.Def == def);
        public Modifier GetModifier(ModifierDef def) => Modifiers.First(m => m.Def == def);
        public bool CanAct => !Modifiers.Any(m => m.Def.PreventsActing);
        public bool CanTag => !Modifiers.Any(m => m.Def.PreventsTagging);
        /// <summary>
        /// Returns if this character gets tagged when they are on the given node together with an opponent.
        /// </summary>
        public bool CanBeTaggedOn(BlockmapNode node) => Opponent.Territory.ContainsNode(node) || (Match.NeutralZone.ContainsNode(node) && Modifiers.Any(m => m.Def.IsTaggableInNeutral));
        public bool CanBeTagged => IsInWorld && CanBeTaggedOn(OriginNode);
        public bool CanActNextTurn => CanActInTurns(1);
        public bool CanActInTurns(int numTurns) => !Modifiers.Any(m => m.Def.PreventsActing && (!m.HasLimit || m.TurnsLeft > numTurns));

        // Skills
        public int GetBaseSkillLevel(SkillDef def) => CtfComp.GetBaseSkillLevel(def);
        /// <summary>
        /// Returns the level (0-3) of a skill including all modifiers.
        /// </summary>
        public int GetSkillLevel(SkillDef def)
        {
            // No LINQ because pathfinding calls this very often
            int level = GetIncreasedSkillLevel(def);
            foreach (Modifier modifier in Modifiers)
            {
                int change = modifier.Def.GetSkillChange(def);
                if (change < 0 && level > SkillDef.MIN_LEVEL_WHEN_LOWERED) level = Mathf.Max(level + change, SkillDef.MIN_LEVEL_WHEN_LOWERED);
            }
            return level;
        }
        /// <summary>
        /// Returns the level (0-3) of a skill including only the modifiers that increase it. They always count before the ones that lower it.
        /// </summary>
        private int GetIncreasedSkillLevel(SkillDef def)
        {
            int level = GetBaseSkillLevel(def);
            foreach (Modifier modifier in Modifiers) level += Mathf.Max(modifier.Def.GetSkillChange(def), 0);
            return Mathf.Min(level, SkillDef.MAX_LEVEL);
        }

        // Attributes from general skills
        public float EnergyRegeneration => SkillValues.ENERGY_REGENERATION[GetSkillLevel(SkillDefOf.Endurance)];
        public override float VisionRange => SkillValues.VISION_RANGE[GetSkillLevel(SkillDefOf.Vision)];
        public override bool SeesInvisible => Def.SeesInvisible || Modifiers.Any(m => m.Def.SeesInvisible);
        public float ThrowingAptitude => SkillValues.THROWING_APTITUDE[GetSkillLevel(SkillDefOf.Interaction)];
        public override InteractionCategory InteractionSkill => SkillValues.INTERACTION_CATEGORY[GetSkillLevel(SkillDefOf.Interaction)];
        public override float InteractionAptitude => SkillValues.INTERACTION_APTITUDE[GetSkillLevel(SkillDefOf.Interaction)];

        /// <summary>
        /// Returns the item held in the given slot, or null if it is empty.
        /// </summary>
        public CtfItem GetItem(ItemSlot slot) => (CtfItem)Inventory.FirstOrDefault(i => ((CtfItem)i).Slot == slot);
        /// <summary>
        /// Returns if this character is able to hold items in the given slot.
        /// </summary>
        public bool CanHoldItemsIn(ItemSlot slot) => InteractionSkill >= SkillValues.INTERACTION_ITEM_SLOT[slot];
        /// <summary>
        /// Returns if this character is able to make use of the given item.
        /// </summary>
        public bool CanUseItem(CtfItem item) => InteractionSkill >= item.Category.RequiredInteraction && (item.UsableBy == null || item.UsableBy == Type);

        // Attributes from movement skills
        public override bool CanMove => GetSkillLevel(SkillDefOf.Speed) > 0;
        public override float MovementSpeed => IsFastForwarded ? FAST_FORWARD_MOVEMENT_SPEED : MOVEMENT_SPEED;
        public override float WalkingAptitude => SkillValues.WALKING_APTITUDE[GetSkillLevel(SkillDefOf.Speed)];
        public override ClimbingCategory ClimbingSkill => SkillValues.CLIMBING_CATEGORY[GetSkillLevel(SkillDefOf.Climbing)];
        public override float ClimbingAptitude => SkillValues.CLIMBING_APTITUDE[GetSkillLevel(SkillDefOf.Climbing)];
        public override bool CanSwim => GetSkillLevel(SkillDefOf.Swimming) > 0;
        public override float SwimmingAptitude => SkillValues.SWIMMING_APTITUDE[GetSkillLevel(SkillDefOf.Swimming)];
        public override int MaxSlope => SkillValues.MAX_SLOPE[GetSkillLevel(SkillDefOf.Hiking)];
        public override int MaxStairSlope => SkillValues.MAX_STAIR_SLOPE[GetSkillLevel(SkillDefOf.Hiking)];
        public override float RoughGroundAptitude => SkillValues.ROUGH_GROUND_APTITUDE[GetSkillLevel(SkillDefOf.Hiking)];

        // Attributes that are the same for all characters
        public override int MaxHopUpDistance => MAX_HOP_UP_DISTANCE;
        public override int MaxHopDownDistance => MAX_HOP_DOWN_DISTANCE;
        public override float HoppingAptitude => HOPPING_APTITUDE;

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

            bool canBeLowered = GetIncreasedSkillLevel(def) > SkillDef.MIN_LEVEL_WHEN_LOWERED;
            List<Modifier> skillModifiers = Modifiers.Where(m => m.Def.GetSkillChange(def) > 0 || (m.Def.GetSkillChange(def) < 0 && canBeLowered)).ToList();
            if (skillModifiers.Count > 0) text += "\n";
            foreach (Modifier modifier in skillModifiers) text += $"\n{UiColors.Highlight(modifier.Def.GetSkillChange(def).ToString("+0;-0"))} from {modifier.Def.Label}";

            return text;
        }

        /// <summary>
        /// Returns all moves that this character can do with their remaining action points and energy.
        /// </summary>
        private Dictionary<BlockmapNode, Action_Movement> GetPossibleMoves()
        {
            if (!IsOurTurn || !IsInWorld) return new Dictionary<BlockmapNode, Action_Movement>();

            PathSearch.Continue(Mathf.Min(ActionPoints, Energy));
            return PathSearch.FoundNodes.Where(n => n != OriginNode).ToDictionary(n => n, n => new Action_Movement(this, PathSearch.GetPath(n), PathSearch.GetCost(n)));
        }

        /// <summary>
        /// Returns the last node on a path that this character can reach and stop on right now, or null if there is none.
        /// </summary>
        /// <param name="onlyVisible">If true, opponents that the player can't see are ignored, so that nothing is given away.</param>
        public BlockmapNode GetFurthestPossibleNode(NavigationPath path, bool onlyVisible)
        {
            return path.Nodes.LastOrDefault(n => PossibleMoves.ContainsKey(n) && Match.CanCharacterMoveOn(this, n, onlyVisible));
        }

        /// <summary>
        /// Returns in how many turns this character can reach the end of a path. 0 is this turn.
        /// </summary>
        public int GetNumTurns(NavigationPath path)
        {
            int numTurns = 0;
            float actionPoints = Match.CanStillActThisTurn(this) ? ActionPoints : 0f;
            float energy = Energy;
            foreach (Transition transition in path.Transitions)
            {
                float cost = transition.GetMovementCost(this, path.KnownBy);

                // Wait for next turn
                while (cost > Mathf.Min(actionPoints, energy))
                {
                    if (numTurns == MAX_PREVIEW_TURNS) return numTurns;
                    numTurns++;
                    actionPoints = CanActInTurns(numTurns) ? MaxActionPoints : 0f;
                    energy = Mathf.Min(energy + EnergyRegeneration, MaxEnergy);
                }

                actionPoints -= cost;
                energy -= cost;
            }
            return numTurns;
        }

        /// <summary>
        /// Returns all abilities that are shown for this character right now, including the ones that are not available.
        /// </summary>
        private List<Action_UseAbility> GetShownAbilities()
        {
            if (!IsOurTurn) return new List<Action_UseAbility>();

            List<Action_UseAbility> abilities = new List<Action_UseAbility>();
            foreach (AbilityDef def in DefDatabase<AbilityDef>.AllDefs)
            {
                foreach (Entity target in GetAbilityTargets(def))
                {
                    if (target != null && target.IsInWorld && !target.IsExploredBy(Actor)) continue; // Nobody knows that it's there
                    abilities.Add(new Action_UseAbility(this, def, target));
                }
            }
            return abilities;
        }

        /// <summary>
        /// Returns everything this character could use an ability on in their current situation, see Ability.GetTargets().
        /// </summary>
        public List<Entity> GetAbilityTargets(AbilityDef def)
        {
            if (!CanAct || def.IsForOutsideWorld == IsInWorld) return new List<Entity>();
            if (def.Group == AbilityGroup.Special && !CtfComp.HasSpecialAbility(def)) return new List<Entity>();

            return def.Ability.GetTargets(this);
        }

        /// <summary>
        /// Returns what this character would need to be able to stand on a node. Null if they can, or if nobody can because something is in the way.
        /// <br/>Only looks at the node itself, not at the way there.
        /// </summary>
        public string GetMissingSkillText(BlockmapNode node)
        {
            if (!node.IsExploredBy(Actor) || Actor.Memory.IsImpassable(node) || node.CanEntityStandHere(this)) return null;
            if (node is WaterNode) return SkillDefOf.Swimming.GetRequirementText(1);

            int[] maxSteepness = node.IsStairs() ? SkillValues.MAX_STAIR_SLOPE : SkillValues.MAX_SLOPE;
            int requiredLevel = System.Array.FindIndex(maxSteepness, s => s >= node.Steepness);
            return requiredLevel == -1 ? "Too steep" : SkillDefOf.Hiking.GetRequirementText(requiredLevel);
        }

        /// <summary>
        /// Returns the action to use an ability that doesn't need a target.
        /// </summary>
        public Action_UseAbility GetAbility(AbilityDef def) => ShownAbilities.First(a => a.Def == def);

        /// <summary>
        /// Returns in how many turns this character can use an ability again. 0 if it has no cooldown right now.
        /// </summary>
        public int GetCooldown(AbilityDef def) => Cooldowns.TryGetValue(def, out int turns) ? turns : 0;

        public string GetLabelText()
        {
            if (Match.DevMode && Owner is AIPlayer aiPlayer) return aiPlayer.GetDevModeLabel(this);
            return LabelCap;
        }

        #endregion
    }
}
