using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Finds the cheapest paths from one node to all nodes around it, starting with the closest ones (Dijkstra).
    /// <br/>Only searches as far as needed and can be continued anytime, so that the work for a big area can be split over several frames.
    /// <br/>Doesn't notice when the world changes, a new search is needed for that. If only the path to one known node is needed, use Pathfinder.GetPath().
    /// </summary>
    public class PathSearch
    {
        private MovingEntity Entity;
        private Actor KnownBy;
        private bool OnlyExploredNodes;
        private float MaxTransitionCost;

        private PriorityQueue<BlockmapNode> OpenNodes = new(); // Nodes that have been reached, but maybe not yet on the cheapest way
        private Dictionary<BlockmapNode, float> Costs = new(); // Costs from the source to each reached node
        private Dictionary<BlockmapNode, Transition> LastTransitions = new(); // The transition that leads to each reached node
        private HashSet<BlockmapNode> FoundNodesSet = new();

        /// <summary>
        /// The node where all paths start.
        /// </summary>
        public BlockmapNode Source { get; private set; }

        /// <summary>
        /// All nodes to which the cheapest path has been found so far, from the closest to the furthest. Includes the source.
        /// </summary>
        public List<BlockmapNode> FoundNodes { get; private set; } = new();

        /// <param name="entity">The entity that moves. If null, all transitions can be used.</param>
        /// <param name="onlyExploredNodes">If true, only nodes that are explored by the entity's actor are considered.</param>
        /// <param name="maxTransitionCost">Transitions that cost more are never used.</param>
        /// <param name="knownBy">The search is only based on what this actor knows. If null, it's the actor of the entity.</param>
        /// <param name="useRealWorld">If true, the search doesn't care about what anyone knows. Without an entity and an actor, that's always the case.</param>
        public PathSearch(BlockmapNode source, MovingEntity entity = null, bool onlyExploredNodes = false, float maxTransitionCost = float.MaxValue, Actor knownBy = null, bool useRealWorld = false)
        {
            Source = source;
            Entity = entity;
            KnownBy = useRealWorld ? null : knownBy ?? entity?.Actor;
            OnlyExploredNodes = onlyExploredNodes;
            MaxTransitionCost = maxTransitionCost;

            Costs[source] = 0f;
            OpenNodes.Enqueue(source, 0f);
        }

        /// <summary>
        /// Continues the search until one of the given limits is reached, or until there is nothing left to find.
        /// </summary>
        /// <param name="maxCost">Only nodes up to this cost are searched.</param>
        /// <param name="maxNodes">How many nodes are searched at most in this call.</param>
        /// <param name="target">Stops as soon as the path to this node is found.</param>
        public void Continue(float maxCost = float.MaxValue, int maxNodes = int.MaxValue, BlockmapNode target = null)
        {
            int numNodes = 0;
            while (OpenNodes.Count > 0 && numNodes < maxNodes && (target == null || !HasPathTo(target)))
            {
                if (Costs[OpenNodes.Peek()] > maxCost) return;

                BlockmapNode node = OpenNodes.Dequeue();
                if (HasPathTo(node)) continue;

                FoundNodes.Add(node);
                FoundNodesSet.Add(node);
                SearchNeighbours(node);
                numNodes++;
            }
        }

        private void SearchNeighbours(BlockmapNode node)
        {
            LastTransitions.TryGetValue(node, out Transition lastTransition);
            foreach (Transition transition in node.GetTransitions(KnownBy))
            {
                BlockmapNode neighbour = transition.To;

                if (HasPathTo(neighbour)) continue;
                if (OnlyExploredNodes && !transition.IsExploredBy(Entity.Actor)) continue;
                if (Entity != null && !transition.CanPass(Entity)) continue;
                if (lastTransition != null && lastTransition.BlocksNext(transition)) continue;

                float transitionCost = transition.GetMovementCost(Entity, KnownBy);
                if (transitionCost > MaxTransitionCost) continue;

                float cost = Costs[node] + transitionCost;
                if (Costs.TryGetValue(neighbour, out float previousCost) && cost >= previousCost) continue;

                Costs[neighbour] = cost;
                LastTransitions[neighbour] = transition;
                OpenNodes.Enqueue(neighbour, cost); // Can be in there several times, only the first one counts
            }
        }

        #region Getters

        /// <summary>
        /// Returns if the cheapest path to the given node has been found so far.
        /// </summary>
        public bool HasPathTo(BlockmapNode node) => FoundNodesSet.Contains(node);

        /// <summary>
        /// Returns the cost of the cheapest path to a node that has been found.
        /// </summary>
        public float GetCost(BlockmapNode node)
        {
            if (!HasPathTo(node)) throw new System.Exception($"No path to {node} has been found.");
            return Costs[node];
        }

        /// <summary>
        /// Returns the cheapest path to a node that has been found. It's always a new object, because paths can be changed.
        /// </summary>
        public NavigationPath GetPath(BlockmapNode node)
        {
            if (!HasPathTo(node)) throw new System.Exception($"No path to {node} has been found.");

            List<Transition> transitions = new List<Transition>();
            while (node != Source)
            {
                Transition transition = LastTransitions[node];
                transitions.Add(transition);
                node = transition.From;
            }
            transitions.Reverse();

            List<BlockmapNode> nodes = new List<BlockmapNode>() { Source };
            nodes.AddRange(transitions.Select(t => t.To));

            return new NavigationPath(nodes, transitions, KnownBy);
        }

        #endregion
    }
}
