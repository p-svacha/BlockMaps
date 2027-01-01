using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Use the carried item, or consume the one we are standing on, as soon as it makes some sense. It doesn't have to be the best moment, using items often is more fun.
    /// </summary>
    public class AIRule_UseItem : AIRule
    {
        private const int MIN_FREE_DIRECTIONS_AROUND_CAMERA = 7; // Out of 8

        public override string Label => "Use item";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "there is no item that can be used";
            List<Action_UseAbility> actions = c.Character.ShownAbilities.Where(a => a.Def == AbilityDefOf.UseItem).ToList();
            if (actions.Count == 0) return null;

            reason = "we don't want to use an item this turn";
            if (!c.WantsToUseItem) return null;

            foreach (Action_UseAbility action in actions)
            {
                if (ShouldUse(c, action, out reason)) return new AIJob_SingleAction(c, action, action.Label);
            }
            return null;
        }

        /// <summary>
        /// Returns if using the item makes sense right now. If a node is needed for it, it gets chosen too.
        /// </summary>
        private bool ShouldUse(AICharacter c, Action_UseAbility action, out string reason)
        {
            reason = action.GetUnavailableReason();
            if (reason != null) return false;

            Comp_CtfItem item = ((CtfItem)action.Target).ItemComp;
            if (item.PlacedEntity != null && item.PlacedEntity.VisionRange > 0f)
            {
                action.ChosenNode = GetNodeForCamera(c, action);
                reason = action.ChosenNode == null ? "there is no good place for it here" : $"we want to know who comes past {action.ChosenNode}";
                if (action.ChosenNode == null) return false;
            }
            else if (item.PlacedEntity != null)
            {
                action.ChosenNode = GetNodeForTrap(c, action);
                reason = action.ChosenNode == null ? "no place here is on the way of an opponent" : $"an opponent could walk over {action.ChosenNode}";
                if (action.ChosenNode == null) return false;
            }
            else if (item.GivenModifier != null && item.GivenModifier.VisibilityMode == VisibilityMode.Invisible)
            {
                if (!CanSneakUp(c, out reason)) return false;
            }
            else
            {
                // Don't waste any energy
                float missingEnergy = c.Character.MaxEnergy - c.Character.Energy;
                reason = $"{missingEnergy:0.#} energy is missing";
                if (missingEnergy < item.EnergyRestored) return false;

                // Same for action points, and they are only useful with enough energy
                if (item.ActionPointsRestored > 0f)
                {
                    float missingActionPoints = c.Character.MaxActionPoints - c.Character.ActionPoints;
                    reason = $"{missingActionPoints:0.#} action points are missing and we have {c.Character.Energy:0.#} energy";
                    if (missingActionPoints < item.ActionPointsRestored || c.Character.Energy < item.ActionPointsRestored) return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Attackers sneak into the opponent territory, defenders sneak up on opponents in the own territory.
        /// </summary>
        private bool CanSneakUp(AICharacter c, out string reason)
        {
            if (c.Role == AICharacterRole.Attacker)
            {
                bool isClose = c.Character.IsInOpponentTerritory || c.Player.OpponentBorderNodes.Contains(c.Character.OriginNode);
                reason = isClose ? "we can sneak through opponent territory" : "opponent territory is too far away";
                return isClose;
            }

            CtfCharacter target = c.GetClosestOpponentToChase(out _);
            reason = target == null ? "there is no opponent to sneak up on" : $"we can sneak up on {target.LabelCap}";
            return target != null;
        }

        /// <summary>
        /// Returns a random node close to the character that an opponent would walk over on their way to us, to our flag or home with it, or null if there is none.
        /// </summary>
        private BlockmapNode GetNodeForTrap(AICharacter c, Action_UseAbility action)
        {
            List<CtfCharacter> threats = c.GetThreats();
            bool isAttacker = c.Role == AICharacterRole.Attacker;
            if (isAttacker && threats.Count == 0) return null;

            // Guess the way of an opponent we see, else of any opponent coming from somewhere in neutral
            CtfCharacter opponent = threats.Count > 0 ? threats.RandomElement() : c.Opponent.Characters.RandomElement();
            BlockmapNode from = threats.Count > 0 ? opponent.OriginNode : c.Match.NeutralZone.Nodes.RandomElement();
            NavigationPath path = isAttacker ? Pathfinder.GetPath(opponent, from, c.Character.OriginNode, knownBy: c.Player.Actor) : c.Player.GuessPath(opponent, from, goesHome: false);
            if (path == null) return null;

            HashSet<BlockmapNode> choosableNodes = action.Def.Ability.GetChoosableNodes(c.Character, action.Target, onlyVisible: true);
            List<BlockmapNode> candidates = path.Nodes.Where(n => n != from && n != path.Target && choosableNodes.Contains(n) && CanPlaceOn(c, action, n)).ToList();
            return candidates.Count == 0 ? null : candidates.RandomElement();
        }

        /// <summary>
        /// Returns a random node close to the character where opponents are likely to come past, or null if there is none.
        /// <br/>That's in front of the own flag or anywhere outside of the own territory, and never in narrow places, so that bots don't block their own way.
        /// </summary>
        private BlockmapNode GetNodeForCamera(AICharacter c, Action_UseAbility action)
        {
            HashSet<BlockmapNode> choosableNodes = action.Def.Ability.GetChoosableNodes(c.Character, action.Target, onlyVisible: true);
            List<BlockmapNode> candidates = choosableNodes.Where(n => !c.Player.Territory.ContainsNode(n) || c.Player.FrontNodes.Contains(n)).ToList();
            candidates = candidates.Where(n => n.WalkTransitions.Count >= MIN_FREE_DIRECTIONS_AROUND_CAMERA && CanPlaceOn(c, action, n)).ToList();
            return candidates.Count == 0 ? null : candidates.RandomElement();
        }

        private bool CanPlaceOn(AICharacter c, Action_UseAbility action, BlockmapNode node)
        {
            EntitySpawnProperties placement = action.Def.Ability.GetPlacement(c.Character, action.Target, new EntitySpawnPositionProperties_ExactlyOnNode(node));
            placement.Validate(inWorldGen: false, out _);
            placement.Resolve();
            return EntitySpawner.CanSpawnEntity(placement, inWorldGen: false, out _);
        }
    }
}
