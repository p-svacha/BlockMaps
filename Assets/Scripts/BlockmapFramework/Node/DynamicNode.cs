using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BlockmapFramework.MeshBuilding;

namespace BlockmapFramework
{
    /// <summary>
    /// A DynamicNode is a kind of solid node that has a changeable surface and height.
    /// <br/> It is either the top of a solid body that reaches down to a flat bottom (HasBody = true), or a thin floating surface with nothing below it, called air node (HasBody = false).
    /// <br/> There is always exactly one DynamicNode per coordinate whose body reaches down to the bottom of the map, called ground node (IsGround = true).
    /// </summary>
    public class DynamicNode : BlockmapNode
    {
        public override NodeType Type => NodeType.Dynamic;
        public override bool SupportsEntities => true;

        private bool hasBody;
        /// <summary>
        /// Flag if everything between this node and BottomAltitude is solid matter.
        /// </summary>
        public bool HasBody => hasBody;

        private int bottomAltitude;
        /// <summary>
        /// The altitude of the flat underside of the solid body below this node. Only relevant if HasBody is true.
        /// </summary>
        public int BottomAltitude => bottomAltitude;

        /// <summary>
        /// Returns true if the solid body of this node reaches down to the bottom of the map.
        /// </summary>
        public bool IsGround => HasBody && BottomAltitude == World.MAP_EDGE_ALTITUDE;

        /// <summary>
        /// Returns true if this node is void, meaning outside the playable world or an impassable abyss. Only ground nodes can be void.
        /// </summary>
        public bool IsVoid => SurfaceDef == SurfaceDefOf.Void;

        /// <summary>
        /// The water node covering this node. Only ground nodes can be covered by water.
        /// </summary>
        public WaterNode WaterNode { get; private set; }

        public DynamicNode() { }
        public DynamicNode(World world, Chunk chunk, int id, Vector2Int localCoordinates, Dictionary<Direction, int> height, SurfaceDef surfaceDef, bool hasBody, int bottomAltitude = 0) : base(world, chunk, id, localCoordinates, height, surfaceDef)
        {
            this.hasBody = hasBody;
            this.bottomAltitude = bottomAltitude;
        }

        public override void RecalculateShape()
        {
            base.RecalculateShape();
            Chunk.SortDynamicNodes(LocalCoordinates); // Order of nodes on this coordinate may have changed
        }

        protected override bool ShouldConnectToNodeDirectly(BlockmapNode adjNode, Direction dir)
        {
            // Always connect to water if this has water as well.
            if (WaterNode != null && adjNode.Type == NodeType.Water) return true;

            return base.ShouldConnectToNodeDirectly(adjNode, dir);
        }

        #region Draw

