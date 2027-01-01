using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


namespace BlockmapFramework
{
    /// <summary>
    /// An object representing a specific path from one BlockmapNode to another.
    /// <br/>Is not static and be changed.
    /// </summary>
    public class NavigationPath
    {
        /// <summary>
        /// All nodes that are visited along the path, including the source and target node.
        /// </summary>
        public List<BlockmapNode> Nodes { get; private set; }

        /// <summary>
        /// All transitions that are traversed along the path.
        /// </summary>
        public List<Transition> Transitions { get; private set; }

        /// <summary>
        /// The actor whose knowledge of the world this path is based on. If null, it's how the world really is.
        /// </summary>
        public Actor KnownBy { get; private set; }

        /// <summary>
        /// The final destination node of this path.
        /// </summary>
        public BlockmapNode Target => Nodes.Last();

        /// <summary>
        /// Creates a path with the given source node as the starting point and no transitions or target yet.
        /// </summary>
        public NavigationPath(BlockmapNode source)
        {
            Nodes = new List<BlockmapNode>() { source };
            Transitions = new List<Transition>();
        }

        /// <summary>
        /// Creates a path that represents a single transition, going from its source to its target.
        /// </summary>
        public NavigationPath(Transition transition)
        {
            Nodes = new List<BlockmapNode>() { transition.From, transition.To };
            Transitions = new List<Transition>() { transition };
        }

        /// <summary>
        /// Creates a complete path with all the given nodes and transitions.
        /// </summary>
        public NavigationPath(List<BlockmapNode> nodes, List<Transition> transitions, Actor knownBy)
        {
            Nodes = nodes;
            Transitions = transitions;
            KnownBy = knownBy;
        }

        #region Change Path

        /// <summary>
        /// Changes the path so that the new starting point is the given node.
        /// <br/>Only works if the node is part of the path.
        /// </summary>
        public void CutEverythingBefore(BlockmapNode node)
        {
            if (!Nodes.Contains(node)) throw new System.Exception($"Can't cut path because {node} is not part of it. Path has {Nodes.Count} nodes and {Transitions.Count} transitions.");

            int index = Nodes.IndexOf(node);
            Nodes.RemoveRange(0, index);
            Transitions.RemoveRange(0, index);
        }

        #endregion


        #region Getters

        /// <summary>
        /// Returns the cost for a specified entity to complete this path, as far as the actor knows that it's based on.
        /// <br/>This function assumes that the entity is allowed and capable of taking this path, it won't check that.
        /// </summary>
        public float GetCost(MovingEntity entity)
        {
            return Transitions.Sum(t => t.GetMovementCost(entity, KnownBy));
        }

        /// <summary>
        /// Returns everything that the given entity needs to walk this path.
        /// </summary>
        public List<PathStep> GetSteps(MovingEntity entity) => Transitions.Select(t => new PathStep(t.To, t.GetMovementCost(entity, KnownBy))).ToList();

        /// <summary>
        /// Returns if the given entity can still use this path, as far as its actor knows.
        /// </summary>
        public bool CanPass(MovingEntity entity) => Transitions.All(t => t.From.GetTransitions(entity.Actor).Any(known => known.To == t.To && known.CanPass(entity)));

        #endregion
    }
}
