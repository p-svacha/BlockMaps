using BlockmapFramework.Profiling;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// The network of all nodes in the world and the transitions between them.
    /// <br/>Decides which transitions exist. Each node holds the ones starting on it.
    /// </summary>
    public class Navmesh
    {
        private World World;

        // Cache
        private Dictionary<(BlockmapNode Node, Direction Side), List<IClimbable>> ClimbUpCache = new();

        public Navmesh(World world)
        {
            World = world;
        }

        #region Update

        /// <summary>
        /// Recreates all transitions starting on the given nodes.
        /// <br/>Each step needs to be done for all nodes before the next one, because it uses the results from the nodes around.
        /// </summary>
        public void Update(List<BlockmapNode> nodes)
        {
            ClimbUpCache.Clear();

            Profiler.Begin("Recalculate Passability");
            foreach (BlockmapNode node in nodes)
            {
                node.RecalculatePassability();
                node.RecalculateMovementSlowdown();
            }
            Profiler.End("Recalculate Passability");

            foreach (BlockmapNode node in nodes) node.ResetTransitions();
            List<BlockmapNode> passableNodes = nodes.Where(n => n.IsPassable()).ToList();

            Profiler.Begin("Straight Transitions");
            foreach (BlockmapNode node in passableNodes) CreateStraightTransitions(node);
            Profiler.End("Straight Transitions");

            Profiler.Begin("Diagonal Transitions");
            foreach (BlockmapNode node in passableNodes) CreateDiagonalTransitions(node);
            Profiler.End("Diagonal Transitions");

            Profiler.Begin("Hop Transitions");
            foreach (BlockmapNode node in passableNodes) CreateHopTransitions(node);
            Profiler.End("Hop Transitions");

            Profiler.Begin("Climb Transitions");
            foreach (BlockmapNode node in passableNodes) CreateClimbTransitions(node);
            Profiler.End("Climb Transitions");
        }

        #endregion

        #region Walk

        /// <summary>
        /// Creates the transitions to all passable nodes next to the given one (N/E/S/W) that connect seamlessly.
        /// </summary>
        private void CreateStraightTransitions(BlockmapNode node)
        {
            foreach (Direction side in HelperFunctions.GetSides()) CreateStraightTransitions(node, side);
        }
        private void CreateStraightTransitions(BlockmapNode node, Direction dir)
        {
            Direction oppositeDir = HelperFunctions.GetOppositeDirection(dir);
            foreach (BlockmapNode adjNode in World.GetAdjacentNodes(node.WorldCoordinates, dir))
            {
                if (!adjNode.IsPassable()) continue;

                // If the way is blocked, the only way through is an interactable entity that can free it
                Comp_Interactable interactable = null;
                int neededState = -1;
                if (!node.IsPassable(dir) || !adjNode.IsPassable(oppositeDir))
                {
                    interactable = GetBlockingInteractable(node, adjNode, dir, out neededState);
                    if (interactable == null) continue;
                }

                if (!node.ShouldConnectToNodeDirectly(adjNode, dir)) continue;

                int maxHeight = Mathf.Min(node.FreeHeadSpace[dir], adjNode.FreeHeadSpace[oppositeDir]);
                if (maxHeight <= 0) continue; // Something else is in the way too

                if (interactable != null) node.AddTransition(new InteractTransition(node, adjNode, dir, maxHeight, interactable, neededState), isWalkTransition: false);
                else node.AddTransition(new AdjacentWalkTransition(node, adjNode, dir, maxHeight), isWalkTransition: true);
            }
        }

        /// <summary>
        /// Returns the interactable entity (like a closed door) that is the only thing blocking the way between two adjacent nodes, and the state it needs to be in so that the way is free.
        /// <br/>Null if there is none or if something else blocks the way too.
        /// </summary>
        private Comp_Interactable GetBlockingInteractable(BlockmapNode from, BlockmapNode to, Direction dir, out int neededState)
        {
            Direction oppositeDir = HelperFunctions.GetOppositeDirection(dir);
            foreach (Entity e in from.Entities.Concat(to.Entities))
            {
                if (e.Interactable == null) continue;

                neededState = e.States.GetStateWithFreeWay(from, to, dir);
                if (neededState == -1) continue;
                if (from.IsSideBlocked(dir, ignoredEntity: e) || to.IsSideBlocked(oppositeDir, ignoredEntity: e)) continue;

                return e.Interactable;
            }

            neededState = -1;
            return null;
        }

        /// <summary>
        /// Creates the diagonal transitions by applying the general rule:
        /// <br/>If the path N>E results in the same node as E>N, then connect NE to that node.
        /// </summary>
        private void CreateDiagonalTransitions(BlockmapNode node)
        {
            CreateDiagonalTransition(node, Direction.NE);
            CreateDiagonalTransition(node, Direction.NW);
            CreateDiagonalTransition(node, Direction.SE);
            CreateDiagonalTransition(node, Direction.SW);
        }
        private void CreateDiagonalTransition(BlockmapNode node, Direction dir)
        {
            if (!node.IsPassable(dir)) return;

            // Get the two nodes that the diagonal passes by
            Direction preDir = HelperFunctions.GetPreviousDirection8(dir);
            Direction postDir = HelperFunctions.GetNextDirection8(dir);
            if (!node.WalkTransitions.TryGetValue(preDir, out Transition toPre)) return;
            if (!node.WalkTransitions.TryGetValue(postDir, out Transition toPost)) return;
            BlockmapNode preNode = toPre.To;
            BlockmapNode postNode = toPost.To;

            // Their corner that touches the diagonal needs to be free
            Direction preNodeCorner = HelperFunctions.GetMirroredCorner(dir, preDir);
            Direction postNodeCorner = HelperFunctions.GetMirroredCorner(dir, postDir);
            if (!preNode.IsPassable(preNodeCorner)) return;
            if (!postNode.IsPassable(postNodeCorner)) return;

            // Both need to lead to the same target node
            if (!preNode.WalkTransitions.TryGetValue(postDir, out Transition preToTarget)) return;
            if (!postNode.WalkTransitions.TryGetValue(preDir, out Transition postToTarget)) return;
            if (preToTarget.To != postToTarget.To) return;
            BlockmapNode targetNode = preToTarget.To;

            // Check if the target node is passable in all relevant directions
            Direction oppositeDir = HelperFunctions.GetOppositeDirection(dir);
            if (!targetNode.IsPassable(HelperFunctions.GetOppositeDirection(preDir))) return;
            if (!targetNode.IsPassable(HelperFunctions.GetOppositeDirection(postDir))) return;
            if (!targetNode.IsPassable(oppositeDir)) return;

            int maxHeight = Mathf.Min(node.MaxPassableHeight[dir], targetNode.MaxPassableHeight[oppositeDir], preNode.FreeHeadSpace[preNodeCorner], postNode.FreeHeadSpace[postNodeCorner]);
            node.AddTransition(new AdjacentWalkTransition(node, targetNode, dir, maxHeight), isWalkTransition: true);
        }

        #endregion

        #region Hop

        private void CreateHopTransitions(BlockmapNode node)
        {
            foreach (Direction side in HelperFunctions.GetSides())
            {
                foreach (BlockmapNode adjNode in World.GetAdjacentNodes(node.WorldCoordinates, side))
                {
                    if (!adjNode.IsPassable()) continue;
                    if (node.WalkTransitions.Any(x => x.Value.To == adjNode)) continue; // Can already walk there

                    for (int entityHeight = 1; entityHeight < Comp_Movement.MaxEntityHeight; entityHeight++)
                    {
                        if (ShouldCreateHopTransition(node, adjNode, side, entityHeight, out HopTransition t)) node.AddTransition(t, isWalkTransition: false);
                    }
                }
            }
        }
        private bool ShouldCreateHopTransition(BlockmapNode from, BlockmapNode to, Direction dir, int entityHeight, out HopTransition t)
        {
            t = null;

            Direction oppositeDir = HelperFunctions.GetOppositeDirection(dir);
            int hopStartAltitude = from.GetMinAltitude(dir); // The altitude where the character takes off
            int hopEndAltitude = to.GetMinAltitude(oppositeDir); // The altitude where character lands

            // Calculate the altitude the entity needs to reach to hop over all obstacles between the nodes for the given entity height
            int hopTopAltitude = Mathf.Max(from.GetMaxAltitude(dir), to.GetMaxAltitude(oppositeDir));
            while (IsBlockedBetween(from, to, dir, hopTopAltitude, entityHeight))
            {
                hopTopAltitude++;

                if (hopTopAltitude - hopStartAltitude > HopTransition.MaxHopUpDistance) return false; // Hop up would be greater than the max allowed height
                if (hopTopAltitude - hopEndAltitude > HopTransition.MaxHopDownDistance) return false; // Hop down would be greater than the max allowed height
            }

            // Calculate up and down distances of the transition
            int hopUpDistance = hopTopAltitude - hopStartAltitude;
            int hopDownDistance = hopTopAltitude - hopEndAltitude;
            if (hopUpDistance > HopTransition.MaxHopUpDistance) return false; // Hop up would be greater than the max allowed height
            if (hopDownDistance > HopTransition.MaxHopDownDistance) return false; // Hop down would be greater than the max allowed height

            // Calculate the max height an entity can have to take this transition
            int maxAllowedEntityHeight = Comp_Movement.MaxEntityHeight;
            for (int i = 1; i < Comp_Movement.MaxEntityHeight + 1; i++)
            {
                if (IsBlockedBetween(from, to, dir, hopTopAltitude + i, height: 1))
                {
                    maxAllowedEntityHeight = i;
                    break;
                }
            }

            // Nodes above also limit the height, since the entity is above both nodes at the top of the hop
            maxAllowedEntityHeight = Mathf.Min(maxAllowedEntityHeight, from.FreeHeadSpace[Direction.None] - hopUpDistance, to.FreeHeadSpace[Direction.None] - hopDownDistance);
            if (maxAllowedEntityHeight < entityHeight) return false; // not enough space for the hop

            t = new HopTransition(from, to, dir, maxAllowedEntityHeight, hopUpDistance, hopDownDistance);
            return true;
        }

        /// <summary>
        /// Returns if something blocks the way between two adjacent nodes, from the given altitude up to the given height above it.
        /// </summary>
        private bool IsBlockedBetween(BlockmapNode from, BlockmapNode to, Direction dir, int minAltitude, int height)
        {
            Direction oppositeDir = HelperFunctions.GetOppositeDirection(dir);
            for (int altitude = minAltitude; altitude < minAltitude + height; altitude++)
            {
                if (World.IsBlocked(new Vector3Int(from.WorldCoordinates.x, altitude, from.WorldCoordinates.y), dir)) return true;
                if (World.IsBlocked(new Vector3Int(to.WorldCoordinates.x, altitude, to.WorldCoordinates.y), oppositeDir)) return true;
            }
            return false;
        }

        #endregion

        #region Climb

        private void CreateClimbTransitions(BlockmapNode node)
        {
            foreach (Direction side in HelperFunctions.GetSides())
            {
                if (!node.IsFlat(side)) continue;

                foreach (BlockmapNode adjNode in World.GetAdjacentNodes(node.WorldCoordinates, side))
                {
                    if (!adjNode.IsPassable()) continue;
                    if (!adjNode.IsFlat(HelperFunctions.GetOppositeDirection(side))) continue;

                    if (ShouldCreateSingleClimbTransition(node, adjNode, side, out SingleClimbTransition single)) node.AddTransition(single, isWalkTransition: false);
                    else if (ShouldCreateDoubleClimbTransition(node, adjNode, side, out DoubleClimbTransition doubleClimb)) node.AddTransition(doubleClimb, isWalkTransition: false);
                }
            }
        }

        /// <summary>
        /// Returns if it's possible to get to an adjacent node on another altitude by climbing either up or down.
        /// </summary>
        private bool ShouldCreateSingleClimbTransition(BlockmapNode from, BlockmapNode to, Direction dir, out SingleClimbTransition t)
        {
            t = null;

            Direction oppositeDir = HelperFunctions.GetOppositeDirection(dir);
            int fromAltitude = from.GetMinAltitude(dir);
            int toAltitude = to.GetMaxAltitude(oppositeDir);
            int climbHeight = Mathf.Abs(toAltitude - fromAltitude);
            if (climbHeight == 0) return false;

            // The climb is always on the lower node
            bool isAscend = toAltitude > fromAltitude;
            BlockmapNode lowerNode = isAscend ? from : to;
            BlockmapNode higherNode = isAscend ? to : from;
            Direction climbSide = isAscend ? dir : oppositeDir;
            if (lowerNode.FreeHeadSpace[Direction.None] <= climbHeight) return false; // A node above is blocking the climb
            if (!higherNode.IsPassable(HelperFunctions.GetOppositeDirection(climbSide))) return false; // Something is in the way at the top

            List<IClimbable> climb = GetClimbUp(lowerNode, climbSide);
            if (climb.Count != climbHeight) return false;

            // Calculate the max height an entity can have at the top of the climb
            Dictionary<Direction, int> headspaceAtTop = World.GetFreeHeadspace(new Vector3Int(lowerNode.WorldCoordinates.x, Mathf.Max(fromAltitude, toAltitude), lowerNode.WorldCoordinates.y));
            int maxHeight = Mathf.Min(headspaceAtTop[Direction.None], headspaceAtTop[climbSide], higherNode.FreeHeadSpace[HelperFunctions.GetOppositeDirection(climbSide)]);

            if (!isAscend) climb = Enumerable.Reverse(climb).ToList(); // Climbing down starts at the top
            t = new SingleClimbTransition(from, to, dir, climb, maxHeight);
            return true;
        }

        /// <summary>
        /// Returns if it's possible to get to an adjacent node by climbing up and down again over something between them.
        /// </summary>
        private bool ShouldCreateDoubleClimbTransition(BlockmapNode from, BlockmapNode to, Direction dir, out DoubleClimbTransition t)
        {
            t = null;

            Direction oppositeDir = HelperFunctions.GetOppositeDirection(dir);
            List<IClimbable> climbUp = GetClimbUp(from, dir);
            List<IClimbable> climbDown = GetClimbUp(to, oppositeDir);
            if (climbUp.Count == 0 || climbDown.Count == 0) return false;

            // Both climbs need to end at the same altitude
            int climbTopAltitude = from.GetMinAltitude(dir) + climbUp.Count;
            if (climbTopAltitude - climbDown.Count != to.GetMaxAltitude(oppositeDir)) return false;

            // Calculate the max height an entity can have at the top of the climb
            int headspaceFrom = World.GetFreeHeadspace(new Vector3Int(from.WorldCoordinates.x, climbTopAltitude, from.WorldCoordinates.y))[dir];
            int headspaceTo = World.GetFreeHeadspace(new Vector3Int(to.WorldCoordinates.x, climbTopAltitude, to.WorldCoordinates.y))[oppositeDir];
            int maxHeight = Mathf.Min(headspaceFrom, headspaceTo);
            if (maxHeight < 1) return false; // not enough headspace

            t = new DoubleClimbTransition(from, to, dir, climbUp, climbDown, maxHeight);
            return true;
        }

        /// <summary>
        /// Returns everything that needs to be climbed when going up from a node on the given side, one element per altitude level from bottom to top.
        /// <br/>Empty if there is nothing to climb or if a part of it is unclimbable. The list is shared, so never change it.
        /// </summary>
        private List<IClimbable> GetClimbUp(BlockmapNode node, Direction side)
        {
            if (ClimbUpCache.TryGetValue((node, side), out List<IClimbable> cachedClimb)) return cachedClimb;

            List<IClimbable> climb = new List<IClimbable>();
            int currentAltitude = node.GetMinAltitude(side);
            IClimbable nextPiece = World.GetClimbable(new Vector3Int(node.WorldCoordinates.x, currentAltitude, node.WorldCoordinates.y), side);
            while (nextPiece != null)
            {
                if (!nextPiece.IsClimbable)
                {
                    climb.Clear(); // No climb possible because of unclimbable piece
                    break;
                }

                climb.Add(nextPiece);
                currentAltitude++;
                nextPiece = World.GetClimbable(new Vector3Int(node.WorldCoordinates.x, currentAltitude, node.WorldCoordinates.y), side);
            }

            ClimbUpCache.Add((node, side), climb);
            return climb;
        }

        #endregion
    }
}