        /// <summary>
        /// Draws the cliffs that lead from this ground node up to higher adjacent ground nodes.
        /// </summary>
        public void DrawSides(MeshBuilder meshBuilder)
        {
            int cliffSubmesh = meshBuilder.GetSubmesh(World.CliffMaterial);
            DrawEastSide(meshBuilder, cliffSubmesh);
            DrawWestSide(meshBuilder, cliffSubmesh);
            DrawSouthSide(meshBuilder, cliffSubmesh);
            DrawNorthSide(meshBuilder, cliffSubmesh);
        }
        private void DrawEastSide(MeshBuilder meshBuilder, int cliffSubmesh)
        {
            DynamicNode eastNode = World.GetAdjacentGroundNode(this, Direction.E);
            if (IsVoid && eastNode != null && eastNode.IsVoid) return; // No side neede between two void nodes

            float xStart = LocalCoordinates.x;
            float xEnd = LocalCoordinates.x + 1f;
            float yStart = LocalCoordinates.y;
            float yEnd = LocalCoordinates.y + 1f;
            MeshVertex v1 = meshBuilder.AddVertex(new Vector3(xEnd, Altitude[Direction.NE] * World.NodeHeight, yEnd), new Vector2(0, 0));
            MeshVertex v2 = meshBuilder.AddVertex(new Vector3(xEnd, eastNode == null ? World.MAP_EDGE_WORLD_ALTITUDE : eastNode.Altitude[Direction.NW] * World.NodeHeight, yEnd), new Vector2(1, 0));
            MeshVertex v3 = meshBuilder.AddVertex(new Vector3(xEnd, eastNode == null ? World.MAP_EDGE_WORLD_ALTITUDE : eastNode.Altitude[Direction.SW] * World.NodeHeight, yStart), new Vector2(0, 1));
            MeshVertex v4 = meshBuilder.AddVertex(new Vector3(xEnd, Altitude[Direction.SE] * World.NodeHeight, yStart), new Vector2(1, 1));

            if (eastNode == null) // Map edge
            {
                if(!IsVoid) meshBuilder.AddPlane(cliffSubmesh, v4, v3, v2, v1);
                return;
            }

            else if (Altitude[Direction.NE] < eastNode.Altitude[Direction.NW] && Altitude[Direction.SE] < eastNode.Altitude[Direction.SW]) // Both corners are lower than next tile
                meshBuilder.AddPlane(cliffSubmesh, v4, v3, v2, v1);

            else if (Altitude[Direction.NE] < eastNode.Altitude[Direction.NW]) // Only NE corner is lower
            {
                meshBuilder.AddTriangle(cliffSubmesh, v1, v2, v3);
            }

            else if (Altitude[Direction.SE] < eastNode.Altitude[Direction.SW]) // Only SE corner is lower
            {
                meshBuilder.AddTriangle(cliffSubmesh, v3, v4, v2);
            }
        }
        private void DrawSouthSide(MeshBuilder meshBuilder, int cliffSubmesh)
        {
            DynamicNode southNode = World.GetAdjacentGroundNode(this, Direction.S);
            if (IsVoid && southNode != null && southNode.IsVoid) return; // No side neede between two void nodes

            float xStart = LocalCoordinates.x;
            float xEnd = LocalCoordinates.x + 1f;
            float yStart = LocalCoordinates.y;
            float yEnd = LocalCoordinates.y + 1f;
            MeshVertex v1 = meshBuilder.AddVertex(new Vector3(xEnd, Altitude[Direction.SE] * World.NodeHeight, yStart), new Vector2(0, 0));
            MeshVertex v2 = meshBuilder.AddVertex(new Vector3(xEnd, southNode == null ? World.MAP_EDGE_WORLD_ALTITUDE : southNode.Altitude[Direction.NE]* World.NodeHeight, yStart), new Vector2(1, 0));
            MeshVertex v3 = meshBuilder.AddVertex(new Vector3(xStart, southNode == null ? World.MAP_EDGE_WORLD_ALTITUDE : southNode.Altitude[Direction.NW] * World.NodeHeight, yStart), new Vector2(0, 1));
            MeshVertex v4 = meshBuilder.AddVertex(new Vector3(xStart, Altitude[Direction.SW] * World.NodeHeight, yStart), new Vector2(1, 1));

            if (southNode == null) // Map edge
            {
                if(!IsVoid) meshBuilder.AddPlane(cliffSubmesh, v4, v3, v2, v1);
                return;
            }

            else if (Altitude[Direction.SE] < southNode.Altitude[Direction.NE] && Altitude[Direction.SW] < southNode.Altitude[Direction.NW]) // Both corners are lower than next tile
                meshBuilder.AddPlane(cliffSubmesh, v4, v3, v2, v1);

            else if (Altitude[Direction.SE] < southNode.Altitude[Direction.NE]) // Only SE corner is lower
            {
                meshBuilder.AddTriangle(cliffSubmesh, v1, v2, v3);
            }

            else if (Altitude[Direction.SW] < southNode.Altitude[Direction.NW]) // Only SW corner is lower
            {
                meshBuilder.AddTriangle(cliffSubmesh, v3, v4, v2);
            }
        }
        private void DrawWestSide(MeshBuilder meshBuilder, int cliffSubmesh)
        {
            DynamicNode westNode = World.GetAdjacentGroundNode(this, Direction.W);
            if (IsVoid && westNode != null && westNode.IsVoid) return; // No side neede between two void nodes

            float xStart = LocalCoordinates.x;
            float xEnd = LocalCoordinates.x + 1f;
            float yStart = LocalCoordinates.y;
            float yEnd = LocalCoordinates.y + 1f;
            MeshVertex v1 = meshBuilder.AddVertex(new Vector3(xStart, Altitude[Direction.NW] * World.NodeHeight, yEnd), new Vector2(0, 0));
            MeshVertex v2 = meshBuilder.AddVertex(new Vector3(xStart, westNode == null ? World.MAP_EDGE_WORLD_ALTITUDE : westNode.Altitude[Direction.NE] * World.NodeHeight, yEnd), new Vector2(1, 0));
            MeshVertex v3 = meshBuilder.AddVertex(new Vector3(xStart, westNode == null ? World.MAP_EDGE_WORLD_ALTITUDE : westNode.Altitude[Direction.SE] * World.NodeHeight, yStart), new Vector2(0, 1));
            MeshVertex v4 = meshBuilder.AddVertex(new Vector3(xStart, Altitude[Direction.SW] * World.NodeHeight, yStart), new Vector2(1, 1));

            if (westNode == null) // Map edge
            {
                if(!IsVoid) meshBuilder.AddPlane(cliffSubmesh, v1, v2, v3, v4);
                return;
            }

            else if (Altitude[Direction.NW] < westNode.Altitude[Direction.NE] && Altitude[Direction.SW] < westNode.Altitude[Direction.SE]) // Both corners are lower than next tile
                meshBuilder.AddPlane(cliffSubmesh, v1, v2, v3, v4);

            else if (Altitude[Direction.NW] < westNode.Altitude[Direction.NE]) // Only NE corner is lower
            {
                meshBuilder.AddTriangle(cliffSubmesh, v1, v3, v2);
            }

            else if (Altitude[Direction.SW] < westNode.Altitude[Direction.SE]) // Only SE corner is lower
            {
                meshBuilder.AddTriangle(cliffSubmesh, v4, v3, v2);
            }
        }
        private void DrawNorthSide(MeshBuilder meshBuilder, int cliffSubmesh)
        {
            DynamicNode northNode = World.GetAdjacentGroundNode(this, Direction.N);
            if (IsVoid && northNode != null && northNode.IsVoid) return; // No side neede between two void nodes

            float xStart = LocalCoordinates.x;
            float xEnd = LocalCoordinates.x + 1f;
            float yStart = LocalCoordinates.y;
            float yEnd = LocalCoordinates.y + 1f;
            MeshVertex v1 = meshBuilder.AddVertex(new Vector3(xEnd, Altitude[Direction.NE] * World.NodeHeight, yEnd), new Vector2(0, 0));
            MeshVertex v2 = meshBuilder.AddVertex(new Vector3(xEnd, northNode == null ? World.MAP_EDGE_WORLD_ALTITUDE : northNode.Altitude[Direction.SE] * World.NodeHeight, yEnd), new Vector2(1, 0));
            MeshVertex v3 = meshBuilder.AddVertex(new Vector3(xStart, northNode == null ? World.MAP_EDGE_WORLD_ALTITUDE : northNode.Altitude[Direction.SW] * World.NodeHeight, yEnd), new Vector2(0, 1));
            MeshVertex v4 = meshBuilder.AddVertex(new Vector3(xStart, Altitude[Direction.NW] * World.NodeHeight, yEnd), new Vector2(1, 1));

            if (northNode == null) // Map edge
            {
                if(!IsVoid) meshBuilder.AddPlane(cliffSubmesh, v1, v2, v3, v4);
                return;
            }

            else if (Altitude[Direction.NE] < northNode.Altitude[Direction.SE] && Altitude[Direction.NW] < northNode.Altitude[Direction.SW]) // Both corners are lower than next tile
                meshBuilder.AddPlane(cliffSubmesh, v1, v2, v3, v4);

            else if (Altitude[Direction.NE] < northNode.Altitude[Direction.SE]) // Only SE corner is lower
            {
                meshBuilder.AddTriangle(cliffSubmesh, v2, v1, v3);
            }

            else if (Altitude[Direction.NW] < northNode.Altitude[Direction.SW]) // Only SW corner is lower
            {
                meshBuilder.AddTriangle(cliffSubmesh, v4, v3, v2);
            }
        }

