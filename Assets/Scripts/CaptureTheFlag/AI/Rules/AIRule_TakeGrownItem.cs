using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Take an item from a plant we know about, if it's not far away. It gets consumed directly if we want to use items this turn, else we carry it for later.
    /// </summary>
    public class AIRule_TakeGrownItem : AIRule
    {
        public override string Label => "Take grown item";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "we already carry something and don't want to use items this turn";
            if (!WantsToPick(c) && !c.WantsToUseItem) return null;

            reason = "no plant close to us that we know has something we want";
            List<Entity> plants = GetUsefulPlants(c);
            if (plants.Count == 0) return null;

            // Take something if we are already there
            List<Action_UseAbility> actions = c.Character.ShownAbilities.Where(a => IsUseful(c, a, plants)).OrderBy(a => a.Def == AbilityDefOf.ConsumeGrownItem ? 0 : 1).ToList();
            Action_UseAbility action = actions.FirstOrDefault(a => a.CanPerformNow());
            reason = "we are next to it";
            if (action != null) return new AIJob_SingleAction(c, action, action.Label);

            // Wait for the next turn if that's enough to take something
            action = actions.FirstOrDefault(a => a.Cost > c.Character.ActionPoints && a.EnergyCost <= c.Character.Energy);
            reason = "we need more action points to take something";
            if (action != null) return new AIJob_GoToPlant(c, action.Target, path: null);

            return GetJobToGoToClosest(c, plants, out reason);
        }

        /// <summary>
        /// Returns all plants that have something for us as far as we know and that no teammate goes to. Without the ones that are too far away for sure.
        /// </summary>
        private List<Entity> GetUsefulPlants(AICharacter c)
        {
            IEnumerable<Entity> knownPlants = c.Character.World.GetEntitiesKnownBy<Entity>(c.Player.Actor).Where(e => e.HasComponent<Comp_GrowsItems>()); // Also the ones we don't know are gone
            List<Entity> plants = knownPlants.Where(p => p.GetComponent<Comp_GrowsItems>().GetKnownAmount(c.Player.Actor) > 0 && (WantsToPick(c) || WantsToConsume(c, p))).ToList();
            plants.RemoveAll(p => p.GetLastSeenInfo(c.Player.Actor).OccupiedNodes.All(n => Pathfinder.GetMinCost(c.Character, c.Character.OriginNode, n) > c.ItemDistance + 1f));
            plants.RemoveAll(p => c.Player.GetTeammates(c).Any(t => t.Job is AIJob_GoToPlant job && job.Plant == p));
            return plants;
        }

        private bool WantsToPick(AICharacter c) => c.Character.CarriedItem == null && c.Character.CanHoldItemsIn(ItemSlot.Carry);
        private bool WantsToConsume(AICharacter c, Entity plant)
        {
            return c.WantsToUseItem && c.ShouldConsume(plant.GetComponent<Comp_GrowsItems>().Item.GetCompProperties<CompProperties_CtfItem>(), AbilityDefOf.ConsumeGrownItem.Cost, out _);
        }

        private bool IsUseful(AICharacter c, Action_UseAbility action, List<Entity> plants)
        {
            if (action.Def != AbilityDefOf.PickGrownItem && action.Def != AbilityDefOf.ConsumeGrownItem) return false;

            return plants.Contains(action.Target) && (action.Def == AbilityDefOf.PickGrownItem ? WantsToPick(c) : WantsToConsume(c, action.Target));
        }

        private AICharacterJob GetJobToGoToClosest(AICharacter c, List<Entity> plants, out string reason)
        {
            PathSearch search = new PathSearch(c.Character.OriginNode, c.Character);
            search.Continue(c.ItemDistance);

            Entity closestPlant = null;
            BlockmapNode closestNode = null;
            float closestDistance = c.ItemDistance;
            foreach (Entity plant in plants)
            {
                foreach (BlockmapNode node in Ability_TakeGrownItem.GetNodesInReach(c.Character, plant.GetLastSeenInfo(c.Player.Actor).OccupiedNodes))
                {
                    if (node == c.Character.OriginNode || !search.HasPathTo(node)) continue;
                    if (search.GetCost(node) >= closestDistance) continue;
                    if (c.Opponent.Territory.ContainsNode(node) && c.GetThreats(node, c.ThreatDistance).Count > 0) continue;

                    closestPlant = plant;
                    closestNode = node;
                    closestDistance = search.GetCost(node);
                }
            }

            reason = $"there is no plant we can safely get to within {c.ItemDistance:0.#}";
            if (closestPlant == null) return null;

            NavigationPath path = c.GetPath(closestNode);
            reason = path == null ? $"there is no path to the {closestPlant.Label}" : $"the {closestPlant.Label} is close (distance = {closestDistance:0.#})";
            return path == null ? null : new AIJob_GoToPlant(c, closestPlant, path);
        }
    }
}
