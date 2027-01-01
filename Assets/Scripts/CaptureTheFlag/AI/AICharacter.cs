using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// The brain of a single character of an AIPlayer. Knows their role and current job, and decides what they do next.
    /// </summary>
    public class AICharacter
    {
        private const float CHANCE_THAT_DEFENDER_SWITCHES_TO_ATTACKER_EACH_TURN = 0.1f;
        private const float CHANCE_THAT_ATTACKER_TURNS_INTO_DEFENDER_AFTER_JAIL = 0.5f;
        private const float MAX_ENERGY_FOR_REST = 0.4f; // If energy is below this value (in %), there is a chance that the character wants to rest
        private const float MIN_REST_CHANCE_EACH_TURN = 0.3f; // Just below MAX_ENERGY_FOR_REST
        private const float MAX_REST_CHANCE_EACH_TURN = 0.9f; // Without any energy

        private const float USE_ITEM_CHANCE_EACH_TURN = 0.6f;
        private const float SWAP_ITEM_CHANCE_EACH_TURN = 0.7f;
        private const float CLOSE_DOOR_CHANCE_EACH_TURN = 0.7f;
        private const float SCAVENGE_CHANCE_EACH_TURN = 0.7f;
        private const float BLOCK_CHANCE_EACH_TURN = 0.75f;
        private const float EXPECT_RETREAT_CHANCE_EACH_TURN = 0.25f;
        private const float MIN_ITEM_DISTANCE = 10; // Path cost
        private const float MAX_ITEM_DISTANCE = 30;
        private const float NEW_COURAGE_CHANCE_EACH_TURN = 0.15f;
        private const float THREAT_DISTANCE_CAREFUL = 20; // Path cost

        /// <summary>
        /// The path cost that an opponent can walk in one turn. Also the threat distance of the boldest characters.
        /// </summary>
        public const float OPPONENT_TURN_DISTANCE = 10;

        private const float DEFENDER_CHASE_DISTANCE = 25; // Path cost
        private const float ATTACKER_CHASE_DISTANCE = 13;
        private const int MAX_CHARACTERS_PER_OPPONENT = 3; // Chasing, searching or cutting off, except for the one with our flag

        public CtfCharacter Character { get; private set; }
        public AIPlayer Player { get; private set; }
        public Player Opponent => Player.Opponent;
        public CtfMatch Match => Character.Match;

        public AICharacterRole Role { get; private set; }
        public AICharacterJob Job { get; private set; } // Can be null if nothing has been decided yet

        /// <summary>
        /// If this character would rather do nothing this turn to regain energy. Is decided at the start of each turn.
        /// </summary>
        public bool WantsToRest { get; private set; }

        /// <summary>
        /// How much risk this character takes right now, from 0 (careful) to 1 (bold). Changes during the match, so that opponents can't rely on it.
        /// </summary>
        public float Courage { get; private set; }

        /// <summary>
        /// If this character would rather run past opponents than wait or flee this turn. Is decided at the start of each turn.
        /// </summary>
        public bool WantsToMakeARun { get; private set; }

        /// <summary>
        /// If this character uses the carried item (or consumes one from the ground) this turn as soon as it makes sense. Is decided at the start of each turn.
        /// </summary>
        public bool WantsToUseItem { get; private set; }

        /// <summary>
        /// If this character swaps a held item for a better one when standing on it this turn. Is decided at the start of each turn.
        /// </summary>
        private bool WantsToSwapItem;

        /// <summary>
        /// If this character closes doors behind them when in danger this turn. Is decided at the start of each turn.
        /// </summary>
        public bool WantsToCloseDoors { get; private set; }

        /// <summary>
        /// If this character searches for an item this turn when it's possible and safe. Is decided at the start of each turn.
        /// </summary>
        public bool WantsToScavenge { get; private set; }

        /// <summary>
        /// If this character blocks the way of opponents this turn when others already chase them or nobody can, instead of chasing or patrolling. Is decided at the start of each turn.
        /// </summary>
        public bool WantsToBlock { get; private set; }

        /// <summary>
        /// If this character thinks this turn that opponents go back home instead of to our flag. Is decided at the start of each turn.
        /// </summary>
        public bool ExpectsRetreat { get; private set; }

        /// <summary>
        /// The path cost up to which this character goes to items. Is decided at the start of each turn.
        /// </summary>
        public float ItemDistance { get; private set; }
        private bool HasStartedTurn;

        /// <summary>
        /// All rules that were more important than the one of the current job but didn't fit, with the reason why. From the last time this character decided.
        /// </summary>
        private Dictionary<AIRule, string> RejectedRules = new();

        public AICharacter(AIPlayer player, CtfCharacter character, AICharacterRole role)
        {
            Player = player;
            Character = character;
            Role = role;
            Courage = Random.value;
        }

        #region Events

        /// <summary>
        /// Gets called when the turn of the AIPlayer starts.
        /// </summary>
        public void OnPlayerStartsTurn()
        {
            HasStartedTurn = false;
            if (!Character.IsInJail && Role == AICharacterRole.Defender && Random.value < CHANCE_THAT_DEFENDER_SWITCHES_TO_ATTACKER_EACH_TURN) SetRole(AICharacterRole.Attacker, "by chance");
        }

        /// <summary>
        /// Gets called before this character decides for the first time in a turn. Everything random that shouldn't be decided anew with every step is decided here.
        /// </summary>
        private void OnCharacterStartsTurn()
        {
            HasStartedTurn = true;

            float restChance = Mathf.Lerp(MAX_REST_CHANCE_EACH_TURN, MIN_REST_CHANCE_EACH_TURN, Character.EnergyRatio / MAX_ENERGY_FOR_REST); // The more tired, the higher
            WantsToRest = Character.EnergyRatio < MAX_ENERGY_FOR_REST && Random.value < restChance;

            WantsToUseItem = Random.value < USE_ITEM_CHANCE_EACH_TURN;
            WantsToSwapItem = Random.value < SWAP_ITEM_CHANCE_EACH_TURN;
            WantsToCloseDoors = Random.value < CLOSE_DOOR_CHANCE_EACH_TURN;
            WantsToScavenge = Random.value < SCAVENGE_CHANCE_EACH_TURN;
            WantsToBlock = Random.value < BLOCK_CHANCE_EACH_TURN;
            ExpectsRetreat = Random.value < EXPECT_RETREAT_CHANCE_EACH_TURN;
            ItemDistance = Random.Range(MIN_ITEM_DISTANCE, MAX_ITEM_DISTANCE);
            if (Random.value < NEW_COURAGE_CHANCE_EACH_TURN) Courage = Random.value;

            if (Job != null) Job.OnCharacterStartsTurn();
            WantsToMakeARun = Random.value < Courage;
        }

        public void OnSentToJail()
        {
            Job = null;
            RejectedRules.Clear();
        }

        public void OnReleasedFromJail()
        {
            Courage = Random.value;
            if (Role == AICharacterRole.Attacker && Random.value < CHANCE_THAT_ATTACKER_TURNS_INTO_DEFENDER_AFTER_JAIL) SetRole(AICharacterRole.Defender, "after being released from jail");
        }

        public void GainCourage(float amount)
        {
            Courage = Mathf.Min(Courage + amount, 1f);
        }

        #endregion

        #region Decisions

        /// <summary>
        /// Returns the action this character will do next this turn, or null if they are done for this turn.
        /// </summary>
        public CharacterAction GetNextAction()
        {
            if (!Character.IsInWorld) return GetRespawnAction();
            if (Job is AIJob_SingleAction singleAction) // Continue what we did before
            {
                Job = singleAction.InterruptedJob;
                if (Job != null) Job.UpdatePath();
            }
            if (!HasStartedTurn) OnCharacterStartsTurn();
            if (Character.PossibleMoves.Count == 0 && !Character.IsHoldingOwnFlag) return GetPickUpAction() ?? GetUseItemAction() ?? GetRestAction();

            Job = ChooseJob();
            Character.RefreshLabelText();
            return Job.GetNextAction();
        }

        private AICharacterJob ChooseJob()
        {
            AICharacterJob job = GetJobFromRules();

            // Attackers that can't do anything useful, for example because they can't reach the flag, become defenders
            if (job == null && Role == AICharacterRole.Attacker)
            {
                SetRole(AICharacterRole.Defender, "because there is nothing to do as an attacker");
                job = GetJobFromRules();
            }

            // No rule fits
            if (job == null)
            {
                Log($"Going to jail because we are stuck on {Character.OriginNode}.", isWarning: true);
                job = new AIJob_SingleAction(this, Character.GetAbility(AbilityDefOf.GoToJail), "Going to jail because we are stuck");
            }

            return job;
        }

        /// <summary>
        /// Goes through all rules from the most to the least important one and returns the job of the first one that fits.
        /// <br/>The current job continues until it is finished or a more important rule fits.
        /// </summary>
        private AICharacterJob GetJobFromRules()
        {
            string finishedReason = "";
            bool isJobFinished = Job == null || Job.IsFinished(out finishedReason);

            RejectedRules.Clear();
            foreach (AIRule rule in OwnRules)
            {
                if (!isJobFinished && Job.Rule == rule) return Job;

                AICharacterJob newJob = rule.GetJob(this, out string reason);
                if (newJob == null)
                {
                    RejectedRules.Add(rule, reason);
                    continue;
                }

                newJob.Rule = rule;
                newJob.Reason = reason;
                newJob.PreviousJobText = Job == null ? "nothing" : $"{Job.DevmodeDisplayText}, {(isJobFinished ? $"finished because {finishedReason}" : "interrupted")}";
                if (newJob is AIJob_SingleAction singleAction && !isJobFinished) singleAction.InterruptedJob = Job;
                Log($"{rule.Label}: {newJob.DevmodeDisplayText} because {reason}. (Before: {newJob.PreviousJobText})");
                return newJob;
            }

            return null;
        }

        public void SetRole(AICharacterRole role, string reason)
        {
            Log($"Changing role to {role} {reason}.");
            Role = role;
        }

        #endregion

        #region Getters

        /// <summary>
        /// All rules that apply to the role of this character, from most to least important.
        /// </summary>
        private IEnumerable<AIRule> OwnRules => AIRules.Rules.Where(r => r.Role == null || r.Role == Role);

        /// <summary>
        /// Returns the move with which this character can get to the opponent flag right now, or null if they can't.
        /// </summary>
        public Action_Movement GetCaptureFlagMove()
        {
            BlockmapNode flagNode = OpponentFlagNode;
            if (flagNode == null || !Character.CanHoldItemsIn(ItemSlot.Carry)) return null;
            return Character.PossibleMoves.TryGetValue(flagNode, out Action_Movement move) && move.CanPerformNow() ? move : null;
        }

        /// <summary>
        /// The node where the opponent flag lies as far as we know, or null if we don't know it or someone has it.
        /// </summary>
        public BlockmapNode OpponentFlagNode => GetItemNode(Opponent.Flag);

        /// <summary>
        /// The opponent that has our flag and that this character should go after no matter how far away they are, or null if there is none.
        /// <br/>Attackers in opponent territory rather continue there.
        /// </summary>
        public CtfCharacter FlagCarrierToHunt
        {
            get
            {
                if (Role == AICharacterRole.Attacker && Character.IsInOpponentTerritory) return null;
                return Opponent.Characters.FirstOrDefault(c => c.IsCarryingOpponentFlag);
            }
        }

        /// <summary>
        /// Returns the action to rest, or null if this character can't rest right now.
        /// </summary>
        public Action_UseAbility GetRestAction()
        {
            return Character.ShownAbilities.FirstOrDefault(a => a.Def == AbilityDefOf.Rest && a.CanPerformNow());
        }

        /// <summary>
        /// Returns the action to use an item if the rule for it fits, else null.
        /// </summary>
        private CharacterAction GetUseItemAction()
        {
            return AIRules.Rules.First(r => r is AIRule_UseItem).GetJob(this, out _)?.GetNextAction();
        }

        /// <summary>
        /// Returns the action to respawn on a random node away from others, or null if this character is still in jail.
        /// </summary>
        private Action_UseAbility GetRespawnAction()
        {
            if (!Character.NeedsToRespawn) return null;

            const int NUM_CANDIDATES = 5;
            Action_UseAbility action = Character.GetAbility(AbilityDefOf.Respawn);
            List<BlockmapNode> respawnNodes = Player.GetRespawnNodes(Character);
            action.Choice = GetNodeFurthestFromOthers(Enumerable.Range(0, NUM_CANDIDATES).Select(x => respawnNodes.RandomElement()).ToList());
            return action;
        }

        /// <summary>
        /// Returns the action to pick up a useful item from the node this character is on, or null if that's not possible right now.
        /// <br/>The item held in the same slot gets left behind for flags, and sometimes for rarer items.
        /// </summary>
        public Action_UseAbility GetPickUpAction()
        {
            List<Action_UseAbility> actions = Character.ShownAbilities.Where(a => (a.Def == AbilityDefOf.PickUpItem || a.Def == AbilityDefOf.SwapItem) && a.CanPerformNow()).ToList();
            return actions.FirstOrDefault(a => a.Target is CtfFlag) ?? actions.FirstOrDefault(a => WantsItem((CtfItem)a.Target));
        }

        /// <summary>
        /// Returns if this character would take an item when standing on it.
        /// </summary>
        private bool WantsItem(CtfItem item)
        {
            if (!Character.CanUseItem(item)) return false;

            CtfItem heldItem = Character.GetItem(item.Slot);
            return heldItem == null || (WantsToSwapItem && item.Rarity.Commonness < heldItem.Rarity.Commonness);
        }

        /// <summary>
        /// Returns if consuming something with the given properties makes sense right now, so that nothing of it is wasted.
        /// </summary>
        public bool ShouldConsume(CompProperties_CtfItem item, float cost, out string reason)
        {
            reason = "the effect of the last one is still active";
            if (item.GivenModifiers.Any(m => Character.HasModifier(m))) return false;

            // Energy, after paying the cost
            float energy = Character.Energy - cost;
            float missingEnergy = Character.MaxEnergy - energy;
            reason = $"{missingEnergy:0.#} energy is missing";
            if (missingEnergy < item.EnergyRestored) return false;

            // Same for action points, and they are only useful with enough energy
            if (item.ActionPointsRestored > 0f)
            {
                float missingActionPoints = Character.MaxActionPoints - Character.ActionPoints + cost;
                reason = $"{missingActionPoints:0.#} action points are missing and we have {energy:0.#} energy";
                if (missingActionPoints < item.ActionPointsRestored || energy < item.ActionPointsRestored) return false;
            }

            return true;
        }

        /// <summary>
        /// Returns the cheapest move with which this character can tag an opponent right now, or null if they can't. The one with our flag always goes first.
        /// </summary>
        public Action_Movement GetTagMove(out CtfCharacter target)
        {
            target = null;
            Action_Movement cheapestMove = null;

            foreach (CtfCharacter opponentCharacter in Opponent.Characters)
            {
                if (!opponentCharacter.CanBeTagged) continue;
                if (!opponentCharacter.IsVisibleByOpponent) continue;
                if (IsInOwnFlagZone(opponentCharacter.Node)) continue;
                if (!Character.PossibleMoves.TryGetValue(opponentCharacter.Node, out Action_Movement move)) continue;
                if (!move.CanPerformNow()) continue;

                if (opponentCharacter.IsCarryingOpponentFlag)
                {
                    target = opponentCharacter;
                    return move;
                }

                if (cheapestMove == null || move.Cost < cheapestMove.Cost)
                {
                    cheapestMove = move;
                    target = opponentCharacter;
                }
            }

            return cheapestMove;
        }

        /// <summary>
        /// Returns if a node is in the own flag zone, where nobody of us can tag, not even those who are still inside of it.
        /// </summary>
        public bool IsInOwnFlagZone(BlockmapNode node) => Player.FlagZone != null && Player.FlagZone.ContainsNode(node);

        /// <summary>
        /// The path cost up to which this character goes after opponents that can be tagged.
        /// </summary>
        public float ChaseDistance => Role == AICharacterRole.Defender ? DEFENDER_CHASE_DISTANCE : ATTACKER_CHASE_DISTANCE;

        /// <summary>
        /// Returns all teammates that are chasing, searching or cutting off the given opponent.
        /// </summary>
        public List<AICharacter> GetTeammatesAfter(CtfCharacter opponent) => Player.GetTeammates(this).Where(t => t.Job != null && t.Job.TargetCharacter == opponent).ToList();

        /// <summary>
        /// Returns the closest visible opponent that can be tagged and that this character should chase, or null if there is none. The one with our flag always goes first.
        /// <br/>Opponents that enough teammates are after are ignored.
        /// </summary>
        public CtfCharacter GetClosestOpponentToChase(out float distance)
        {
            CtfCharacter flagCarrier = FlagCarrierToHunt;
            if (flagCarrier != null && flagCarrier.IsVisibleByOpponent && flagCarrier.CanBeTagged && flagCarrier.Node.IsPassable(Character))
            {
                NavigationPath path = GetPath(flagCarrier.Node);
                if (path != null)
                {
                    distance = path.GetCost(Character);
                    return flagCarrier;
                }
            }

            CtfCharacter closestOpponent = null;
            distance = ChaseDistance;

            foreach (CtfCharacter opponentCharacter in Player.VisibleOpponentCharacters)
            {
                if (!opponentCharacter.CanBeTagged) continue;
                if (IsInOwnFlagZone(opponentCharacter.Node) || !opponentCharacter.Node.IsPassable(Character)) continue; // Don't chase if we can't go or tag where the opponent is
                if (GetTeammatesAfter(opponentCharacter).Count >= MAX_CHARACTERS_PER_OPPONENT) continue;

                if (Character.IsInRange(opponentCharacter.Node, distance, out float cost) && (closestOpponent == null || cost < distance))
                {
                    closestOpponent = opponentCharacter;
                    distance = cost;
                }
            }

            return closestOpponent;
        }

        /// <summary>
        /// The path cost for opponents up to which this character considers them dangerous.
        /// <br/>The same for everything and never changing during a turn, so that characters don't go somewhere they would immediately flee from.
        /// </summary>
        public float ThreatDistance => Mathf.Lerp(THREAT_DISTANCE_CAREFUL, OPPONENT_TURN_DISTANCE, Courage);

        /// <summary>
        /// Returns all visible opponents that can act in their next turn and are dangerously close to this character.
        /// </summary>
        public List<CtfCharacter> GetThreats() => GetThreats(Character.Node, ThreatDistance);

        /// <summary>
        /// Returns all visible opponents that can act in their next turn and could get to the given node with a path cost up to maxDistance.
        /// </summary>
        public List<CtfCharacter> GetThreats(BlockmapNode node, float maxDistance)
        {
            if (IsInvisible) return new List<CtfCharacter>(); // Nobody can go after us

            return Opponent.Characters.Where(c => c.IsVisibleByOpponent && c.CanActNextTurn && c.IsInRange(node, maxDistance, out _, knownBy: Player.Actor)).ToList();
        }

        /// <summary>
        /// Returns if we are invisible as far as we know. We don't feel invisible anymore when we see an opponent who can see us anyway.
        /// </summary>
        public bool IsInvisible => Character.IsInvisibleFor(Opponent.Actor) && !Opponent.Characters.Any(c => c.IsVisibleByOpponent && c.SeesInvisible);

        /// <summary>
        /// Returns the node where an item lies as far as we know. Null if we don't know it, see that it's gone or see an opponent standing on it.
        /// </summary>
        public BlockmapNode GetItemNode(CtfItem item)
        {
            LastSeenInfo lastSeenInfo = item.GetLastSeenInfo(Player.Actor);
            if (lastSeenInfo == null) return null;

            BlockmapNode node = lastSeenInfo.OriginNode;
            if (node.IsVisibleBy(Player.Actor) && !node.Entities.Contains(item)) return null;
            if (Player.VisibleOpponentCharacters.Any(o => o.OriginNode == node)) return null;
            return node;
        }

        public bool IsOnOrNear(BlockmapNode node)
        {
            return Character.OriginNode == node || Character.OriginNode.TransitionsByTarget.ContainsKey(node);
        }

        /// <summary>
        /// Returns the fastest possible path to the given node, or null if it can't be reached.
        /// <br/>This is cheating a little since it also looks for paths through unexplored territory.
        /// </summary>
        public NavigationPath GetPath(BlockmapNode targetNode)
        {
            return Pathfinder.GetPath(Character, Character.OriginNode, targetNode);
        }

        /// <summary>
        /// Returns a path to a random one of the given nodes, or null if none that can be reached was found after some attempts.
        /// <br/>Nodes far away from others are more likely, see GetNodeFurthestFromOthers().
        /// </summary>
        public NavigationPath GetPathToRandomNode(List<BlockmapNode> candidates)
        {
            const int MAX_ATTEMPTS = 15;
            const int NODES_PER_ATTEMPT = 5; // The higher, the more characters spread out, but the more predictable they are

            for (int i = 0; i < MAX_ATTEMPTS && candidates.Count > 0; i++)
            {
                List<BlockmapNode> randomNodes = Enumerable.Range(0, NODES_PER_ATTEMPT).Select(x => candidates.RandomElement()).ToList();
                NavigationPath path = GetPath(GetNodeFurthestFromOthers(randomNodes));
                if (path != null) return path;
            }

            return null;
        }

        /// <summary>
        /// Returns the node with the biggest distance to where the closest teammate is or wants to go, so that the team spreads out.
        /// <br/>Attackers also stay away from all opponents they see. That way they look for gaps and pull away opponents that follow them.
        /// </summary>
        public BlockmapNode GetNodeFurthestFromOthers(List<BlockmapNode> nodes)
        {
            List<BlockmapNode> otherNodes = Player.GetTeammates(this).Select(t => t.Destination).ToList();
            if (Role == AICharacterRole.Attacker) otherNodes.AddRange(Player.VisibleOpponentCharacters.Select(o => o.OriginNode));
            if (otherNodes.Count == 0) return nodes.RandomElement();

            return nodes.OrderByDescending(n => otherNodes.Min(o => Vector2Int.Distance(n.WorldCoordinates, o.WorldCoordinates))).First();
        }

        /// <summary>
        /// Where this character wants to go, or where they are if they don't have a specific target.
        /// </summary>
        public BlockmapNode Destination => Job != null && Job.TargetNode != null ? Job.TargetNode : Character.OriginNode;

        /// <summary>
        /// Returns the possible adjacent movement (only moving 1 node) directly towards the given node, optionally by using the provided path.
        /// </summary>
        public Action_Movement GetStepTowards(BlockmapNode targetNode, NavigationPath path = null)
        {
            // Get path to target
            if (path == null || !path.Nodes.Contains(Character.OriginNode)) path = GetPath(targetNode);
            else path.CutEverythingBefore(Character.OriginNode); // Adapt the given path so the start point is where the character is currently at

            if (path == null)
            {
                Log($"Couldn't find a path towards target node ({Character.OriginNode} --> {targetNode}).");
                return null;
            }

            // Look for a possible move that corresponds to a single step in the path.
            // If the move exists but is blocked, try moves going over multiple nodes along the path.
            const int MAX_NODES = 4;
            for (int i = 1; i <= MAX_NODES && i < path.Nodes.Count; i++)
            {
                BlockmapNode node = path.Nodes[i];
                if (!Character.PossibleMoves.TryGetValue(node, out Action_Movement move) || !move.CanPerformNow()) continue;
                if (Opponent.Characters.Any(c => c.Node == node && !c.CanBeTagged)) continue; // Would get us tagged

                return move;
            }

            return null;
        }

        public string DevModeText => $"{Role} | {(Job == null ? "-" : Job.DevmodeDisplayText)}";

        /// <summary>
        /// Returns a text explaining the last decision of this character, with all rules that were checked.
        /// </summary>
        public string GetDecisionText()
        {
            if (Job == null) return "Nothing decided yet.";

            // Rules that didn't fit
            string text = "";
            foreach (KeyValuePair<AIRule, string> rejected in RejectedRules) text += UiColors.SetColor($"x {rejected.Key.Label}: {rejected.Value}", UiColors.NOT_INTERACTABLE) + "\n";

            // Current job. Has no rule if the character is stuck
            if (Job.Rule == null) return text + UiColors.Highlight(Job.DevmodeDisplayText);
            text += $"{UiColors.Highlight($"> {Job.Rule.Label}")}: {Job.Reason}";

            // Less important rules
            List<string> uncheckedRules = OwnRules.SkipWhile(r => r != Job.Rule).Skip(1).Select(r => r.Label).ToList();
            if (uncheckedRules.Count > 0) text += "\n" + UiColors.SetColor($"Not checked: {string.Join(", ", uncheckedRules)}", UiColors.NOT_INTERACTABLE);

            return text + $"\n\n{UiColors.Highlight("Courage")}: {Courage:P0} (threatened within {ThreatDistance:0.#})\n{UiColors.Highlight("Job before")}: {Job.PreviousJobText}";
        }

        public void Log(string msg, bool isWarning = false)
        {
            if (!Match.DevMode) return;

            string logMessage = $"[AI - {Character.LabelCap}] {msg}";
            if (isWarning) Debug.LogWarning(logMessage);
            else Debug.Log(logMessage);
        }

        #endregion
    }
}