        #endregion


        #region Actions

        public bool CanChangeShape(Direction mode)
        {
            // Entities: Can't change height in any entity is on the node (includes ladders/doors)
            if (Entities.Count > 0) return false;

            return true;
        }

        public bool CanChangeShape(Direction mode, bool isIncrease)
        {
            // Water: Can't change height of nodes covered by water
            if (WaterNode != null) return false;

            // General checks no matter if up/down
            if (!CanChangeShape(mode)) return false;

            // Calculate new heights
            Dictionary<Direction, int> newAltitude = GetNewHeights(mode, isIncrease);
            if (!IsValidShape(newAltitude)) return false;
            int newBaseHeight = newAltitude.Values.Min();
            int newMaxHeight = newAltitude.Values.Max();

            // Check if all heights are within allowed values
            if (newAltitude.Values.Any(x => x < 0)) return false;
            if (newAltitude.Values.Any(x => x > World.MAX_ALTITUDE)) return false;

            // Check that is not passing through another node (meaning that one needs to be clearly above the other)
            List<BlockmapNode> nodesOnCoordinate = World.GetNodes(WorldCoordinates);
            foreach (BlockmapNode node in nodesOnCoordinate)
            {
                if (node == this) continue;
                if (!World.IsAbove(newAltitude, node.Altitude) && !World.IsAbove(node.Altitude, newAltitude)) return false;
            }

            // Check if no more than 2 corners would overlap with another node
            foreach (BlockmapNode node in nodesOnCoordinate)
            {
                if (node == this) continue;
                if (World.GetNumOverlappingCorners(newAltitude, node.Altitude) > 2) return false;
            }

            // Check if increasing height would lead to a fence intersecting with a node above
            if (isIncrease)
            {
                foreach (Fence fence in Fences.Values)
                {
                    Dictionary<Direction, int> newFenceHeights = fence.GetMaxHeights(newAltitude);
                    foreach(BlockmapNode nodeAbove in nodesOnCoordinate)
                    {
                        if (nodeAbove == this) continue;
                        if (nodeAbove.BaseAltitude >= newBaseHeight)
                        {
                            foreach(Direction corner in newFenceHeights.Keys)
                            {
                                if (nodeAbove.Altitude[corner] < newFenceHeights[corner]) return false;
                            }
                        }
                    }
                }
            }

            // Check if decreasing height would leave node under water of adjacent water body
            if (!isIncrease)
            {
                foreach (Direction corner1 in HelperFunctions.GetAffectedCorners(mode))
                {
                    foreach (Direction side in HelperFunctions.GetAffectedSides(corner1))
                    {
                        WaterNode adjWater = World.GetAdjacentWaterNode(WorldCoordinates, side);
                        if (adjWater == null) continue;
                        bool ownSideUnderwater = false;
                        bool otherSideUnderwater = false;
                        foreach (Direction corner2 in HelperFunctions.GetAffectedCorners(side))
                        {
                            if (newAltitude[corner2] < adjWater.WaterBody.ShoreHeight) ownSideUnderwater = true;
                            if (adjWater.GroundNode.Altitude[HelperFunctions.GetMirroredCorner(corner2, side)] < adjWater.WaterBody.ShoreHeight) otherSideUnderwater = true;

                            if (ownSideUnderwater && adjWater.GroundNode.Altitude[HelperFunctions.GetMirroredCorner(corner2, side)] < adjWater.WaterBody.ShoreHeight) return false;
                            if (newAltitude[corner2] < adjWater.WaterBody.ShoreHeight && otherSideUnderwater) return false;
                        }
                    }
                }
            }

            // Check if decreasing height would intersect with a fence below
            if(!isIncrease)
            {
                foreach (BlockmapNode nodeBelow in World.GetNodes(WorldCoordinates, 0, BaseAltitude - 1))
                {
                    foreach(Fence fence in nodeBelow.Fences.Values)
                    {
                        Dictionary<Direction, int> fenceHeights = fence.MaxHeights;
                        foreach(Direction corner in fenceHeights.Keys)
                        {
                            if (fenceHeights[corner] > newAltitude[corner]) return false;
                        }
                    }
                }
            }

            return true;
        }
        public void ChangeShape(Direction mode, bool isIncrease)
        {
            Dictionary<Direction, int> preChange = new Dictionary<Direction, int>();
            foreach (Direction dir in Altitude.Keys) preChange[dir] = Altitude[dir];

            Altitude = GetNewHeights(mode, isIncrease);

            // Don't apply change if resulting shape is not valid
            if (!IsValidShape(Altitude))
            {
                foreach (Direction dir in HelperFunctions.GetCorners()) Altitude[dir] = preChange[dir];
            }
            else LastHeightChangeWasIncrease = isIncrease;

            RecalculateShape();
        }

