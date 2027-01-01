using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// <br/>An instance represents one wall on a single world cell covering a specific direction (side, corner or full cell).
    /// <br/>Each wall consist of a combination of a WallShape and a WallMaterial, which together define how the wall looks and acts.
    /// <br/>Walls exist on their own seperate 3d grid and are not bound to nodes.
    /// <br/>The exception are block walls, which are the outside faces of the solid body below a DynamicNode. They are generated automatically and not saved (see DynamicNode.RebuildBlockWalls).
    /// </summary>
    public class Wall : WorldDatabaseObject, IClimbable, IVisionTarget, ISaveAndLoadable
    {
        private World World;

        private int id;
        public override int Id => id;

        /// <summary>
        /// The world cell coordiantes of the wall.
        /// </summary>
        public Vector3Int GlobalCellCoordinates;
        public int MinAltitude => GlobalCellCoordinates.y;
        public int MaxAltitude => MinAltitude + Height - 1;
        public Vector3Int LocalCellCoordinates => World.GetLocalCellCoordinates(GlobalCellCoordinates);
        public Vector2Int WorldCoordinates { get; private set; }
        public Chunk Chunk => World.GetChunk(WorldCoordinates);
        public Vector3 CellCenterWorldPosition => new Vector3(GlobalCellCoordinates.x + 0.5f, (GlobalCellCoordinates.y + (Height * 0.5f)) * World.NodeHeight, GlobalCellCoordinates.z + 0.5f);

        /// <summary>
        /// The side within the cell this wall covers.
        /// </summary>
        public Direction Side;
        public Direction OppositeSide => HelperFunctions.GetOppositeDirection(Side);

        /// <summary>
        /// The shape of this wall (i.e. solid, window).
        /// </summary>
        public WallShapeDef Shape;

        /// <summary>
        /// The material this wall is made of.
        /// </summary>
        public WallMaterialDef Material;

        /// <summary>
        /// Flag if this is the mirrored version of the wall piece.
        /// </summary>
        public bool IsMirrored;

        /// <summary>
        /// How many cells high this wall is. Always 1, except for sloped block walls.
        /// </summary>
        public int Height { get; private set; } = 1;

        /// <summary>
        /// The node whose solid body this wall is an outside face of. Null for all walls that are not block walls.
        /// </summary>
        public DynamicNode BlockNode { get; private set; }
        public bool IsBlockWall => BlockNode != null;

        /// <summary>
        /// All nodes that automatically reveal this wall when they are visible or explored. Only used for block walls.
        /// </summary>
        public List<BlockmapNode> RevealingNodes { get; private set; } = new List<BlockmapNode>();

        /// <summary>
        /// The wall piece that is right on the other side of this wall.
        /// </summary>
        public Wall OppositeWall { get; private set; }

        /// <summary>
        /// The wall column this wall is currently part of. Null until the world systems have been updated after building the wall.
        /// </summary>
        public WallColumn Column { get; private set; }

        /// <summary>
        /// The room on the inside (node the wall is part of) of this wall piece.
        /// </summary>
        public Room InteriorRoom { get; private set; }

        /// <summary>
        /// The room on the outside (adjacent node of wall) of this wall piece.
        /// </summary>
        public Room ExteriorRoom => OppositeWall?.InteriorRoom;

        /// <summary>
        /// Zones that this wall is inside of
        /// </summary>
        public List<Zone> Zones = new List<Zone>();

        /// <summary>
        /// Block walls have no width because they are only the outside face of something solid.
        /// </summary>
        public float Width => IsBlockWall ? 0f : Shape.Width;

        // IClimbable
        public ClimbingCategory ClimbSkillRequirement => Material.ClimbSkillRequirement;
        public float ClimbCostUp => Material.ClimbCostUp;
        public float ClimbCostDown => Material.ClimbCostDown;
        public float ClimbTransformOffset => Width;
        public Direction ClimbSide => Side;
        public bool IsClimbable => Shape.IsClimbable && ClimbSkillRequirement != ClimbingCategory.Unclimbable;

        /// <summary>
        /// True if this wall doesn't exist anymore. It is still drawn for all actors that explored it, until they see its place again and forget it.
        /// </summary>
        public bool IsRemoved { get; private set; }

        #region Init

        public Wall() { }
        public Wall(World world, int id, Vector3Int globalCellCoordinates, Direction side, WallShapeDef shape, WallMaterialDef material, bool mirrored)
        {
            World = world;
            this.id = id;
            GlobalCellCoordinates = globalCellCoordinates;
            WorldCoordinates = new Vector2Int(GlobalCellCoordinates.x, GlobalCellCoordinates.z);
            Side = side;
            Shape = shape;
            Material = material;
            IsMirrored = mirrored;

            if ((Shape.IsCornerShape && HelperFunctions.IsSide(Side)) || !Shape.IsCornerShape && HelperFunctions.IsCorner(Side)) throw new System.Exception("Invalid wall side error. " + Shape.Label + " is not allowed to build in the direction " + Side.ToString());
        }

        /// <summary>
        /// Constructor for block walls.
        /// </summary>
        public Wall(World world, DynamicNode blockNode, Vector3Int globalCellCoordinates, Direction side, WallShapeDef shape, WallMaterialDef material, bool mirrored, int height) : this(world, id: -1, globalCellCoordinates, side, shape, material, mirrored)
        {
            BlockNode = blockNode;
            Height = height;
        }

        public override void PostLoad()
        {
            WorldCoordinates = new Vector2Int(GlobalCellCoordinates.x, GlobalCellCoordinates.z);
            World.RegisterWall(this, registerInWorld: false);
        }

        #endregion

        #region Actions

        public void AddZone(Zone z)
        {
            Zones.Add(z);

            // Explore walls for zone owner if zone provides vision
            if (z.ProvidesVision) AddExploredBy(z.Actor);
        }
        public void RemoveZone(Zone z)
        {
            Zones.Remove(z);
        }

        public void SetOppositeWall(Wall wall) => OppositeWall = wall;
        public void SetColumn(WallColumn column) => Column = column;
        public void SetMaterial(WallMaterialDef material) => Material = material;
        public void SetRevealingNodes(List<BlockmapNode> nodes) => RevealingNodes = nodes;
        public void SetInteriorRoom(Room room) => InteriorRoom = room;

        /// <summary>
        /// Gets called when this wall is removed from the world. Everyone who sees it right now knows that it's gone.
        /// </summary>
        public void OnRemoved()
        {
            foreach (Actor actor in World.GetAllActors().Where(a => IsVisibleBy(a))) RemoveExploredBy(actor);
            IsRemoved = true;
        }

        #endregion

        #region Vision Target

        private HashSet<Actor> ExploredBy = new HashSet<Actor>();
        private HashSet<Entity> SeenBy = new HashSet<Entity>();

        public void AddVisionBy(Entity e)
        {
            if (IsRemoved) // Only its place is seen
            {
                RemoveExploredBy(e.Actor);
                return;
            }

            ExploredBy.Add(e.Actor);
            SeenBy.Add(e);
        }
        public void RemoveVisionBy(Entity e)
        {
            SeenBy.Remove(e);
        }
        public void AddExploredBy(Actor p)
        {
            ExploredBy.Add(p);
        }
        public void RemoveExploredBy(Actor p)
        {
            ExploredBy.Remove(p);
        }

        public bool IsVisibleBy(Actor actor) // Called for each wall when drawing a chunk, so no LINQ
        {
            if (IsRemoved) return false;
            if (World.SeesEverything(actor)) return true;
            foreach (Zone z in Zones) if (z.ProvidesVision && z.Actor == actor) return true; // Wall is in a zone of actor that provides vision
            foreach (Entity e in SeenBy) if (e.Actor == actor) return true; // Wall is seen by an entity of given actor
            foreach (BlockmapNode n in RevealingNodes) if (n.IsVisibleBy(actor)) return true; // A node next to this block wall is visible

            return false;
        }
        public bool IsExploredBy(Actor actor)
        {
            if (World.SeesEverything(actor)) return !IsRemoved;
            if (ExploredBy.Contains(actor)) return true;
            foreach (BlockmapNode n in RevealingNodes) if (n.IsExploredBy(actor)) return true; // A node next to this block wall is explored

            return false;
        }

        /// <summary>
        /// Returns if any actor knows this wall.
        /// </summary>
        public bool IsExplored => ExploredBy.Count > 0;

        #endregion

        #region Getters

        public virtual string Label => Material.Label + " " + Shape.Label;
        public string LabelCapWord => Label.CapitalizeEachWord();
        public virtual string Description => Shape.Description;

        public Vector3 GetCenterWorldPosition()
        {
            Vector3 cellCenter = CellCenterWorldPosition;
            if (IsBlockWall && Shape == WallShapeDefOf.Slope) cellCenter.y -= Height * World.NodeHeight * 0.25f; // Center would be exactly on the sloped edge

            Vector3 directionOffset = Side switch
            {
                Direction.N => new Vector3(0f, 0f, 0.5f - (Width/2)),
                Direction.E => new Vector3(0.5f - (Width / 2), 0f, 0f),
                Direction.S => new Vector3(0f, 0f, -(0.5f - (Width / 2))),
                Direction.W => new Vector3(-(0.5f - (Width / 2)), 0f, 0f),
                Direction.NW => new Vector3(-(0.5f - (Width / 2)), 0f, 0.5f - (Width / 2)),
                Direction.NE => new Vector3(0.5f - (Width / 2), 0f, 0.5f - (Width / 2)),
                Direction.SW => new Vector3(-(0.5f - (Width / 2)), 0f, -(0.5f - (Width / 2))),
                Direction.SE => new Vector3(0.5f - (Width / 2), 0f, -(0.5f - (Width / 2))),
                _ => throw new System.Exception("Direction not handled")
            };

            return cellCenter + directionOffset;
        }

        public bool BlocksVision => Shape.BlocksVision;

        /// <summary>
        /// Returns the visibility of this wall taking into account the given active vision actor and current world display settings.
        /// </summary>
        public VisibilityType GetVisibility(Actor activeVisionActor)
        {
            // Check if we need to hide because of vision cutoff (block walls are cut together with the node they belong to)
            WorldDisplaySettings displaySettings = Chunk.World.DisplaySettings;
            if (IsBlockWall && BlockNode.IsHiddenByVisionCutoff && MinAltitude > displaySettings.VisionCutoffAltitude) return VisibilityType.Unrevealed;

            if (!IsBlockWall && displaySettings.VisionCutoffMode == VisionCutoffMode.AbsoluteCutoff)
            {
                if (MinAltitude > displaySettings.VisionCutoffAltitude) return VisibilityType.Unrevealed;
            }


            if (!IsBlockWall && displaySettings.VisionCutoffMode == VisionCutoffMode.RoomPerspectiveCutoff && displaySettings.PerspectiveVisionCutoffTarget != null && MinAltitude > displaySettings.VisionCutoffAltitude)
            {
                if (MinAltitude > displaySettings.VisionCutoffAltitude + displaySettings.VisionCutoffPerpectiveHeight) return VisibilityType.Unrevealed;

                Room targetRoom = displaySettings.PerspectiveVisionCutoffTarget.OriginNode.Room;
                if (targetRoom != null)
                {
                    // Check if wall is part of the room the target is in
                    if (InteriorRoom == targetRoom)
                    {
                        Direction cameraFacingDirection = BlockmapCamera.Instance.CurrentFacingDirection;
                        List<Direction> wallSidesToHide = HelperFunctions.GetAffectedDirections(HelperFunctions.GetOppositeDirection(cameraFacingDirection));

                        if (wallSidesToHide.Contains(Side)) return VisibilityType.Unrevealed;
                    }

                    else // Wall is not part of target room
                    {
                        // Check if wall is right on the other side of the room the target is in
                        if (OppositeWall != null && OppositeWall.InteriorRoom == targetRoom)
                        {
                            Direction cameraFacingDirection = BlockmapCamera.Instance.CurrentFacingDirection;
                            List<Direction> wallSidesToHide = HelperFunctions.GetAffectedDirections(cameraFacingDirection);

                            if (wallSidesToHide.Contains(Side)) return VisibilityType.Unrevealed;
                        }

                        // Check if wall is close to target room in the direction the camera is facing
                        int maxDistance = 2;
                        for (int i = 1; i <= maxDistance; i++)
                        {
                            Vector2Int coordinates = WorldCoordinates + HelperFunctions.GetDirectionVectorInt(BlockmapCamera.Instance.CurrentFacingDirection, distance: i);
                            if (targetRoom.WorldCoordinates.Contains(coordinates)) return VisibilityType.Unrevealed;
                        }
                    }
                }
            }

            // Else visibility is based on vision of actor (or the vision preview)
            bool isVisible = IsVisibleBy(activeVisionActor);
            if (!isVisible && !IsExploredBy(activeVisionActor)) return VisibilityType.Unrevealed;

            if (World.VisionPreview != null) isVisible = World.VisionPreview.IsWallVisible(this);
            return isVisible ? VisibilityType.Visible : VisibilityType.FogOfWar;
        }

        public override string ToString()
        {
            return (IsBlockWall ? "B" : "") + GlobalCellCoordinates.ToString() + " " + Side.ToString() + " " + Shape.Label + " " + Material.Label;
        }
        public string DebugInfoLong()
        {
            string text = "";

            text += $"Cell: {GlobalCellCoordinates}";
            text += $"\nSide: {Side}";
            text += $"\nShape: {Shape.LabelCap}";
            text += $"\nMaterial: {Material.LabelCap}";
            if (IsBlockWall) text += $"\nBlock of node: {BlockNode}";
            if (Column != null) text += $"\nColumn: {Column.MinAltitude} - {Column.MaxAltitude}";
            if(InteriorRoom != null) text += $"\nRoom (Int): {InteriorRoom.LabelCap}";
            if (OppositeWall != null) text += $"\nOpposite Wall: {OppositeWall}";

            return text;
        }

        #endregion

        #region Save / Load

        public virtual void ExposeDataForSaveAndLoad()
        {
            if (SaveLoadManager.IsLoading) World = SaveLoadManager.LoadingWorld;

            SaveLoadManager.SaveOrLoadPrimitive(ref id, "id");
            SaveLoadManager.SaveOrLoadDef(ref Material, "material");
            SaveLoadManager.SaveOrLoadDef(ref Shape, "shape");
            SaveLoadManager.SaveOrLoadVector3Int(ref GlobalCellCoordinates, "cell");
            SaveLoadManager.SaveOrLoadPrimitive(ref Side, "side");
            SaveLoadManager.SaveOrLoadPrimitive(ref IsMirrored, "isMirrored");
        }

        #endregion
    }
}
