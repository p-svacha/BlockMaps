using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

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
        /// The altitude of the lowest point of this node, including its solid body.
        /// </summary>
        public int MinUndersideAltitude => HasBody ? BottomAltitude : BaseAltitude;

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
            // Always connect to water if this is a diagonal shore
            if (IsShore && adjNode.Type == NodeType.Water) return true;

            return base.ShouldConnectToNodeDirectly(adjNode, dir);
        }

        #region Block walls

        /// <summary>
        /// All walls that make up the visible outside faces of the solid body below this node.
        /// </summary>
        public List<Wall> BlockWalls { get; private set; } = new List<Wall>();

        /// <summary>
        /// All materials of block walls that have been changed from the default one, identified by the side and altitude of the wall.
        /// </summary>
        private Dictionary<(Direction Side, int Altitude), WallMaterialDef> blockWallMaterials = new Dictionary<(Direction, int), WallMaterialDef>();

        /// <summary>
        /// Regenerates all block walls according to the current shape of this node and what is on the adjacent coordinates. Sides that are covered by the solid body of an adjacent node don't get a wall.
        /// <br/>Walls that didn't change are kept, so they don't lose their vision state.
        /// </summary>
        public void RebuildBlockWalls()
        {
            List<Wall> oldWalls = BlockWalls;
            BlockWalls = new List<Wall>();

            if (!HasBody || IsVoid) return;

            foreach (Direction side in HelperFunctions.GetSides())
            {
                List<DynamicNode> adjacentNodes = World.GetDynamicNodes(HelperFunctions.GetCoordinatesInDirection(WorldCoordinates, side));
                Direction oppositeSide = HelperFunctions.GetOppositeDirection(side);
                int minAltitude = GetMinAltitude(side);
                int maxAltitude = GetMaxAltitude(side);
                bool isConnectedToTop = true; // Flag if there are only uncovered walls between the current altitude and the node

                // Sloped part at the top
                if (maxAltitude > minAltitude)
                {
                    bool isMirrored = Altitude[HelperFunctions.GetNextDirection8(side)] > Altitude[HelperFunctions.GetPreviousDirection8(side)];
                    if (adjacentNodes.Any(x => x.IsCoveringSlopeOf(this, side))) isConnectedToTop = false;
                    else AddBlockWall(oldWalls, adjacentNodes, side, minAltitude, WallShapeDefOf.Slope, isMirrored, height: maxAltitude - minAltitude, isConnectedToTop);
                }

                // Solid part below, from top to bottom
                int altitude = minAltitude - 1;
                while (altitude >= BottomAltitude)
                {
                    DynamicNode coveringNode = adjacentNodes.FirstOrDefault(x => x.HasBody && x.BottomAltitude <= altitude && x.GetMinAltitude(oppositeSide) > altitude);
                    if (coveringNode != null)
                    {
                        isConnectedToTop = false;
                        altitude = coveringNode.BottomAltitude - 1; // Continue below the adjacent body
                    }
                    else
                    {
                        AddBlockWall(oldWalls, adjacentNodes, side, altitude, WallShapeDefOf.Solid, isMirrored: false, height: 1, isConnectedToTop);
                        altitude--;
                    }
                }
            }
        }

        /// <summary>
        /// Returns if the solid body of this node fully covers the sloped part of the adjacent node on the given side.
        /// </summary>
        private bool IsCoveringSlopeOf(DynamicNode adjacentNode, Direction side)
        {
            if (!HasBody || BottomAltitude > adjacentNode.GetMinAltitude(side)) return false;
            return HelperFunctions.GetAffectedCorners(side).All(x => Altitude[HelperFunctions.GetMirroredCorner(x, side)] >= adjacentNode.Altitude[x]);
        }

        private void AddBlockWall(List<Wall> oldWalls, List<DynamicNode> adjacentNodes, Direction side, int altitude, WallShapeDef shape, bool isMirrored, int height, bool isConnectedToTop)
        {
            // Keep the existing wall if nothing changed, else create a new one
            WallMaterialDef material = GetBlockWallMaterial(side, altitude);
            Wall wall = oldWalls.FirstOrDefault(x => x.Side == side && x.MinAltitude == altitude && x.Shape == shape && x.IsMirrored == isMirrored && x.Height == height);
            if (wall == null) wall = new Wall(World, this, new Vector3Int(WorldCoordinates.x, altitude, WorldCoordinates.y), side, shape, material, isMirrored, height);
            wall.SetMaterial(material);

            // The wall gets revealed by this node and by the node in front of it
            List<BlockmapNode> revealingNodes = new List<BlockmapNode>();
            if (isConnectedToTop) revealingNodes.Add(this);
            DynamicNode nodeInFront = adjacentNodes.LastOrDefault(x => !x.IsVoid && x.GetMinAltitude(HelperFunctions.GetOppositeDirection(side)) <= wall.MaxAltitude);
            if (nodeInFront != null) revealingNodes.Add(nodeInFront);
            wall.SetRevealingNodes(revealingNodes);

            BlockWalls.Add(wall);
        }

        /// <summary>
        /// Returns the solid (not sloped) block wall on the given side and altitude, or null if there is none.
        /// </summary>
        public Wall GetSolidBlockWall(Direction side, int altitude) => BlockWalls.FirstOrDefault(x => x.Side == side && x.MinAltitude == altitude && x.Shape == WallShapeDefOf.Solid);

        private WallMaterialDef GetBlockWallMaterial(Direction side, int altitude) => blockWallMaterials.TryGetValue((side, altitude), out WallMaterialDef changedMaterial) ? changedMaterial : World.CliffMaterial;

        /// <summary>
        /// Gives all block walls that are new after raising this node the material of the wall that was previously at the top of the same side.
        /// </summary>
        private void ExtendBlockWallMaterials(Dictionary<Direction, int> previousAltitude)
        {
            if (blockWallMaterials.Count == 0) return; // Everything has the default material

            foreach (Direction side in HelperFunctions.GetSides())
            {
                int previousTopAltitude = GetTopBlockWallAltitude(previousAltitude, side);
                int newTopAltitude = GetTopBlockWallAltitude(Altitude, side);
                WallMaterialDef material = previousTopAltitude >= BottomAltitude ? GetBlockWallMaterial(side, previousTopAltitude) : World.CliffMaterial;

                for (int i = previousTopAltitude + 1; i <= newTopAltitude; i++) SetBlockWallMaterial(side, i, material);
            }
        }

        /// <summary>
        /// Returns the altitude of the topmost block wall on the given side for a node with the given corner altitudes. A sloped wall counts as one wall starting at the lower corner.
        /// </summary>
        private int GetTopBlockWallAltitude(Dictionary<Direction, int> altitude, Direction side)
        {
            List<int> cornerAltitudes = HelperFunctions.GetAffectedCorners(side).Select(x => altitude[x]).ToList();
            int minAltitude = cornerAltitudes.Min();
            return cornerAltitudes.Max() > minAltitude ? minAltitude : minAltitude - 1;
        }

        public void SetBlockWallMaterial(Direction side, int altitude, WallMaterialDef material)
        {
            if (material == World.CliffMaterial) blockWallMaterials.Remove((side, altitude)); // Default material
            else blockWallMaterials[(side, altitude)] = material;
        }

        /// <summary>
        /// Sets the material of all block walls that are higher than the ground around this node.
        /// </summary>
        public void SetBlockWallMaterials(WallMaterialDef material)
        {
            int lowestAltitude = GetAdjacentGroundNodes8().Min(n => n.BaseAltitude);
            foreach (Direction side in HelperFunctions.GetSides())
                for (int i = lowestAltitude; i < MaxAltitude; i++)
                    SetBlockWallMaterial(side, i, material);
        }

        /// <summary>
        /// Hands over the changed materials of all block walls below the given altitude to another node on the same coordinate.
        /// </summary>
        public void TransferBlockWallMaterials(DynamicNode targetNode, int maxAltitude)
        {
            // Clear leftovers of blocks that the target node had there before
            foreach ((Direction Side, int Altitude) key in targetNode.blockWallMaterials.Keys.Where(x => x.Altitude < maxAltitude).ToList()) targetNode.blockWallMaterials.Remove(key);

            foreach ((Direction Side, int Altitude) key in blockWallMaterials.Keys.Where(x => x.Altitude < maxAltitude).ToList())
            {
                targetNode.blockWallMaterials[key] = blockWallMaterials[key];
                blockWallMaterials.Remove(key);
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

            // Check if the change would fully close the gap to the solid body above, or remove everything solid below this node
            DynamicNode mergingNode = HasBody && newBaseHeight == newMaxHeight ? World.GetDynamicNodes(WorldCoordinates).FirstOrDefault(x => x != this && x.HasBody && x.BottomAltitude == newBaseHeight) : null;
            bool isVanishing = HasBody && newMaxHeight == BottomAltitude;
            if ((mergingNode != null || isVanishing) && TargetLadders.Count > 0) return false; // This node will be removed

            // Check if all heights are within allowed values
            if (newAltitude.Values.Any(x => x < 0)) return false;
            if (newAltitude.Values.Any(x => x > World.MAX_ALTITUDE)) return false;

            // Check that is not passing through another node (meaning that one needs to be clearly above the other)
            List<BlockmapNode> nodesOnCoordinate = World.GetNodes(WorldCoordinates);
            foreach (BlockmapNode node in nodesOnCoordinate)
            {
                if (node == this || node == mergingNode) continue;
                if (!World.IsAbove(newAltitude, node.Altitude) && !World.IsAbove(node.Altitude, newAltitude)) return false;
            }

            // Check if no more than 2 corners would overlap with another node
            foreach (BlockmapNode node in nodesOnCoordinate)
            {
                if (node == this || node == mergingNode) continue;
                if (World.GetNumOverlappingCorners(newAltitude, node.Altitude) > 2) return false;
            }

            // Check that we stay below the solid bodies above and don't touch their flat underside with more than 2 corners
            foreach (DynamicNode node in World.GetDynamicNodes(WorldCoordinates))
            {
                if (node == this || node == mergingNode) continue;
                if (!node.HasBody || !node.IsAbove(this)) continue;
                if (newMaxHeight > node.BottomAltitude) return false;
                if (newAltitude.Values.Count(x => x == node.BottomAltitude) > 2) return false;
            }

            // Check that the own solid body doesn't get inverted
            if (HasBody && newBaseHeight < BottomAltitude) return false;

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
                                if (nodeAbove.GetUndersideAltitude(corner) < newFenceHeights[corner]) return false;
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

            ExtendBlockWallMaterials(preChange);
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
                Dictionary<Direction, int> previousAltitude = Altitude;
                Altitude = newHeights;
                ExtendBlockWallMaterials(previousAltitude);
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
                Dictionary<Direction, int> previousAltitude = new Dictionary<Direction, int>(Altitude);
                foreach (Direction dir in HelperFunctions.GetCorners())
                    Altitude[dir] = newAltitude[dir];

                ExtendBlockWallMaterials(previousAltitude);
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

        /// <summary>
        /// Fills everything between this node and the given altitude with solid matter.
        /// </summary>
        public void SetBody(int bottomAltitude)
        {
            hasBody = true;
            this.bottomAltitude = bottomAltitude;
            Chunk.SortDynamicNodes(LocalCoordinates); // This node may have become the ground node or stopped being it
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

        /// <summary>
        /// Returns if this node is not drawn because it is above the current vision cutoff.
        /// <br/>Solid bodies are drawn up to the top of the cells on the cutoff altitude, so a node lying exactly there is still drawn.
        /// </summary>
        public bool IsHiddenByVisionCutoff => World.DisplaySettings.IsVisionCutoffEnabled && BaseAltitude > World.DisplaySettings.VisionCutoffAltitude + (HasBody ? 1 : 0);

        public override VisibilityType GetVisibility(Actor activeVisionActor)
        {
            // Check if we need to hide because of vision cutoff
            if (IsHiddenByVisionCutoff) return VisibilityType.Unrevealed;

            return base.GetVisibility(activeVisionActor);
        }

        /// <summary>
        /// Returns the visibility of the flat face that closes the solid body of this node where the vision cutoff cuts through it. Unrevealed if it doesn't get cut.
        /// </summary>
        public VisibilityType GetCutFaceVisibility(Actor activeVisionActor)
        {
            if (!HasBody || !IsHiddenByVisionCutoff) return VisibilityType.Unrevealed;
            if (BottomAltitude > World.DisplaySettings.VisionCutoffAltitude) return VisibilityType.Unrevealed; // Full body is hidden

            return base.GetVisibility(activeVisionActor);
        }

        public override bool IsImpassable(Direction dir = Direction.None)
        {
            if (IsCenterUnderWater) return true;
            if (IsVoid) return true;
            return base.IsImpassable(dir);
        }

        public bool IsCenterUnderWater => (WaterNode != null && MeshCenterWorldPosition.y < WaterNode.WaterBody.WaterSurfaceWorldHeight);

        /// <summary>
        /// Returns if this node leads out of the water that covers a part of it.
        /// </summary>
        public bool IsShore => WaterNode != null && !IsCenterUnderWater && BaseAltitude <= WaterNode.WaterBody.ShoreHeight;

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
            SaveLoadManager.SaveOrLoadBlockWallMaterials(ref blockWallMaterials, "blockWallMaterials");
        }

        #endregion
    }
}