        /// <summary>
        /// Sets the height of a single corner.
        /// </summary>
        public void SetAltitude(Direction corner, int altitude)
        {
            Dictionary<Direction, int> newHeights = new Dictionary<Direction, int>();
            foreach(Direction dir in HelperFunctions.GetCorners())
            {
                if (dir == corner) newHeights[dir] = altitude;
                else newHeights[dir] = Altitude[dir];
            }

            if(IsValidShape(newHeights))
            {
                if (Altitude[corner] < newHeights[corner]) LastHeightChangeWasIncrease = true;
                Altitude = newHeights;
                RecalculateShape();
            }
        }

        private Dictionary<Direction, int> GetNewHeights(Direction mode, bool isIncrease)
        {
            Dictionary<Direction, int> newHeights = new Dictionary<Direction, int>();
            foreach (Direction dir in Altitude.Keys) newHeights[dir] = Altitude[dir];

            // Calculate min and max height of affected corners
            int minHeight = World.MAX_ALTITUDE;
            int maxHeight = 0;
            foreach (Direction dir in HelperFunctions.GetAffectedCorners(mode))
            {
                if (Altitude[dir] < minHeight) minHeight = Altitude[dir];
                if (Altitude[dir] > maxHeight) maxHeight = Altitude[dir];
            }

            // Calculate new heights
            foreach (Direction dir in HelperFunctions.GetAffectedCorners(mode))
            {
                if (newHeights[dir] == minHeight && isIncrease) newHeights[dir] += 1;
                if (newHeights[dir] == maxHeight && !isIncrease) newHeights[dir] -= 1;
            }

            return newHeights;
        }

