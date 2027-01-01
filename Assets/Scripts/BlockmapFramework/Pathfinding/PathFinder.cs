using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    public static class Pathfinder
    {
        public static World World;

        public static void Init(World world)
        {
            World = world;
        }

        #region A*

        // A* algorithm implementation. https://pavcreations.com/tilemap-based-a-star-algorithm-implementation-in-unity-game/
        /// <summary>
        /// Returns the shortest path from a source node to a target node for the given entity.
        /// <br/>Returned path includes both source and target. It can also lead through unexplored nodes.
        /// </summary>
        /// <param name="knownBy">The path is only based on what this actor knows. If null, it's the actor of the entity.</param>
        public static NavigationPath GetPath(MovingEntity entity, BlockmapNode from, BlockmapNode to, Actor knownBy = null)
        {
            if (from == null || to == null) return null;
            if (from == to) return null;

            // Don't search everything if it's already clear that the target can't be reached
            knownBy ??= entity.Actor;
            if (!to.IsPassable(entity, knownBy)) return null;

            PriorityQueue<BlockmapNode> openSet = new PriorityQueue<BlockmapNode>(); // Nodes that are queued for searching
            HashSet<BlockmapNode> closedSet = new HashSet<BlockmapNode>(); // Nodes that have already been searched

            Dictionary<BlockmapNode, float> gCosts = new Dictionary<BlockmapNode, float>(); // G-Costs are the accumulated real costs from the source node to any other node
            Dictionary<BlockmapNode, float> fCosts = new Dictionary<BlockmapNode, float>(); // F-Costs are the combined cost (assumed(h) + real(g)) from the source node to any other node
            Dictionary<BlockmapNode, Transition> transitionToNodes = new Dictionary<BlockmapNode, Transition>(); // Stores for each node which transition comes before it to get there the shortest way
            Dictionary<Transition, Transition> transitionToTransitions = new Dictionary<Transition, Transition>(); // Stores for each transition which transition comes before it to get there the shortest way

            float minCostPerTile = GetMinCostPerTile(entity);

            // Initialize start node
            gCosts[from] = 0;
            fCosts[from] = GetMinCost(minCostPerTile, from, to);
            openSet.Enqueue(from, fCosts[from]);  // priority = F cost

            while (openSet.Count > 0)
            {
                // Grab the node with the smallest F cost
                BlockmapNode currentNode = openSet.Dequeue();

                // If it's already in closedSet, it might be a stale entry
                if (closedSet.Contains(currentNode)) continue;

                // If we've reached the goal
                if (currentNode == to)
                {
                    return GetFinalPath(to, transitionToNodes, transitionToTransitions, knownBy);
                }

                closedSet.Add(currentNode);

                // Explore neighbours
                transitionToNodes.TryGetValue(currentNode, out Transition lastTransition);
                foreach (Transition transition in currentNode.GetTransitions(knownBy))
                {
                    BlockmapNode neighbour = transition.To;

                    // Skip any invalid or closed neighbours
                    if (closedSet.Contains(neighbour)) continue;
                    if (!transition.CanPass(entity)) continue;
                    if (lastTransition != null && lastTransition.BlocksNext(transition)) continue;

                    float tentativeGCost = gCosts[currentNode] + GetCCost(transition, entity, knownBy);

                    // If this neighbor has never been visited or we found a cheaper path
                    if (!gCosts.ContainsKey(neighbour) || tentativeGCost < gCosts[neighbour])
                    {
                        gCosts[neighbour] = tentativeGCost;
                        float newF = tentativeGCost + GetMinCost(minCostPerTile, neighbour, to);
                        fCosts[neighbour] = newF;

                        transitionToNodes[neighbour] = transition;
                        if (currentNode != from)
                        {
                            transitionToTransitions[transition] = transitionToNodes[transition.From];
                        }

                        // Enqueue or update priority
                        openSet.Enqueue(neighbour, newF);
                    }
                }
            }

            // Out of tiles -> no path
            Debug.Log($"[Pathfinder] Couldn't find path {from} -> {to} for {entity?.LabelCap} after checking all transitions.");
            return null;
        }

        /// <summary>
        /// Returns the cost of going from any one node to any other for a specified entity when taking the cheapest possible path.
        /// </summary>
        public static float GetPathCost(MovingEntity entity, BlockmapNode from, BlockmapNode to, Actor knownBy = null)
        {
            NavigationPath path = GetPath(entity, from, to, knownBy);
            if (path == null) return float.MaxValue;
            else return path.GetCost(entity);
        }

        /// <summary>
        /// Returns the lowest cost that the path between two nodes could possibly have for the given entity.
        /// </summary>
        public static float GetMinCost(MovingEntity entity, BlockmapNode from, BlockmapNode to) => GetMinCost(GetMinCostPerTile(entity), from, to);

        /// <summary>
        /// Assumed cost of that path. This function is not allowed to overestimate the cost. The real cost must be >= this cost.
        /// </summary>
        private static float GetMinCost(float minCostPerTile, BlockmapNode from, BlockmapNode to)
        {
            return Vector2Int.Distance(from.WorldCoordinates, to.WorldCoordinates) * minCostPerTile;
        }

        /// <summary>
        /// Returns the lowest cost that moving by one tile could possibly have for the given entity.
        /// <br/>If this is too high, A* doesn't always find the cheapest path. If it is too low, it still does but has to check more nodes.
        /// </summary>
        private static float GetMinCostPerTile(MovingEntity entity)
        {
            float walkCost = 1f / entity.WalkingAptitude; // Surfaces can't make it cheaper, since their speed modifier is never above 1
            float swimCost = 1f / (SurfaceDefOf.Water.MovementSpeedModifier * entity.SwimmingAptitude);
            return Mathf.Min(HopTransition.BASE_COST, walkCost, swimCost);
        }

        /// <summary>
        /// Cost of going from one node to another, as far as the given actor knows.
        /// </summary>
        private static float GetCCost(Transition t, MovingEntity e, Actor knownBy)
        {
            return t.GetMovementCost(e, knownBy);
        }

        /// <summary>
        /// Returns the final path to the given target node with all the intermediary steps that have been cached.
        /// </summary>
        private static NavigationPath GetFinalPath(BlockmapNode to, Dictionary<BlockmapNode, Transition> transitionToNodes, Dictionary<Transition, Transition> transitionToTransitions, Actor knownBy)
        {
            List<BlockmapNode> nodes = new List<BlockmapNode>(); // reversed list of traversed nodes
            List<Transition> transitions = new List<Transition>(); // reversed list of traversed transitions

            nodes.Add(to);
            Transition currentTransition = transitionToNodes[to];
            transitions.Add(currentTransition);

            while (transitionToTransitions.ContainsKey(currentTransition))
            {
                nodes.Add(currentTransition.From);
                transitions.Add(transitionToTransitions[currentTransition]);
                currentTransition = transitionToTransitions[currentTransition];
            }
            nodes.Add(currentTransition.From);

            nodes.Reverse();
            transitions.Reverse();

            return new NavigationPath(nodes, transitions, knownBy);
        }

        #endregion

        #region Other useful functions

        /// <summary>
        /// Checks and returns if the given start node has at least the given amount of nodes
        /// available to move around (for the given entity if != null).
        /// <br/>Useful to check if entities are stuck in enclosed or blocked spaces.
        /// </summary>
        /// <param name="onlyWithWayBack">If true, only connections that lead in both directions count. Useful to check if the start node can be reached.</param>
        public static bool HasRoamingArea(BlockmapNode startNode, int numNodes, MovingEntity e = null, bool onlyWithWayBack = false)
        {
            // 1) Get the node where the entity currently stands.
            if (startNode == null) return false;

            // 2) BFS (breadth-first search) initialization
            Queue<BlockmapNode> queue = new Queue<BlockmapNode>();
            HashSet<BlockmapNode> visited = new HashSet<BlockmapNode>();

            queue.Enqueue(startNode);
            visited.Add(startNode);

            // 3) BFS loop
            while (queue.Count > 0)
            {
                BlockmapNode current = queue.Dequeue();

                // Early exit if we've visited enough nodes
                if (visited.Count >= numNodes)
                    return true;

                // Explore neighbors
                foreach (Transition transition in current.Transitions)
                {
                    // The transition must be passable by this entity
                    if (e != null && !transition.CanPass(e)) continue;

                    BlockmapNode neighbour = transition.To;

                    // The neighbor must be passable, and not yet visited
                    if (visited.Contains(neighbour)) continue;
                    if (e != null && !neighbour.IsPassable(e)) continue;
                    if (onlyWithWayBack && !neighbour.TransitionsByTarget.ContainsKey(current)) continue;

                    // Valid
                    visited.Add(neighbour);
                    queue.Enqueue(neighbour);
                }
            }

            // If BFS ends without reaching numNodes, it's not big enough
            return (visited.Count >= numNodes);
        }

        #endregion

        #region Preview

        private const float PATH_PREVIEW_COLOR_CHANGE_LENGTH = 0.02f;
        private static Material PathPreviewMaterial;

        /// <summary>
        /// Shows a path as a line in one color.
        /// </summary>
        public static void ShowPathPreview(LineRenderer line, NavigationPath path, float width, Color color) => ShowPathPreview(line, path, width, color, path.Target, color);

        /// <summary>
        /// Shows a path as a line that changes its color at the given node of the path.
        /// </summary>
        public static void ShowPathPreview(LineRenderer line, NavigationPath path, float width, Color color, BlockmapNode colorChangeNode, Color colorAfterChange)
        {
            if (PathPreviewMaterial == null) PathPreviewMaterial = new Material(Shader.Find("Sprites/Default"));
            line.sharedMaterial = PathPreviewMaterial;
            line.startWidth = width;
            line.endWidth = width;

            // Points
            List<Vector3> points = new List<Vector3>() { path.Nodes[0].MeshCenterWorldPosition };
            int colorChangeIndex = 0;
            for (int i = 0; i < path.Transitions.Count; i++)
            {
                foreach (Vector3 point in path.Transitions[i].GetPreviewPath())
                    if (point != points.Last()) points.Add(point); // Each transition starts where the last one ended

                if (path.Transitions[i].To == colorChangeNode) colorChangeIndex = points.Count - 1;
            }

            // Everything has the same color
            if (colorChangeIndex == 0) color = colorAfterChange;
            if (colorChangeIndex == points.Count - 1) colorAfterChange = color;

            // Colors are only set at points and blend between them, so a second point right after the change is needed for a sharp edge
            if (colorChangeIndex > 0 && colorChangeIndex < points.Count - 1)
                points.Insert(colorChangeIndex + 1, Vector3.MoveTowards(points[colorChangeIndex], points[colorChangeIndex + 1], PATH_PREVIEW_COLOR_CHANGE_LENGTH));

            line.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++) line.SetPosition(i, points[i] + new Vector3(0f, NavmeshVisualizer.TRANSITION_Y_OFFSET, 0f));

            // Colors
            line.colorGradient = GetPathPreviewGradient(points, colorChangeIndex, color, colorAfterChange);
        }

        private static Gradient GetPathPreviewGradient(List<Vector3> points, int colorChangeIndex, Color color, Color colorAfterChange)
        {
            float totalLength = 0f;
            float colorChangeLength = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                totalLength += Vector3.Distance(points[i - 1], points[i]);
                if (i == colorChangeIndex) colorChangeLength = totalLength + PATH_PREVIEW_COLOR_CHANGE_LENGTH / 2f;
            }
            float colorChangeTime = Mathf.Clamp01(colorChangeLength / totalLength);

            Gradient gradient = new Gradient() { mode = GradientMode.Fixed };
            gradient.SetKeys(
                new GradientColorKey[] { new GradientColorKey(color, colorChangeTime), new GradientColorKey(colorAfterChange, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(color.a, colorChangeTime), new GradientAlphaKey(colorAfterChange.a, 1f) });
            return gradient;
        }

        #endregion
    }
}
