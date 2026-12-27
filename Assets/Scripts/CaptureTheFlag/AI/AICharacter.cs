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
        private const float MAX_STAMINA_FOR_REST = 0.4f; // If stamina is below this value (in %), there is a chance that the character wants to rest
        private const float REST_CHANCE_EACH_TURN = 0.3f;

        /// <summary>
        /// The path cost for opponents up to which they are considered dangerous. The same everywhere, so that characters don't go somewhere they would immediately flee from.
        /// </summary>
        public const float THREAT_DISTANCE = 16;

        private const float DEFENDER_CHASE_DISTANCE = 25; // Path cost
        private const float ATTACKER_CHASE_DISTANCE = 13;

        public CtfCharacter Character { get; private set; }
        public AIPlayer Player { get; private set; }
        public Player Opponent => Player.Opponent;
        public CtfMatch Match => Character.Match;

        public AICharacterRole Role { get; private set; }
        public AICharacterJob Job { get; private set; } // Can be null if nothing has been decided yet

        /// <summary>
        /// If this character would rather do nothing this turn to regain stamina. Is decided at the start of each turn.
        /// </summary>
        public bool WantsToRest { get; private set; }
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
        }

        #region Events

        /// <summary>
        /// Gets called when the turn of the AIPlayer starts.
        /// </summary>
        public void OnPlayerStartsTurn()
        {
            HasStartedTurn = false;
        }

        /// <summary>
        /// Gets called before this character decides for the first time in a turn. Everything random that shouldn't be decided anew with every step is decided here.
        /// </summary>
        private void OnCharacterStartsTurn()
        {
            HasStartedTurn = true;

            if (Role == AICharacterRole.Defender && Random.value < CHANCE_THAT_DEFENDER_SWITCHES_TO_ATTACKER_EACH_TURN) SetRole(AICharacterRole.Attacker, "by chance");
            WantsToRest = Character.StaminaRatio < MAX_STAMINA_FOR_REST && Random.value < REST_CHANCE_EACH_TURN;

            if (Job != null) Job.OnCharacterStartsTurn();
        }

        public void OnSentToJail()
        {
            Job = null;
            RejectedRules.Clear();
        }

        public void OnReleasedFromJail()
        {
            if (Role == AICharacterRole.Attacker && Random.value < CHANCE_THAT_ATTACKER_TURNS_INTO_DEFENDER_AFTER_JAIL) SetRole(AICharacterRole.Defender, "after being released from jail");
        }

        #endregion

        #region Decisions

        /// <summary>
        /// Returns the action this character will do next this turn, or null if they are done for this turn.
        /// </summary>
        public CharacterAction GetNextAction()
        {
            if (Character.PossibleMoves.Count == 0) return null;
            if (!HasStartedTurn) OnCharacterStartsTurn();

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
                Log($"{rule.Label}: {newJob.DevmodeDisplayText} because {reason}. (Before: {newJob.PreviousJobText})");
                return newJob;
            }

            return null;
        }

        private void SetRole(AICharacterRole role, string reason)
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
        /// Returns the move with which this character can capture the opponent flag right now, or null if they can't.
        /// </summary>
        public Action_Movement GetCaptureFlagMove()
        {
            return Character.PossibleMoves.TryGetValue(Opponent.Flag.OriginNode, out Action_Movement move) && move.CanPerformNow() ? move : null;
        }

        /// <summary>
        /// Returns the cheapest move with which this character can tag an opponent right now, or null if they can't.
        /// </summary>
        public Action_Movement GetTagMove(out CtfCharacter target)
        {
            target = null;
            Action_Movement cheapestMove = null;

            foreach (CtfCharacter opponentCharacter in Opponent.Characters)
            {
                if (!opponentCharacter.IsInOpponentTerritory) continue;
                if (!opponentCharacter.IsVisibleByOpponent) continue;
                if (!Character.PossibleMoves.TryGetValue(opponentCharacter.Node, out Action_Movement move)) continue;
                if (!move.CanPerformNow()) continue;

                if (cheapestMove == null || move.Cost < cheapestMove.Cost)
                {
                    cheapestMove = move;
                    target = opponentCharacter;
                }
            }

            return cheapestMove;
        }

        /// <summary>
        /// The path cost up to which this character goes after opponents in the own territory.
        /// </summary>
        public float ChaseDistance => Role == AICharacterRole.Defender ? DEFENDER_CHASE_DISTANCE : ATTACKER_CHASE_DISTANCE;

        /// <summary>
        /// Returns the closest visible opponent in the own territory that this character should chase, or null if there is none.
        /// </summary>
        public CtfCharacter GetClosestOpponentToChase(out float distance)
        {
            CtfCharacter closestOpponent = null;
            distance = ChaseDistance;

            foreach (CtfCharacter opponentCharacter in Player.VisibleOpponentCharactersNotInJail)
            {
                if (!opponentCharacter.IsInOpponentTerritory) continue;
                if (!opponentCharacter.Node.IsPassable(Character)) continue; // Don't chase if we can't go where the opponent is (i.e. in own flag zone)

                if (Character.IsInRange(opponentCharacter.Node, distance, out float cost) && (closestOpponent == null || cost < distance))
                {
                    closestOpponent = opponentCharacter;
                    distance = cost;
                }
            }

            return closestOpponent;
        }

        /// <summary>
        /// Returns all visible opponents nearby that can act in their next turn.
        /// </summary>
        public List<CtfCharacter> GetThreats()
        {
            return Opponent.Characters.Where(c => c.IsVisibleByOpponent && c.CanActNextTurn && c.IsInRange(Character.Node, THREAT_DISTANCE, out _)).ToList();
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
            return Pathfinder.GetPath(Character, Character.OriginNode, targetNode, considerUnexploredNodes: false);
        }

        /// <summary>
        /// Returns a path to a random one of the given nodes, or null if none that can be reached was found after some attempts.
        /// </summary>
        public NavigationPath GetPathToRandomNode(List<BlockmapNode> candidates)
        {
            const int MAX_ATTEMPTS = 15;

            for (int i = 0; i < MAX_ATTEMPTS && candidates.Count > 0; i++)
            {
                NavigationPath path = GetPath(candidates.RandomElement());
                if (path != null) return path;
            }

            return null;
        }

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
                if (!Player.Territory.ContainsNode(node) && Opponent.Characters.Any(c => c.Node == node)) continue; // Would get us tagged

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

            return text + $"\n\n{UiColors.Highlight("Job before")}: {Job.PreviousJobText}";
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