        /// <summary>
        /// Sets the height of all corners
        /// </summary>
        public void SetAltitude(Dictionary<Direction, int> newAltitude)
        {
            if (IsValidShape(newAltitude))
            {
                foreach (Direction dir in HelperFunctions.GetCorners())
                    Altitude[dir] = newAltitude[dir];

                RecalculateShape();
            }
        }

        /// <summary>
        /// Adds the given altitude to all corners
        /// </summary>
        public void AddAltitude(Dictionary<Direction, int> toAddAltitudes)
        {
            Dictionary<Direction, int> newAltitude = new Dictionary<Direction, int>()
            {
                { Direction.SW, Altitude[Direction.SW] + toAddAltitudes[Direction.SW] },
                { Direction.SE, Altitude[Direction.SE] + toAddAltitudes[Direction.SE] },
                { Direction.NE, Altitude[Direction.NE] + toAddAltitudes[Direction.NE] },
                { Direction.NW, Altitude[Direction.NW] + toAddAltitudes[Direction.NW] },
            };
            SetAltitude(newAltitude);
        }

        /// <summary>
        /// Sets the node to be flat on the given altitude.
        /// </summary>
        public void SetAltitude(int altitude)
        {
            SetAltitude(HelperFunctions.GetFlatHeights(altitude));
        }

