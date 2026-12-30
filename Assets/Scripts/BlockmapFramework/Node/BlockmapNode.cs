using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Represents a specific location on the worldmap, where entities can be located on.
    /// <br/> A BlockmapNode is on one specific world coordinate but can have different heights for its corners.
    /// <br/> BlockmapNodes can have a rendered representation in the world but don't have to.
    /// <br/> Used for pathfinding.
    /// </summary>
    public abstract class BlockmapNode : WorldDatabaseObject, IVisionTarget, ISaveAndLoadable
    {
        public const float TRAVERSAL_COST_MODIFIER_PER_ALTITUDE_UPWARDS = 0.2f; // The cost of traversing rises by this % per altitude going up.
        public const float TRAVERSAL_COST_MODIFIER_PER_ALTITUDE_DOWNWARDS = -0.1f; // The cost of traversing rises by this % per altitude going down.

        /// <summary>
        /// Unique identifier of the node.
        /// </summary>
        private int id;
        public override int Id => id;

        /// <summary>
        /// The surface that defines many gameplay behaviours of this node.
        /// </summary>
        public SurfaceDef SurfaceDef;

        /// <summary>
        /// Altitude of the 4 corners of the node: {SW, SE, NE, NW}
        /// </summary>
        public Dictionary<Direction, int> Altitude;

        /// <summary>
        /// Lowest altitude of this node.
        /// </summary>
        public int BaseAltitude { get; private set; }
        public float BaseWorldAltitude => BaseAltitude * World.NodeHeight;

        /// <summary>
        /// Highest altitude of this node.
        /// </summary>
        public int MaxAltitude { get; private set; }
        public float MaxWorldAltitude => MaxAltitude * World.NodeHeight;

        /// <summary>
        /// Shape is a string that stores for each corner (SW, SE, NE, NW) if it is raised (1) or equal the base altitude of the node (0).
        /// <br/> For example "1001" is a west-facing up-slope.
        /// </summary>
        public string Shape { get; protected set; }

        /// <summary>
        /// How steep the slope of this node is. Equals the maximum altitude difference between two adjacent corners.
        /// </summary>
        public int Steepness { get; protected set; }

        /// <summary>
        /// The room that this node is part of its floor.
        /// </summary>
        public Room Room { get; private set; }

        /// <summary>
        /// What tags this node has. Can be anything and be used for anything. Often set by world generators to mark specific nodes/areas.
        /// </summary>
        public HashSet<string> Tags;

        /// <summary>
        /// Shapes with the format "1010" or "0101" have two possible variants (center high or center low). This flag decides which variant is used in that case.
        /// </summary>
        public bool LastHeightChangeWasIncrease;

        // Node attributes
        public World World { get; private set; }
        public Chunk Chunk { get; private set; }
        public Vector2Int WorldCoordinates;
        public Vector2 WorldCenter2D => WorldCoordinates + new Vector2(0.5f, 0.5f);
        public Vector2Int LocalCoordinates;
        public abstract NodeType Type { get; }

        /// <summary>
        /// Flag if entities can be placed on top of nodes of this type.
        /// </summary>
        public abstract bool SupportsEntities { get; }

        /// <summary>
        /// List containing all transitions starting on this node
        /// </summary>
        public List<Transition> Transitions { get; private set; }
        /// <summary>
        /// All transition going out from this node to other nodes grouped by target node.
        /// </summary>
        public Dictionary<BlockmapNode, List<Transition>> TransitionsByTarget { get; private set; }
        /// <summary>
        /// All transitions going out from this node to adjacent nodes (in all 8 directions) that can be reached with normal walking in that direction.
        /// </summary>
        public Dictionary<Direction, Transition> WalkTransitions { get; private set; }

        /// <summary>
        /// Dictionary containing the values of what the maximum height for an entity is so it can still pass through this node in the given direction.
        /// <br/> Also includes Direction.None for the maximum height of something just standing on this node. This value is not affected by walls, fences, etc.
        /// <br/>Should be recalculated whenever something near the nodes changes.
        /// </summary>
        public Dictionary<Direction, int> MaxPassableHeight { get; private set; }

        /// <summary>
        /// Dictionary containing the amount of free head space on each direction. Free head space is calculated by checking the first node or wall (only on sides/corners) above this node that blocks the way.
        /// <br/> Climbables directly on this node are ignored for this value.
        /// </summary>
        public Dictionary<Direction, int> FreeHeadSpace { get; private set; }

        // Things on this node
        public HashSet<Entity> Entities = new HashSet<Entity>();
        public Dictionary<Direction, Fence> Fences = new Dictionary<Direction, Fence>();
        public List<Zone> Zones = new List<Zone>();

        /// <summary>
        /// Ladders that come from this node
        /// </summary>
        public Dictionary<Direction, Ladder> SourceLadders = new Dictionary<Direction, Ladder>();
        /// <summary>
        /// Ladders that lead to this node
        /// </summary>
        public Dictionary<Direction, Ladder> TargetLadders = new Dictionary<Direction, Ladder>();

        /// <summary>
        /// The mesh in the world that this node is drawn on.
        /// </summary>
        public ChunkMesh Mesh { get; private set; }

        // Cache
        private Dictionary<Direction, List<IClimbable>> ClimbUpCache = new Dictionary<Direction, List<IClimbable>>();


        #region Initialize

        /// <summary>
        /// Default constructor used for loading through reflection.
        /// </summary>
        protected BlockmapNode() { }

        /// <summary>
        /// Constructor used when creating new node at runtime.
        /// </summary>
        protected BlockmapNode(World world, Chunk chunk, int id, Vector2Int localCoordinates, Dictionary<Direction, int> height, SurfaceDef surfaceDef)
        {
            if (surfaceDef == null) throw new System.Exception("SurfaceDef is null");

            World = world;
            Chunk = chunk;
            this.id = id;
            LocalCoordinates = new Vector2Int(localCoordinates.x, localCoordinates.y);
            WorldCoordinates = chunk.GetWorldCoordinates(LocalCoordinates);
            
            Altitude = height;
            SurfaceDef = surfaceDef;

            Tags = new HashSet<string>();

            Init();
        }

        public override void PostLoad()
        {
            Chunk = World.GetChunk(WorldCoordinates);
            World.RegisterNode(this, registerInWorld: false);

            Init();
        }

        /// <summary>
        /// Gets called after this Entity got instantiated, either through being spawned or when being loaded.
        /// </summary>
        public void Init()
        {
            RecalculateShape();
            Transitions = new List<Transition>();
            TransitionsByTarget = new Dictionary<BlockmapNode, List<Transition>>();
            WalkTransitions = new Dictionary<Direction, Transition>();

            FreeHeadSpace = new Dictionary<Direction, int>();
            foreach (Direction dir in HelperFunctions.GetAllDirections9()) FreeHeadSpace.Add(dir, 0);
            MaxPassableHeight = new Dictionary<Direction, int>();
            foreach (Direction dir in HelperFunctions.GetAllDirections9()) MaxPassableHeight.Add(dir, 0);
        }

        /// <summary>
        /// Calculates the base height, relative heights and shape according th this nodes heights.
        /// </summary>
        public virtual void RecalculateShape()
        {
            BaseAltitude = Altitude.Values.Min();
            MaxAltitude = Altitude.Values.Max();
            Shape = GetShape(Altitude);
            Steepness = GetSteepness(Altitude);

            RecalculateShapeCenterWorldPosition();
        }

        protected string GetShape(Dictionary<Direction, int> altitude)
        {
            int baseAlt = altitude.Values.Min();
            string binaryShape = "";
            foreach (Direction dir in HelperFunctions.GetCorners())
            {
                if (altitude[dir] == baseAlt) binaryShape += "0";
                else binaryShape += "1";
            }
            return binaryShape;
        }
        protected int GetSteepness(Dictionary<Direction, int> altitude)
        {
            return Mathf.Max(
                Mathf.Abs(altitude[Direction.SE] - altitude[Direction.SW]),
                Mathf.Abs(altitude[Direction.SW] - altitude[Direction.NW]),
                Mathf.Abs(altitude[Direction.NW] - altitude[Direction.NE]),
                Mathf.Abs(altitude[Direction.NE] - altitude[Direction.SE])
            );
        }

        #endregion

        #region Navmesh Transitions
        //
        // ************* TRANSITIONS *************
        // 
        // When the navmesh of an area gets updated, a specific order needs to be followed.
        // Each step needs to be executed for ALL affected nodes before the next step can be executed for ALL affected nodes:
        // 1. RecalcuatePassability()
        // 2. ResetTransitions()
        // 3. SetStraightAdjacentTransitions()
        // 4. SetDiagonalAdjacentTransitions()
        // 5. SetClimbTransitions()



        /// <summary>
        /// Returns the cheapest transition for the given entity to get from this node to the specified target node.
        /// <br/>Returns null if no transition to the target node exists.
        /// </summary>
        public Transition GetCheapestTransition(MovingEntity entity, BlockmapNode target)
        {
            Transition cheapestTransition = null;
            float cheapestCost = float.MaxValue;
            foreach(Transition t in TransitionsByTarget[target])
            {
                float cost = t.GetMovementCost(entity);
                if(cost < cheapestCost)
                {
                    cheapestCost = cost;
                    cheapestTransition = t;
                }
            }
            return cheapestTransition;
        }

        /// <summary>
        /// Clears all transitions of this node.
        /// </summary>
        public void ResetTransitions()
        {
            Transitions.Clear();
            TransitionsByTarget.Clear();
            WalkTransitions.Clear();
            ClimbUpCache.Clear();
        }

        /// <summary>
        /// All transitions should be added through this function.
        /// </summary>
        private void AddTransition(Transition t, bool isWalkTransition)
        {
            Transitions.Add(t);
            if (TransitionsByTarget.ContainsKey(t.To)) TransitionsByTarget[t.To].Add(t);
            else TransitionsByTarget.Add(t.To, new List<Transition>() { t });

            if (isWalkTransition) WalkTransitions.Add(t.Direction, t);
        }

        /// <summary>
        /// Recalculates the maximum height an entity is allowed to have so it can still pass through this node for all directions.
        /// </summary>
        public void RecalculatePassability()
        {
            foreach (Direction corner in HelperFunctions.GetCorners()) MaxPassableHeight[corner] = -1;

            // Get free head space for all directions
            RecalculateFreeHeadSpace();

            if (SurfaceDef == SurfaceDefOf.Void) return;

            // Assign general/center headspace first (ignores all walls/fences/etc)
            MaxPassableHeight[Direction.None] = FreeHeadSpace[Direction.None];

            // Check sides first (since they can also block corners in some cases)
            foreach (Direction side in HelperFunctions.GetSides())
            {
                // Check if the side is blocked by a climbable. If yes, set maxheight for this side and its corners to 0
                if (IsSideBlocked(side))
                {
                    MaxPassableHeight[side] = 0;
                    foreach (Direction corner in HelperFunctions.GetAffectedCorners(side))
                    {
                        MaxPassableHeight[corner] = 0;
                    }
                    continue;
                }

                // If side is not blocked, calculate the free head space on this side.
                MaxPassableHeight[side] = FreeHeadSpace[side];
            }

            // Check corners
            foreach (Direction corner in HelperFunctions.GetCorners())
            {
                // Check if the corner has already been set by the side
                if (MaxPassableHeight[corner] != -1) continue;

                // Check if there is something right on the corner blocking it
                if (IsCornerBlocked(corner))
                {
                    MaxPassableHeight[corner] = 0;
                    continue;
                }

                // If corner is not blocked, calculate the free headspace for all relevant sides and corners and take the minimum out of all of them.
                // This includes the corner itself and the two affected sides on the same node.
                int selfCornerHeadspace = FreeHeadSpace[corner];
                int prevSideHeadspace = MaxPassableHeight[HelperFunctions.GetPreviousDirection8(corner)];
                int nextSideHeadspace = MaxPassableHeight[HelperFunctions.GetNextDirection8(corner)];

                MaxPassableHeight[corner] = Mathf.Min(selfCornerHeadspace, prevSideHeadspace, nextSideHeadspace);
            }
        }

        /// <summary>
        /// Recalculates the free head space for all directions. Free headspace refers to the amount of cells that are unblocked by nodes/walls ABOVE this node.
        /// </summary>
        private void RecalculateFreeHeadSpace()
        {
            foreach (Direction dir in HelperFunctions.GetAllDirections9()) FreeHeadSpace[dir] = World.MAX_ALTITUDE;
            if (SurfaceDef == SurfaceDefOf.Void) return;

            List<BlockmapNode> nodesAbove = World.GetNodes(WorldCoordinates, BaseAltitude, World.MAX_ALTITUDE);
            List<Wall> wallsOnCoordinate = World.GetWalls(WorldCoordinates);

            // 1. Check corners from nodes above (these block corners, side and center)
            foreach (BlockmapNode node in nodesAbove)
            {
                if (node == this) continue;
                if (!node.SupportsEntities) continue;
                if (IsAbove(node)) continue;

                foreach (Direction corner in HelperFunctions.GetCorners())
                {
                    int diff = node.GetUndersideAltitude(corner) - Altitude[corner];
                    if (diff < FreeHeadSpace[corner]) FreeHeadSpace[corner] = diff;

                    Direction prevDir = HelperFunctions.GetPreviousDirection8(corner);
                    Direction nextDir = HelperFunctions.GetNextDirection8(corner);
                    if (diff < FreeHeadSpace[prevDir]) FreeHeadSpace[prevDir] = diff;
                    if (diff < FreeHeadSpace[nextDir]) FreeHeadSpace[nextDir] = diff;
                }
            }

            // 1b. Center headspace is only affected by nodes above
            FreeHeadSpace[Direction.None] = Mathf.Min(FreeHeadSpace[Direction.NW], FreeHeadSpace[Direction.NE], FreeHeadSpace[Direction.SW], FreeHeadSpace[Direction.SE]);

            // 2. Check side walls above (these block sides and corners)
            foreach (Direction side in HelperFunctions.GetSides())
            {
                int sideMinAltitude = GetMinAltitude(side);
                int sideMaxAltitude = GetMaxAltitude(side);
                foreach (Wall wall in wallsOnCoordinate)
                {
                    if (wall.Side != side) continue; // Wall is not on this side
                    if (wall.MaxAltitude < sideMinAltitude) continue; // Wall is below node

                    int diff = wall.MaxAltitude - sideMaxAltitude;

                    if (diff < FreeHeadSpace[side]) FreeHeadSpace[side] = diff;

                    // Also blocks corners
                    Direction prevDir = HelperFunctions.GetPreviousDirection8(side);
                    if (diff < FreeHeadSpace[prevDir]) FreeHeadSpace[prevDir] = diff;

                    Direction nextDir = HelperFunctions.GetNextDirection8(side);
                    if (diff < FreeHeadSpace[nextDir]) FreeHeadSpace[nextDir] = diff;
                }
            }

            // 3. Check corner walls (these only block corners)
            foreach (Direction corner in HelperFunctions.GetCorners())
            {
                int nodeAltitde = Altitude[corner];
                foreach (Wall wall in wallsOnCoordinate)
                {
                    if (wall.Side != corner) continue; // Wall is not on this corner
                    if (wall.MaxAltitude < nodeAltitde) continue; // Wall is below node

                    int diff = wall.MaxAltitude - nodeAltitde;

                    if (diff < FreeHeadSpace[corner]) FreeHeadSpace[corner] = diff;
                }
            }
        }

        /// <summary>
        /// Updates the straight neighbours by applying the general rule:
        /// If there is an adjacent passable node in the direction with matching heights, connect it as a neighbour.
        /// </summary>
        public void SetStraightAdjacentTransitions()
        {
            if (!IsPassable()) return;
            SetStraightAdjacentTransition(Direction.N);
            SetStraightAdjacentTransition(Direction.E);
            SetStraightAdjacentTransition(Direction.S);
            SetStraightAdjacentTransition(Direction.W);
        }
        /// <summary>
        /// Sets transitions to nodes that are adjacent in the directions N,E,S,W by checking if they connect seamlessly.
        /// </summary>
        private void SetStraightAdjacentTransition(Direction dir)
        {
            Direction oppositeDir = HelperFunctions.GetOppositeDirection(dir);
            List<BlockmapNode> adjNodes = World.GetAdjacentNodes(WorldCoordinates, dir);
            foreach (BlockmapNode adjNode in adjNodes)
            {
                if (!adjNode.IsPassable()) continue;

                // If the way is blocked, the only way through is an interactable entity that can free it
                Comp_Interactable interactable = null;
                int neededState = -1;
                if (!IsPassable(dir) || !adjNode.IsPassable(oppositeDir))
                {
                    interactable = GetBlockingInteractable(adjNode, dir, out neededState);
                    if (interactable == null) continue;
                }

                if (ShouldConnectToNodeDirectly(adjNode, dir)) // Connect to node directly
                {
                    int maxHeight = Mathf.Min(FreeHeadSpace[dir], adjNode.FreeHeadSpace[oppositeDir]);
                    if (maxHeight <= 0) continue; // Something else is in the way too

                    if (interactable != null) AddTransition(new InteractTransition(this, adjNode, dir, maxHeight, interactable, neededState), isWalkTransition: false);
                    else AddTransition(new AdjacentWalkTransition(this, adjNode, dir, maxHeight), isWalkTransition: true);
                }
            }
        }
        /// <summary>
        /// Returns the interactable entity (like a closed door) that is the only thing blocking the way to the given node (that is adjacent in the given direction), and the state it needs to be in so that the way is free.
        /// <br/>Null if there is none or if something else blocks the way too.
        /// </summary>
        private Comp_Interactable GetBlockingInteractable(BlockmapNode adjNode, Direction dir, out int neededState)
        {
            Direction oppositeDir = HelperFunctions.GetOppositeDirection(dir);
            foreach (Entity e in Entities.Concat(adjNode.Entities))
            {
                if (e.Interactable == null) continue;

                neededState = e.States.GetStateWithFreeWay(this, adjNode, dir);
                if (neededState == -1) continue;
                if (IsSideBlocked(dir, ignoredEntity: e) || adjNode.IsSideBlocked(oppositeDir, ignoredEntity: e)) continue;

                return e.Interactable;
            }

            neededState = -1;
            return null;
        }
        /// <summary>
        /// Returns if this node should be directly connected to the given node (that is adjacent in the given direction)
        /// </summary>
        protected virtual bool ShouldConnectToNodeDirectly(BlockmapNode adjNode, Direction dir)
        {
            if (!World.DoAdjacentHeightsMatch(this, adjNode, dir)) return false;
            return true;
        }

        /// <summary>
        /// Updates diagonal neighbours by applying the genereal rule:
        /// If the path N>E results in the same node as E>N, then connect NE to that node
        /// </summary>
        public void SetDiagonalAdjacentTransitions()
        {
            if (!IsPassable()) return;
            SetDiagonalAdjacentTransition(Direction.NE);
            SetDiagonalAdjacentTransition(Direction.NW);
            SetDiagonalAdjacentTransition(Direction.SE);
            SetDiagonalAdjacentTransition(Direction.SW);
        }
        private void SetDiagonalAdjacentTransition(Direction dir)
        {
            if (!IsPassable(dir)) return;

            Direction preDirection = HelperFunctions.GetPreviousDirection8(dir);
            Direction postDirection = HelperFunctions.GetNextDirection8(dir);
            BlockmapNode sideConnectedNodePre = WalkTransitions.ContainsKey(preDirection) ? WalkTransitions[preDirection].To : null;
            BlockmapNode sideConnectedNodePost = WalkTransitions.ContainsKey(postDirection) ? WalkTransitions[postDirection].To : null;

            if (sideConnectedNodePre == null) return;
            if (sideConnectedNodePost == null) return;
            Direction sideConnectedNodePreDir = HelperFunctions.GetMirroredCorner(dir, preDirection);
            Direction sideConnectedNodeostDir = HelperFunctions.GetMirroredCorner(dir, postDirection);
            if (!sideConnectedNodePre.IsPassable(sideConnectedNodePreDir)) return;
            if (!sideConnectedNodePost.IsPassable(sideConnectedNodeostDir)) return;

            // Check if the path N>E results in the same node as E>N - prerequisite to connect diagonal nodes (N & E are examples)
            if (sideConnectedNodePre.WalkTransitions.ContainsKey(postDirection) && sideConnectedNodePost.WalkTransitions.ContainsKey(preDirection) &&
                sideConnectedNodePre.WalkTransitions[postDirection].To == sideConnectedNodePost.WalkTransitions[preDirection].To)
            {
                // We have a target node
                BlockmapNode targetNode = sideConnectedNodePre.WalkTransitions[postDirection].To;
                bool canConnect = true;

                // Check if the target node is passable in all relevant directions
                if (!targetNode.IsPassable(HelperFunctions.GetOppositeDirection(preDirection))) canConnect = false;
                if (!targetNode.IsPassable(HelperFunctions.GetOppositeDirection(postDirection))) canConnect = false;
                if (!targetNode.IsPassable(HelperFunctions.GetOppositeDirection(dir))) canConnect = false;

                // Check maximum headspace on the 2 adjacent cells between From and To
                int sideConnectedNodePreHeadspace = sideConnectedNodePre.FreeHeadSpace[sideConnectedNodePreDir];
                int sideConnectedNodePostHeadspace = sideConnectedNodePost.FreeHeadSpace[sideConnectedNodeostDir];

                int maxAllowedHeight = Mathf.Min(FreeHeadSpace[dir], targetNode.FreeHeadSpace[HelperFunctions.GetOppositeDirection(dir)], sideConnectedNodePreHeadspace, sideConnectedNodePostHeadspace);

                if (canConnect)
                {
                    AdjacentWalkTransition t = new AdjacentWalkTransition(this, targetNode, dir, maxAllowedHeight);
                    AddTransition(t, isWalkTransition: true);
                }
            }
        }

        public void SetHopTransitions()
        {
            if (!IsPassable()) return;
            SetHopTransition(Direction.N);
            SetHopTransition(Direction.E);
            SetHopTransition(Direction.S);
            SetHopTransition(Direction.W);
        }
        private void SetHopTransition(Direction dir)
        {
            Direction oppositeDir = HelperFunctions.GetOppositeDirection(dir);
            List<BlockmapNode> adjNodes = World.GetAdjacentNodes(WorldCoordinates, dir);
            foreach (BlockmapNode adjNode in adjNodes)
            {
                if (!adjNode.IsPassable()) continue;

                for (int i = 1; i < Comp_Movement.MaxEntityHeight; i++)
                {
                    if (ShouldCreateHopTransition(adjNode, dir, i, out HopTransition t))
                    {
                        AddTransition(t, isWalkTransition: false);
                    }
                }
            }
        }
        private bool ShouldCreateHopTransition(BlockmapNode to, Direction dir, int entityHeight, out HopTransition t)
        {
            t = null;
            if (WalkTransitions.Any(x => x.Value.To == to)) return false; // Can already walk there

            Direction oppositeDir = HelperFunctions.GetOppositeDirection(dir);
            int hopStartAltitude = GetMinAltitude(dir); // The altitude where the character takes off
            int hopEndAltitude = to.GetMinAltitude(oppositeDir); // The altitude where character lands

            // Calculate the altitude the entity needs to reach to hop over all obstacles between the nodes for the given entity height
            int baseHopTopAltitudeThis = GetMaxAltitude(dir);
            int baseHopTopAltitudeAdj = to.GetMaxAltitude(oppositeDir);
            int hopTopAltitude = Mathf.Max(baseHopTopAltitudeThis, baseHopTopAltitudeAdj);

            bool checkIfAltitudeBlocked = true;
            while(checkIfAltitudeBlocked)
            {
                bool isBlocked = false;
                for(int i = 0; i < entityHeight; i++)
                {
                    int altitudeToCheck = hopTopAltitude + i;
                    bool isAltitudeBlocked = World.IsBlocked(new Vector3Int(WorldCoordinates.x, altitudeToCheck, WorldCoordinates.y), dir) || World.IsBlocked(new Vector3Int(to.WorldCoordinates.x, altitudeToCheck, to.WorldCoordinates.y), oppositeDir);
                    if(isAltitudeBlocked)
                    {
                        isBlocked = true;
                        break;
                    }
                }

                if (isBlocked)
                {
                    hopTopAltitude++;

                    if (hopTopAltitude - hopStartAltitude > HopTransition.MaxHopUpDistance) return false; // Hop up would be greater than the max allowed height
                    if (hopTopAltitude - hopEndAltitude > HopTransition.MaxHopDownDistance) return false; // Hop down would be greater than the max allowed height
                }
                else checkIfAltitudeBlocked = false;
            }

            // Calculate the max height an entity can have to take this transition
            int maxAllowedEntityHeight = Comp_Movement.MaxEntityHeight;
            for(int i = 1; i < Comp_Movement.MaxEntityHeight + 1; i++)
            {
                int altitudeToCheck = hopTopAltitude + i;
                bool isBlocked = World.IsBlocked(new Vector3Int(WorldCoordinates.x, altitudeToCheck, WorldCoordinates.y), dir) || World.IsBlocked(new Vector3Int(to.WorldCoordinates.x, altitudeToCheck, to.WorldCoordinates.y), oppositeDir);
                if(isBlocked)
                {
                    maxAllowedEntityHeight = i;
                    break;
                }
            }

            // Calculate up and down distances of the transition
            int hopUpDistance = hopTopAltitude - hopStartAltitude;
            int hopDownDistance = hopTopAltitude - hopEndAltitude;

            if (hopUpDistance > HopTransition.MaxHopUpDistance) return false; // Hop up would be greater than the max allowed height
            if (hopDownDistance > HopTransition.MaxHopDownDistance) return false; // Hop down would be greater than the max allowed height

            // Nodes above also limit the height, since the entity is above both nodes at the top of the hop
            maxAllowedEntityHeight = Mathf.Min(maxAllowedEntityHeight, FreeHeadSpace[Direction.None] - hopUpDistance, to.FreeHeadSpace[Direction.None] - hopDownDistance);
            if (maxAllowedEntityHeight < entityHeight) return false; // not enough space for the hop

            t = new HopTransition(this, to, dir, maxAllowedEntityHeight, hopUpDistance, hopDownDistance);
            return true;
        }

        public void SetClimbTransitions()
        {
            if (!IsPassable()) return;
            SetClimbTransition(Direction.N);
            SetClimbTransition(Direction.E);
            SetClimbTransition(Direction.S);
            SetClimbTransition(Direction.W);
        }
        private void SetClimbTransition(Direction dir)
        {
            if (!IsFlat(dir)) return;

            List<BlockmapNode> adjNodes = World.GetAdjacentNodes(WorldCoordinates, dir);
            foreach (BlockmapNode adjNode in adjNodes)
            {
                if (!adjNode.IsPassable()) continue;
                if (!adjNode.IsFlat(HelperFunctions.GetOppositeDirection(dir))) continue;

                if (ShouldCreateSingleClimbTransition(adjNode, dir, out List<IClimbable> climbList, out int maxHeightSingle))
                {
                    SingleClimbTransition t = new SingleClimbTransition(this, adjNode, dir, climbList, maxHeightSingle);
                    AddTransition(t, isWalkTransition: false);
                }
                else if(ShouldCreateDoubleClimbTransition(adjNode, dir, out List<IClimbable> climpUp, out List<IClimbable> climbDown, out int maxHeightDouble))
                {
                    DoubleClimbTransition t = new DoubleClimbTransition(this, adjNode, dir, climpUp, climbDown, maxHeightDouble);
                    AddTransition(t, isWalkTransition: false);
                }
            }
        }

        /// <summary>
        /// Returns if SingleClimbTransition should be created between a particular node and another node that is adjacent and higher.
        /// </summary>
        private bool ShouldCreateSingleClimbTransition(BlockmapNode to, Direction dir, out List<IClimbable> climb, out int maxTransitionHeight)
        {
            climb = new List<IClimbable>();
            maxTransitionHeight = 0;

            // Calculate some important values
            Direction oppositeDir = HelperFunctions.GetOppositeDirection(dir);
            int fromAltitude = GetMinAltitude(dir);
            int toAltitude = to.GetMaxAltitude(oppositeDir);
            int climbHeight = toAltitude - fromAltitude;

            if (climbHeight > 0)
            {
                if (FreeHeadSpace[Direction.None] <= climbHeight) return false; // A node above is blocking the climb

                climb = GetClimbUp(dir);

                int climbTopAltitude = toAltitude;
                int freeHeadspaceFrom = World.GetFreeHeadspace(new Vector3Int(WorldCoordinates.x, climbTopAltitude, WorldCoordinates.y)).Where(x => x.Key == Direction.None || x.Key == dir).Min(x => x.Value);
                int freeHeadSpaceTo = to.FreeHeadSpace[oppositeDir];
                maxTransitionHeight = Mathf.Min(freeHeadspaceFrom, freeHeadSpaceTo);

                return climb.Count == Mathf.Abs(climbHeight);
            }
            if (climbHeight < 0)
            {
                if (to.FreeHeadSpace[Direction.None] <= Mathf.Abs(climbHeight)) return false; // A node above is blocking the climb

                climb = to.GetClimbUp(oppositeDir);
                climb.Reverse();

                int climbTopAltitude = fromAltitude;
                int freeHeadspaceFrom = FreeHeadSpace[dir];
                int freeHeadSpaceTo = World.GetFreeHeadspace(new Vector3Int(to.WorldCoordinates.x, climbTopAltitude, to.WorldCoordinates.y)).Where(x => x.Key == Direction.None || x.Key == oppositeDir).Min(x => x.Value);
                maxTransitionHeight = Mathf.Min(freeHeadspaceFrom, freeHeadSpaceTo);

                return climb.Count == Mathf.Abs(climbHeight);
            }
            return false;
        }

        private bool ShouldCreateDoubleClimbTransition(BlockmapNode to, Direction dir, out List<IClimbable> climbUp, out List<IClimbable> climbDown, out int maxTransitionHeight)
        {
            climbUp = new List<IClimbable>();
            climbDown = new List<IClimbable>();
            maxTransitionHeight = 0;

            // Calculate some important values
            Direction oppositeDir = HelperFunctions.GetOppositeDirection(dir);
            int fromAltitude = GetMinAltitude(dir);
            int toAltitude = to.GetMaxAltitude(oppositeDir);

            climbUp = GetClimbUp(dir);
            climbDown = to.GetClimbUp(oppositeDir);
            climbDown.Reverse();

            int climbTopAltitude = fromAltitude + climbUp.Count;
            int freeHeadSpaceClimbUp = World.GetFreeHeadspace(new Vector3Int(WorldCoordinates.x, climbTopAltitude, WorldCoordinates.y))[dir];
            int freeHeadSpaceClimbDown = World.GetFreeHeadspace(new Vector3Int(to.WorldCoordinates.x, climbTopAltitude, to.WorldCoordinates.y))[oppositeDir];
            maxTransitionHeight = Mathf.Min(freeHeadSpaceClimbUp, freeHeadSpaceClimbDown);

            if (climbUp.Count == 0 || climbDown.Count == 0) return false; // climb up and down doesn't match up
            if (maxTransitionHeight < 1) return false; // not enough headspace

            return (fromAltitude + climbUp.Count - climbDown.Count) == toAltitude;
        }

        /// <summary>
        /// Returns the whole climb when trying to climb up from this node in a given side direction as an IClimbable-List, where each element represents the climbable for one altitude level.
        /// </summary>
        private List<IClimbable> GetClimbUp(Direction dir)
        {
            // Cache
            if (ClimbUpCache.TryGetValue(dir, out List<IClimbable> cachedClimb)) return cachedClimb;

            // Validation
            if (!HelperFunctions.GetSides().Contains(dir)) throw new System.Exception("A climb can only happen in a side direction (N/E/S/W)");

            // Set some important values
            List<IClimbable> climb = new List<IClimbable>();
            int currentAltitude = GetMinAltitude(dir);

            IClimbable nextClimbingPiece = World.GetClimbable(new Vector3Int(WorldCoordinates.x, currentAltitude, WorldCoordinates.y), dir);
            while(nextClimbingPiece != null)
            {
                if (!nextClimbingPiece.IsClimbable)
                {
                    climb = new List<IClimbable>();
                    ClimbUpCache.Add(dir, climb);
                    return climb; // No climb possible because of unclimbable piece
                }
                climb.Add(nextClimbingPiece);
                currentAltitude++;

                nextClimbingPiece = World.GetClimbable(new Vector3Int(WorldCoordinates.x, currentAltitude, WorldCoordinates.y), dir);
            }

            ClimbUpCache.Add(dir, climb);
            return climb;
        }

        #endregion

        #region Vision Target

        /// <summary>
        /// List containing all actors that have explored this node.
        /// </summary>
        private HashSet<Actor> ExploredBy = new HashSet<Actor>();

        /// <summary>
        /// List containing all entities that currently see this node.
        /// </summary>
        private HashSet<Entity> SeenBy = new HashSet<Entity>();

        /// <summary>
        /// Returns if this entity is currently being seen by any entity of the given actor. 
        /// <br/>ATTENTION: Use IsVisibleBy to check full visibility - this is just for checking entity to entity vision.
        /// </summary>
        public bool IsSeenByEntityFrom(Actor actor)
        {
            foreach (Entity e in SeenBy) if (e.Actor == actor) return true;
            return false;
        }

        public void AddVisionBy(Entity e)
        {
            ExploredBy.Add(e.Actor);
            SeenBy.Add(e);
        }
        public void RemoveVisionBy(Entity e)
        {
            SeenBy.Remove(e);
        }
        public virtual void AddExploredBy(Actor p)
        {
            ExploredBy.Add(p);
        }
        public void RemoveExploredBy(Actor p)
        {
            ExploredBy.Remove(p);
        }

        public bool IsVisibleBy(Actor actor) // Called for each node when drawing a chunk, so no LINQ
        {
            if (World.SeesEverything(actor)) return true;
            foreach (Zone z in Zones) if (z.ProvidesVision && z.Actor == actor) return true; // Node is in a zone of actor that provides vision
            if (IsSeenByEntityFrom(actor)) return true; // Node is seen by an entity of given actor
            foreach (Entity e in Entities) if (e.BlocksVision() && e.IsVisibleBy(actor)) return true; // A vision-blocking entity on this node is visible

            return false;
        }
        public bool IsExploredBy(Actor actor)
        {
            if (World.SeesEverything(actor)) return true;
            return ExploredBy.Contains(actor);
        }

        #endregion

        #region Draw

        /// <summary>
        /// Draws the surface mesh of this node onto the meshbuilder.
        /// </summary>
        public void DrawSurface(MeshBuilder meshBuilder)
        {
            if (SurfaceDef.RenderProperties.Type == SurfaceRenderType.NoRender) return;
            if (SurfaceDef.RenderProperties.Type == SurfaceRenderType.Default_Blend) NodeMeshGenerator.DrawDefaultNodeSurface(this, meshBuilder, MaterialManager.BlendbaleSurfaceMaterial, height: 0f);
            if (SurfaceDef.RenderProperties.Type == SurfaceRenderType.Default_NoBlend) NodeMeshGenerator.DrawDefaultNodeSurface(this, meshBuilder, MaterialManager.LoadMaterial(SurfaceDef.GetFullMaterialResourcePath()), SurfaceDef.RenderProperties.Height);
            if (SurfaceDef.RenderProperties.Type == SurfaceRenderType.CustomMeshGeneration) SurfaceDef.RenderProperties.CustomRenderFunction(this, meshBuilder);
        }

        /// <summary>
        /// Shows or hides the currently set tile overlay.
        /// </summary>
        public void ShowOverlay(bool show)
        {
            if (Mesh == null) return; // Mesh has been destroyed because this node was the last one on its layer
            Mesh.ShowOverlay(show);
        }

        /// <summary>
        /// Shows the given texture as the tile overlay.
        /// <br/> Areas bigger than 1 only work for ground nodes.
        /// </summary>
        public void ShowOverlay(Texture2D texture, Color color, int size = 1)
        {
            Mesh.ShowOverlay(LocalCoordinates, texture, color, size);

            if (size > 1)
            {
                // Get chunks for each corner of the overlay area
                Chunk chunk_NW = World.GetChunk(WorldCoordinates.x, WorldCoordinates.y + size - 1);
                Chunk chunk_NE = World.GetChunk(WorldCoordinates.x + size - 1, WorldCoordinates.y + size - 1);
                Chunk chunk_SE = World.GetChunk(WorldCoordinates.x + size - 1, WorldCoordinates.y);

                if (chunk_NE != null && chunk_NE != Chunk)
                    chunk_NE.GroundMesh.ShowOverlay(new Vector2Int(LocalCoordinates.x - Chunk.Size, LocalCoordinates.y - Chunk.Size), texture, color, size);

                if (chunk_NW != null && chunk_NW != Chunk)
                    chunk_NW.GroundMesh.ShowOverlay(new Vector2Int(LocalCoordinates.x, LocalCoordinates.y - Chunk.Size), texture, color, size);

                if(chunk_SE != null && chunk_SE != Chunk)
                    chunk_SE.GroundMesh.ShowOverlay(new Vector2Int(LocalCoordinates.x - Chunk.Size, LocalCoordinates.y), texture, color, size);
            }
        }

        public void ShowMultiOverlay(Texture2D texture, MultiOverlayColor color)
        {
            Mesh.SetMultiOverlayTexture(texture);
            Mesh.ShowMultiOverlayOnNode(LocalCoordinates, color);
        }
        public void HideMultiOverlay()
        {
            Mesh.HideMultiOverlayOnNode(LocalCoordinates);
        }


        public void SetMesh(ChunkMesh mesh)
        {
            Mesh = mesh;
        }

        #endregion

        #region Actions

        public void SetSurface(SurfaceDef def)
        {
            if (def == null) throw new System.Exception("Cannot set SurfaceDef to null. That is not allowed.");
            SurfaceDef = def;
        }

        public void AddEntity(Entity e)
        {
            Entities.Add(e);
        }
        public void RemoveEntity(Entity e)
        {
            Entities.Remove(e);
        }

        public void AddZone(Zone z)
        {
            Zones.Add(z);

            // Explore tiles for zone owner if zone provides vision
            if (z.ProvidesVision) AddExploredBy(z.Actor);
        }
        public void RemoveZone(Zone z)
        {
            Zones.Remove(z);
        }

        public void AddTag(string tag)
        {
            Tags.Add(tag);
        }

        public void SetRoom(Room room)
        {
            Room = room;
        }

        #endregion

        #region Getters

        public bool HasFence => Fences.Count > 0;
        /// <summary>
        /// The center world position of this node purely by shape. Can be retrieved without a drawn mesh.
        /// </summary>
        public Vector3 ShapeCenterWorldPosition { get; protected set; }

        /// <summary>
        /// The real center world position of this mode based on its drawn mesh.
        /// </summary>
        public Vector3 MeshCenterWorldPosition { get; protected set; }

        /// <summary>
        /// Recalculates MeshCenterWorldPosition.
        /// </summary>
        public void RecalculateMeshCenter()
        {
            MeshCenterWorldPosition = GetMeshCenter();
        }

        /// <summary>
        /// Returns the mesh center of the node, which is the world position in the x/z center of this node taking the mesh shape into account, so the altitude is exactly on top of the mesh.
        /// </summary>
        protected abstract Vector3 GetMeshCenter();

        protected void RecalculateShapeCenterWorldPosition()
        {
            ShapeCenterWorldPosition = new Vector3(WorldCoordinates.x + 0.5f, GetWorldShapeAltitude(new Vector2(0.5f, 0.5f)), WorldCoordinates.y + 0.5f);
        }

        /// <summary>
        /// Returns the minimum altitude on the given side of this node as a y coordinate. 
        /// </summary>
        public int GetMinAltitude(Direction side) => Altitude.Where(x => HelperFunctions.GetAffectedCorners(side).Contains(x.Key)).Min(x => x.Value);
        /// <summary>
        /// Returns the maximum altitude on the given side of this node as a y coordinate. 
        /// </summary>
        public int GetMaxAltitude(Direction side) => Altitude.Where(x => HelperFunctions.GetAffectedCorners(side).Contains(x.Key)).Max(x => x.Value);

        /// <summary>
        /// Returns the altitude at which this node starts to block the space below it on the given corner.
        /// </summary>
        public virtual int GetUndersideAltitude(Direction corner) => Altitude[corner];

        public Vector3Int BaseCellCoordinates => new Vector3Int(WorldCoordinates.x, BaseAltitude, WorldCoordinates.y);

        /// <summary>
        /// Checks and returns if a node with the same surface exists in the given direction with a matching height to this node.
        /// </summary>
        public bool HasSurfaceConnection(Direction dir)
        {
            List<BlockmapNode> adjNodes = World.GetAdjacentNodes(WorldCoordinates, dir);
            foreach (BlockmapNode adjNode in adjNodes)
                if (adjNode.SurfaceDef == SurfaceDef && World.DoAdjacentHeightsMatch(this, adjNode, dir))
                    return true;
            return false;
        }

        /// <summary>
        /// Checks and returns if an adjacent node in the given direction with a seamless connection has an entity with the given def and height.
        /// </summary>
        public bool HasEntityConnection(Direction dir, EntityDef def, int entityHeight)
        {
            List<BlockmapNode> adjNodes = World.GetAdjacentNodes(WorldCoordinates, dir);
            foreach (BlockmapNode adjNode in adjNodes)
                if (World.DoAdjacentHeightsMatch(this, adjNode, dir) && adjNode.Entities.Any(x => x.Def == def && x.Height == entityHeight))
                    return true;
            return false;
        }

        public bool HasTag(string tag) => Tags.Contains(tag);
        public bool HasAnyOfTags(List<string> tags) => tags != null && tags.Any(t => Tags.Contains(t));

        /// <summary>
        /// Returns the local altitude on the node on the given local position (0f-1f) purely based on the nodes shape.
        /// </summary>
        public float GetLocalShapeAltitude(Vector2 localPosition)
        {
            float x = localPosition.x;
            float y = localPosition.y;

            float altA = Altitude[Direction.SW] - BaseAltitude;
            float altB = Altitude[Direction.SE] - BaseAltitude;
            float altC = Altitude[Direction.NE] - BaseAltitude;
            float altD = Altitude[Direction.NW] - BaseAltitude;

            float altitude;

            if (GetTriangleMeshShapeVariant())
            {
                if (y <= x)
                {
                    // Use triangle A-C-B
                    // Altitude = (1 - x)*altA + y*altC + (x - y)*altB
                    altitude = (1f - x) * altA + (y) * altC + (x - y) * altB;
                }
                else
                {
                    // Use triangle A-D-C
                    // Altitude = (1 - y)*altA + (y - x)*altD + x*altC
                    altitude = (1f - y) * altA + (y - x) * altD + (x) * altC;
                }
            }
            else
            {
                // Alternate Triangles: divided by line D->B (y = 1 - x)
                if (y <= 1f - x)
                {
                    // Triangle A-D-B
                    // Alt = (1 - x - y)*A + y*D + x*B
                    altitude = (1f - x - y) * altA + y * altD + x * altB;
                }
                else
                {
                    // Triangle B-D-C
                    // Alt = (1 - y)*B + (1 - x)*D + (x + y - 1)*C
                    altitude = (1f - y) * altB + (1f - x) * altD + (x + y - 1f) * altC;
                }
            }

            return altitude;
        }

        /// <summary>
        /// Returns the world altitude on the given local position (0f-1f) purely based on the nodes shape.
        /// </summary>
        public float GetWorldShapeAltitude(Vector2 localPosition)
        {
            return BaseWorldAltitude + (World.NodeHeight * GetLocalShapeAltitude(localPosition));
        }

        /// <summary>
        /// Returns the exact world y position for the given local position (0f-1f) on this node based on its mesh by shooting a ray from above onto this node.
        /// </summary>
        public float GetWorldMeshAltitude(Vector2 relativePosition)
        {
            return World.GetWorldAltitudeAt(WorldCoordinates + relativePosition, this);
        }   

        /// <summary>
        /// Returns how the triangles should be built to draw the mesh of this node.
        /// <br/> If true, the standard variant (SW, SE, NE / SW, NE, NW) is used.
        /// <br/> If false, the alternate variant (SW, SE, NW / SE, NE, NW) is used.
        /// </summary>
        public bool GetTriangleMeshShapeVariant()
        {
            switch (Shape)
            {
                case "0000":
                case "1100":
                case "0110":
                case "0011":
                case "1001":
                    return true;

                case "0001":
                case "1011":
                case "0100":
                case "1110":
                    if (SurfaceDef.RenderProperties.UseLongEdges) return false;
                    else return true;

                case "1000":
                case "0010":
                case "0111":
                case "1101":
                    if (SurfaceDef.RenderProperties.UseLongEdges) return true;
                    else return false;

                case "1010":
                    if (LastHeightChangeWasIncrease) return false;
                    else return true;

                case "0101":
                    if (LastHeightChangeWasIncrease) return true;
                    else return false;
            }

            throw new System.Exception($"Case not yet implemented. Shape {Shape}. GetTriangleMeshShapeVariant() implementation is missing. Node: {this}");
        }

        /// <summary>
        /// Returns if the given part (None = center, side or corner) of this node is completely impassable for any kind of moving entity.
        /// </summary>
        public virtual bool IsImpassable(Direction dir = Direction.None) => IsBlockedByEntity(dir);

        /// <summary>
        /// Returns if any entity on this node blocks the given part (None = center, side or corner) of it.
        /// </summary>
        private bool IsBlockedByEntity(Direction part, Entity ignoredEntity = null)
        {
            foreach (Entity e in Entities)
                if (e != ignoredEntity && e.Blocks(this, part)) return true;

            return false;
        }

        /// <summary>
        /// Returns if an entity can stand on this node.
        /// </summary>
        protected virtual bool CanEntityStandHere(Entity e)
        {
            if (e is MovingEntity movingEntity && Steepness > movingEntity.GetMaxSteepness(this)) return false;
            return true;
        }

        /// <summary>
        /// Returns if this node is in a zone that doesn't allow entities of the given actor.
        /// </summary>
        public bool IsForbiddenFor(Actor actor)
        {
            foreach (Zone zone in Zones)
                if (zone.ForbidsOwnEntities && zone.Actor == actor) return true;

            return false;
        }
        /// <summary>
        /// Returns if this node is in a zone that doesn't allow the given entity. Zones that the entity is already in don't count.
        /// </summary>
        public bool IsForbiddenFor(Entity e)
        {
            foreach (Zone zone in Zones)
                if (zone.ForbidsOwnEntities && zone.Actor == e.Actor && !(e.IsInWorld && zone.ContainsNode(e.OriginNode))) return true;

            return false;
        }

        public bool IsPassable() => !IsImpassable() && IsPassable(Direction.None);
        public bool IsPassable(Direction dir) => !IsImpassable(dir) && MaxPassableHeight[dir] > 0;
        public bool IsPassable(Entity e) => !IsImpassable() && !IsForbiddenFor(e) && IsPassable(Direction.None, e);
        public bool IsPassable(Direction dir, Entity e) => !IsImpassable(dir) && MaxPassableHeight[dir] >= e.GetRequiredHeadspace(this) && CanEntityStandHere(e);

        /// <summary>
        /// Returns if the given corner is blocked by an entity, fence or wall.
        /// </summary>
        private bool IsCornerBlocked(Direction corner)
        {
            if (IsBlockedByEntity(corner)) return true; // Entity on corner
            if (Fences.ContainsKey(corner)) return true; // Fence on corner

            // Check for wall corner piece
            int cornerAltitude = Altitude[corner];
            Vector3Int globalCellCoordinate = new Vector3Int(WorldCoordinates.x, cornerAltitude, WorldCoordinates.y);
            if (World.GetWall(globalCellCoordinate, corner) != null) return true; // Wall on corner

            return false;
        }

        /// <summary>
        /// Returns if there is an entity, fence or wall directly blocking this side of the node.
        /// </summary>
        private bool IsSideBlocked(Direction side, Entity ignoredEntity = null)
        {
            // Entities
            if (IsBlockedByEntity(side, ignoredEntity)) return true;

            // Fences
            if (Fences.ContainsKey(side)) return true;

            // Walls (in sloped nodes, this checks is a wall within the slope, for flat slopes this for loop gets skipped)
            for (int i = GetMinAltitude(side); i < GetMaxAltitude(side); i++)
            {
                Vector3Int globalCellCoordinates = new Vector3Int(WorldCoordinates.x, i, WorldCoordinates.y);
                List<Wall> walls = World.GetWalls(globalCellCoordinates);
                foreach (Wall w in walls)
                    if (w.Side == side) return true;
            }

            return false;
        }

        public bool IsFlat() => Altitude.Values.All(x => x == Altitude[Direction.SW]);
        public bool IsFlat(Direction dir) => Altitude.Where(x => HelperFunctions.GetAffectedCorners(dir).Contains(x.Key)).Select(x => x.Value).All(x => x == Altitude[HelperFunctions.GetAffectedCorners(dir)[0]]);

        public bool IsSlope()
        {
            if (Altitude[Direction.NW] == Altitude[Direction.NE] && Altitude[Direction.SW] == Altitude[Direction.SE] && Altitude[Direction.NW] != Altitude[Direction.SW]) return true;
            if (Altitude[Direction.NW] == Altitude[Direction.SW] && Altitude[Direction.NE] == Altitude[Direction.SE] && Altitude[Direction.NW] != Altitude[Direction.NE]) return true;
            return false;
        }

        /// <summary>
        /// Returns if this node is a slope that consists of stairs.
        /// </summary>
        public bool IsStairs() => SurfaceDef.HasStairsOnSlopes && IsSlope();

        /// <summary>
        /// Returns if this node is fully above the given other node.
        /// </summary>
        public bool IsAbove(BlockmapNode otherNode)
        {
            return World.IsAbove(Altitude, otherNode.Altitude);
        }

        /// <summary>
        /// Returns the visibility of this node taking into account the given active vision actor and current world display settings.
        /// </summary>
        public virtual VisibilityType GetVisibility(Actor activeVisionActor) => GetVisibilityInVision(activeVisionActor);

        /// <summary>
        /// Same as GetVisibility(), but only based on the vision of the actor (or the vision preview), without the display settings.
        /// </summary>
        public VisibilityType GetVisibilityInVision(Actor activeVisionActor)
        {
            bool isVisible = IsVisibleBy(activeVisionActor);
            if (!isVisible && !IsExploredBy(activeVisionActor)) return VisibilityType.Unrevealed;

            if (World.VisionPreview != null) isVisible = World.VisionPreview.IsNodeVisible(this);
            return isVisible ? VisibilityType.Visible : VisibilityType.FogOfWar;
        }

        /// <summary>
        /// Returns this node and all nodes that can be reached with a path that doesn't cost more than the given limit, from the closest to the furthest.
        /// </summary>
        public List<BlockmapNode> GetNodesInRange(float maxCost, MovingEntity entity = null)
        {
            PathSearch search = new PathSearch(this, entity);
            search.Continue(maxCost);
            return search.FoundNodes;
        }

        /// <summary>
        /// Returns how fast the given entity can move on this node because of its surface and the entities on it, where 1 is the normal speed. If the entity is null, it is the speed without any aptitudes.
        /// <br/>Doesn't include slopes and how fast the entity is in general.
        /// </summary>
        public float GetMovementSpeedModifier(MovingEntity entity)
        {
            float cost = 1f / SurfaceDef.MovementSpeedModifier;
            foreach (Entity entityOnNode in Entities) cost += entityOnNode.MovementSlowdown;

            // Only what is added to the normal cost gets lower, so it never gets faster than normal
            if (entity != null && cost > 1f && SurfaceDef != SurfaceDefOf.Water) cost = 1f + (cost - 1f) / entity.RoughGroundAptitude;

            return 1f / cost;
        }

        /// <summary>
        /// Returns the movement cost for walking from the given point to the given point on this node.
        /// <br/>Either from or to must be the center of the node.
        /// </summary>
        public float GetMovementCost(MovingEntity entity, Direction from, Direction to)
        {
            // Base cost from surface and entities on the node
            float value = 1f / GetMovementSpeedModifier(entity);

            // Modifiers from slope (multiplicative)
            if (from != Direction.None && to != Direction.None) throw new System.Exception($"Either from or to must be the center of the node (Direction.None). from = {from}, to = {to}.");
            if (from == Direction.None && to == Direction.None) throw new System.Exception($"Either from or to must be the side/corner of the node (Direction != None). from = {from}, to = {to}.");
            float fromAltitude = GetLocalShapeAltitude(HelperFunctions.GetDirectionVectorFloat(from, distance: 0.5f));
            float toAltitude = GetLocalShapeAltitude(HelperFunctions.GetDirectionVectorFloat(to, distance: 0.5f));
            float altitudeDiff = toAltitude - fromAltitude;
            if (altitudeDiff > 0) // going upwards
            {
                float costModifier = altitudeDiff * TRAVERSAL_COST_MODIFIER_PER_ALTITUDE_UPWARDS;
                value *= (1f + costModifier);
            }
            if (altitudeDiff < 0)
            {
                float costModifier = Mathf.Abs(altitudeDiff) * TRAVERSAL_COST_MODIFIER_PER_ALTITUDE_DOWNWARDS;
                value *= (1f + costModifier);
            }

            // Surface aptitude from entity (multiplicative)
            if (entity != null) value *= 1f / entity.GetSurfaceAptitude(SurfaceDef);
            return value;
        }

        public override string ToString() => $"{SurfaceDef.LabelCap} {WorldCoordinates} {BaseAltitude}{Type.ToString()[0]}";
        public string DebugInfoLong()
        {
            string text = ToString();

            text += $"\nAltitude: {BaseAltitude}-{MaxAltitude}";
            text += $"\nMesh Center: {MeshCenterWorldPosition}";
            string mph = "Max Passable Height:";
            foreach (var x in MaxPassableHeight) mph += x.Key.ToString() + ":" + x.Value + ",";
            string headspace = "Free Head Space:";
            foreach (var x in FreeHeadSpace) headspace += x.Key.ToString() + ":" + x.Value + ",";

            text += "\nMovement Speed Modifier: " + SurfaceDef.MovementSpeedModifier;
            text += "\nShape: " + World.HoveredNode.Shape;
            text += "\nLocal Shape Y: " + World.HoveredNode.GetLocalShapeAltitude(new Vector2(World.HoveredWorldPosition.x - World.HoveredWorldCoordinates.x, World.HoveredWorldPosition.z - World.HoveredWorldCoordinates.y));
            text += "\nWorld Shape Y: " + World.HoveredNode.GetWorldShapeAltitude(new Vector2(World.HoveredWorldPosition.x - World.HoveredWorldCoordinates.x, World.HoveredWorldPosition.z - World.HoveredWorldCoordinates.y));
            text += "\nWorld Mesh Y: " + World.HoveredNode.GetWorldMeshAltitude(new Vector2(World.HoveredWorldPosition.x - World.HoveredWorldCoordinates.x, World.HoveredWorldPosition.z - World.HoveredWorldCoordinates.y));
            text += "\n" + mph;
            text += "\n" + headspace;

            // Tags
            if (Tags.Count > 0)
            {
                string tags = "";
                foreach (string tag in Tags) tags += tag + ", ";
                tags = tags.TrimEnd(' ');
                tags = tags.TrimEnd(',');
                text += "\nTags: " + tags;
            }

            // Room
            if (Room != null) text += $"\nRoom: {Room.LabelCap}";

            // Entities on node
            if (Entities.Count > 0) text += $"\nis origin node of {Entities.Count} entities";

            return text;
        }

        #endregion

        #region Save / Load

        public virtual void ExposeDataForSaveAndLoad()
        {
            if (SaveLoadManager.IsLoading) World = SaveLoadManager.LoadingWorld;

            SaveLoadManager.SaveOrLoadPrimitive(ref id, "id");
            SaveLoadManager.SaveOrLoadVector2Int(ref WorldCoordinates, "worldCoordinates");
            SaveLoadManager.SaveOrLoadVector2Int(ref LocalCoordinates, "localCoordinates");
            SaveLoadManager.SaveOrLoadAltitudeDictionary(ref Altitude);
            SaveLoadManager.SaveOrLoadDef(ref SurfaceDef, "surface");
            SaveLoadManager.SaveOrLoadStringHashSet(ref Tags, "tags");
        }

        #endregion
    }
}