        public void SetWaterNode(WaterNode waterNode)
        {
            WaterNode = waterNode;
        }

        public void SetAsVoid()
        {
            SetSurface(SurfaceDefOf.Void);
            SetAltitude(World.MAP_EDGE_ALTITUDE);
        }

        public void UnsetAsVoid(SurfaceDef surface, int altitude)
        {
            if (surface == null) surface = SurfaceDefOf.Grass;
            SetSurface(surface);
            SetAltitude(altitude);
        }

        private bool IsValidShape(Dictionary<Direction, int> altitude)
        {
            if (altitude.Values.Any(x => x < World.MAP_EDGE_ALTITUDE)) return false;
            if (altitude.Values.Any(x => x > World.MAX_ALTITUDE)) return false;

            // Not allowed that the altitude change between 2 corners is greater than World.MAX_NODE_STEEPNESS
            if (Mathf.Abs(altitude[Direction.SE] - altitude[Direction.SW]) > World.MAX_NODE_STEEPNESS ||
            Mathf.Abs(altitude[Direction.SW] - altitude[Direction.NW]) > World.MAX_NODE_STEEPNESS ||
            Mathf.Abs(altitude[Direction.NW] - altitude[Direction.NE]) > World.MAX_NODE_STEEPNESS ||
            Mathf.Abs(altitude[Direction.NE] - altitude[Direction.SE]) > World.MAX_NODE_STEEPNESS)
                return false;

            return true;
        }

        #endregion

        #region Getters

        public override int GetUndersideAltitude(Direction corner) => HasBody ? BottomAltitude : base.GetUndersideAltitude(corner);

        public override VisibilityType GetVisibility(Actor activeVisionActor)
        {
            // Check if we need to hide because of vision cutoff
            if (!HasBody && World.DisplaySettings.IsVisionCutoffEnabled && BaseAltitude > World.DisplaySettings.VisionCutoffAltitude) return VisibilityType.Unrevealed;

            return base.GetVisibility(activeVisionActor);
        }

        public override bool IsImpassable()
        {
            if (IsCenterUnderWater) return true;
            if (IsVoid) return true;
            return base.IsImpassable();
        }

        public bool IsCenterUnderWater => (WaterNode != null && MeshCenterWorldPosition.y < WaterNode.WaterBody.WaterSurfaceWorldHeight);

        public List<DynamicNode> GetAdjacentGroundNodes8()
        {
            List<DynamicNode> adjNodes = new List<DynamicNode>();

            foreach (Direction dir in HelperFunctions.GetAllDirections8())
            {
                DynamicNode adjNode = World.GetAdjacentGroundNode(this, dir);
                if (adjNode != null) adjNodes.Add(adjNode);
            }
            return adjNodes;
        }
        public List<DynamicNode> GetAdjacentGroundNodes4()
        {
            List<DynamicNode> adjNodes = new List<DynamicNode>();

            foreach (Direction dir in HelperFunctions.GetSides())
            {
                DynamicNode adjNode = World.GetAdjacentGroundNode(this, dir);
                if (adjNode != null) adjNodes.Add(adjNode);
            }
            return adjNodes;
        }

        protected override Vector3 GetMeshCenter()
        {
            if (IsVoid) return new Vector3(WorldCoordinates.x + 0.5f, World.MAP_EDGE_WORLD_ALTITUDE, WorldCoordinates.y + 0.5f);
            return new Vector3(WorldCoordinates.x + 0.5f, GetWorldMeshAltitude(new Vector2(0.5f, 0.5f)), WorldCoordinates.y + 0.5f);
        }

        #endregion

        #region Save / Load

        public override void ExposeDataForSaveAndLoad()
        {
            base.ExposeDataForSaveAndLoad();

            SaveLoadManager.SaveOrLoadPrimitive(ref hasBody, "hasBody");
            SaveLoadManager.SaveOrLoadPrimitive(ref bottomAltitude, "bottomAltitude");
        }

        #endregion
    }
}
