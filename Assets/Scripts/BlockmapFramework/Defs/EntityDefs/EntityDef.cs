using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// The blueprint of an entity.
    /// </summary>
    public class EntityDef : Def
    {
        /// <summary>
        /// The class that will be instantiated when making entity.
        /// </summary>
        public Type EntityClass { get; init; } = typeof(Entity);

        /// <summary>
        /// Definitions of how this entity is rendered in the world.
        /// </summary>
        public EntityRenderProperties RenderProperties { get; init; } = null;

        /// <summary>
        /// Components that add custom behaviour to this entity.
        /// </summary>
        public List<CompProperties> Components { get; init; } = new();

        /// <summary>
        /// How far this entity can see.
        /// </summary>
        public float VisionRange { get; init; } = 0f;

        /// <summary>
        /// How this entity sees, if it's different from the rest of the world. Null means that it uses the VisionMode of the world. Can be changed for a single entity with Entity.SetVisionModeOverride().
        /// </summary>
        public VisionMode? VisionModeOverride { get; init; } = null;

        /// <summary>
        /// If true, this entity also sees invisible entities within its vision.
        /// </summary>
        public bool SeesInvisible { get; init; } = false;

        /// <summary>
        /// The maximum bounds of this entity in all 3 dimensions.
        /// </summary>
        public Vector3Int Dimensions { get; init; } = new Vector3Int(1, 1, 1);

        /// <summary>
        /// The exact shape of the entity within its dimensions, if it isn't a simple box: different heights and blocked parts per node.
        /// </summary>
        public EntityShape Shape { get; init; } = new();

        /// <summary>
        /// If true, characters can never move on nodes that the entity occupies.
        /// <br/>Needs to be false for entities that only block some parts of their nodes, see EntityShape.BlockedParts.
        /// </summary>
        public bool Impassable { get; init; } = true;

        /// <summary>
        /// The amount the entity increases the cost when traversing a node that it is on.
        /// </summary>
        public float MovementSlowdown { get; init; } = 0f;

        /// <summary>
        /// If true, the entity doesn't take up any space, so it can overlap with any other entity (like bushes). Only the same entity with the same rotation can't be placed twice on the same node.
        /// </summary>
        public bool IgnoresCollisions { get; init; } = false;

        /// <summary>
        /// How the entity can be climbed, on every side that it blocks. Null means that it can't be climbed.
        /// </summary>
        public EntityClimbProperties ClimbProperties { get; init; } = null;

        /// <summary>
        /// If true, the entity will block incoming vision rays and stuff behind will not be visible.
        /// <br/>If false, the entity will be see-through.
        /// </summary>
        public bool BlocksVision { get; init; } = true;

        /// <summary>
        /// How this entity affects the vision of other entities.
        /// </summary>
        public VisionColliderType VisionColliderType { get; init; } = VisionColliderType.EntityShape;

        /// <summary>
        /// How other actors can see this entity. Can be changed for a single entity with Entity.SetVisibilityMode().
        /// </summary>
        public VisibilityMode VisibilityMode { get; init; } = VisibilityMode.Normal;

        /// <summary>
        /// How much higher the highest point of the ground below the entity can be than the lowest one. 0 means that it needs completely flat ground, null that there is no limit.
        /// </summary>
        public int? MaxGroundAltitudeDifference { get; init; } = null;

        /// <summary>
        /// Flag if the height of this entity is not fixed and can have different values.
        /// </summary>
        public bool VariableHeight { get; init; } = false;

        /// <summary>
        /// What actors remember about this entity when they don't see it right now.
        /// </summary>
        public ExploredBehaviour ExploredBehaviour { get; init; } = ExploredBehaviour.ForgetWhenGone;

        /// <summary>
        /// How the entity behaves around water - if and how it can exist on water.
        /// </summary>
        public WaterBehaviour WaterBehaviour { get; init; } = WaterBehaviour.Forbidden;

        /// <summary>
        /// Flag, if this entity can exist in the inventory of other entities.
        /// </summary>
        public bool CanBeHeldByOtherEntities { get; init; } = false;

        /// <summary>
        /// Returns the icon of the given variant. If it has no own one or if there are no variants, that's the icon of this def.
        /// </summary>
        public Sprite GetUiSprite(int variantIndex)
        {
            Sprite variantSprite = RenderProperties.Variants.Count > 0 ? RenderProperties.Variants[variantIndex].UiSprite : null;
            return variantSprite != null ? variantSprite : UiSprite;
        }

        /// <summary>
        /// Creates a new EntityDef.
        /// </summary>
        public EntityDef() { }

        /// <summary>
        /// Creates a deep copy of another EntityDef.
        /// </summary>
        public EntityDef(EntityDef orig)
        {
            // Base Def
            DefName = orig.DefName;
            Label = orig.Label;
            Description = orig.Description;
            UiSprite = orig.UiSprite;

            // EntityDef
            EntityClass = orig.EntityClass;
            RenderProperties = new EntityRenderProperties(orig.RenderProperties);
            BlocksVision = orig.BlocksVision;
            VisionColliderType = orig.VisionColliderType;
            VisibilityMode = orig.VisibilityMode;
            VisionRange = orig.VisionRange;
            VisionModeOverride = orig.VisionModeOverride;
            SeesInvisible = orig.SeesInvisible;
            Dimensions = new Vector3Int(orig.Dimensions.x, orig.Dimensions.y, orig.Dimensions.z);
            Shape = new EntityShape(orig.Shape);
            Impassable = orig.Impassable;
            MovementSlowdown = orig.MovementSlowdown;
            IgnoresCollisions = orig.IgnoresCollisions;
            ClimbProperties = orig.ClimbProperties == null ? null : new EntityClimbProperties(orig.ClimbProperties);
            MaxGroundAltitudeDifference = orig.MaxGroundAltitudeDifference;
            VariableHeight = orig.VariableHeight;
            ExploredBehaviour = orig.ExploredBehaviour;
            WaterBehaviour = orig.WaterBehaviour;
            CanBeHeldByOtherEntities = orig.CanBeHeldByOtherEntities;

            Components = orig.Components.Select(c => c.Clone()).ToList();
        }


        /// <summary>
        /// If true, the entity only stands on some sides of its nodes (like a door), so it only takes up these and other entities can be next to it on the same node.
        /// </summary>
        public bool IsOnNodeSides => Shape.BlockedParts.Count > 0 && Shape.BlockedParts.Values.All(parts => !parts.Contains(Direction.None));

        /// <summary>
        /// If true, the bottom and top of the entity follow the shape of the node it is on.
        /// </summary>
        public bool FollowsGround => RenderProperties.PositionType == PositionType.FollowGround;

        public bool HasCompProperties<T>()
        {
            return Components != null && Components.Any(c => c is T);
        }

        /// <summary>
        /// Retrieve specific CompProperties of this def. Throws an error if it doesn't have it.
        /// </summary>
        public T GetCompProperties<T>() where T : CompProperties
        {
            if (Components != null)
            {
                int i = 0;
                for (int count = Components.Count; i < count; i++)
                {
                    if (Components[i] is T result)
                    {
                        return result;
                    }
                }
            }
            throw new System.Exception($"CompProperties {typeof(T)} not found on EntityDef {Label}. EntityDef has {Components.Count} CompProperties.");
        }

        public override bool Validate()
        {
            if (RenderProperties.RenderType == EntityRenderType.Batch && (Dimensions.x > 1 || Dimensions.z > 1)) ThrowValidationError("x and z dimensions must be 1 for batch-rendered entities.");
            if (VisionColliderType == VisionColliderType.EntityShape && Shape.OverrideHeights.Any(x => x.Value > Dimensions.y)) ThrowValidationError("The height of a vision collider cannot be higher than the height of the entity.");
            if (Impassable && MovementSlowdown > 0f) ThrowValidationError("An EntityDef can not have a MovementSlowdown when it is impassable. It's either or.");
            if (Impassable && Shape.BlockedParts.Count > 0) ThrowValidationError("An EntityDef can not have blocked parts when it is impassable, since it already blocks everything. It's either or.");
            if (IgnoresCollisions && (Impassable || Shape.BlockedParts.Count > 0)) ThrowValidationError("An EntityDef can not ignore collisions when it blocks something.");
            if (!Shape.FitsInto(Dimensions)) ThrowValidationError("The Shape can not define anything outside of the dimensions of the entity.");
            if (VisionColliderType == VisionColliderType.NodeBased && BlocksVision) ThrowValidationError("Can not block vision when the visibility is node-based.");

            if (VisionModeOverride == VisionMode.Off) ThrowValidationError("Vision can only be turned off for the whole world. Set the VisionRange to 0 instead.");

            if (RenderProperties.PositionType == PositionType.Custom && RenderProperties.GetWorldPositionFunction == EntityManager.GetWorldPosition) ThrowValidationError("GetWorldPositionFunction needs to be set to a custom function if PositionType is set to Custom.");
            if (RenderProperties.PositionType != PositionType.Custom && RenderProperties.GetWorldPositionFunction != EntityManager.GetWorldPosition) ThrowValidationError("GetWorldPositionFunction cannot be changed if PositionType is not set to Custom.");
            if (FollowsGround && RenderProperties.RenderType != EntityRenderType.Batch) ThrowValidationError("Only batch-rendered entities can follow the ground.");
            if (RenderProperties.PositionType == PositionType.CenterPoint && (Dimensions.x != 1 || Dimensions.z != 1)) ThrowValidationError("CenterPoint positioning is only implemented for 1x1 entities atm.");

            if (Shape.HasNodes) ValidateNodes();

            foreach (CompProperties props in Components)
                if(!props.Validate(this))
                    return false;

            return base.Validate();
        }

        /// <summary>
        /// Checks if everything about this entity works together with having own nodes (see EntityShape.TopSurface and EntityShape.Nodes).
        /// </summary>
        private void ValidateNodes()
        {
            // The nodes need to stay where they are
            if (typeof(MovingEntity).IsAssignableFrom(EntityClass) || HasCompProperties<CompProperties_Movement>()) ThrowValidationError("Entities with own nodes can't move.");
            if (HasCompProperties<CompProperties_States>()) ThrowValidationError("Entities with own nodes can't have states.");
            if (CanBeHeldByOtherEntities) ThrowValidationError("Entities with own nodes can't be held by other entities.");
            if (VariableHeight) ThrowValidationError("Entities with own nodes can't have a variable height.");

            // The nodes need to be on whole altitudes
            if (RenderProperties.PositionType != PositionType.LowestPoint && RenderProperties.PositionType != PositionType.HighestPoint) ThrowValidationError("The PositionType of entities with own nodes must be LowestPoint or HighestPoint, because their nodes need to be on whole altitudes.");
            if (WaterBehaviour == WaterBehaviour.HalfBelowWaterSurface) ThrowValidationError("Entities with own nodes can't be half below the water surface, because their nodes need to be on whole altitudes.");

            // The nodes get seen, remembered and hovered together with the entity
            if (RenderProperties.RenderType != EntityRenderType.StandaloneModel && RenderProperties.RenderType != EntityRenderType.StandaloneGenerated) ThrowValidationError("Entities with own nodes must have standalone rendering.");
            if (VisibilityMode == VisibilityMode.Invisible) ThrowValidationError("Entities with own nodes can't be invisible.");
            if (ExploredBehaviour != ExploredBehaviour.ForgetWhenGone) ThrowValidationError("The ExploredBehaviour of entities with own nodes must be ForgetWhenGone.");

            // Only the top of solid entities is supported at the moment
            if (!Impassable) ThrowValidationError("Entities with own nodes must be impassable.");
            if (Shape.Nodes.Select(n => n.Coordinates).Distinct().Count() != Shape.Nodes.Count) ThrowValidationError("An entity can only have one node on each of its coordinates.");

            List<Direction> corners = HelperFunctions.GetCorners();
            foreach (EntityNodeProperties node in Shape.GetNodes(Dimensions))
            {
                if (node.SurfaceDef == null) ThrowValidationError($"The node of the entity on {node.Coordinates} has no surface.");
                if (node.SurfaceDef.Impassable || node.SurfaceDef == SurfaceDefOf.Water || node.SurfaceDef == SurfaceDefOf.Void) ThrowValidationError($"The node of the entity on {node.Coordinates} can't have the surface {node.SurfaceDef.DefName}.");
                if (node.Altitude.Count != corners.Count || corners.Any(c => !node.Altitude.ContainsKey(c))) ThrowValidationError($"The node of the entity on {node.Coordinates} needs exactly one altitude for each of the 4 corners.");
                if (node.Altitude.Values.Min() < 0 || node.Altitude.Values.Max() != Shape.GetHeight(node.Coordinates, defaultHeight: Dimensions.y)) ThrowValidationError($"The highest corner of the node on {node.Coordinates} must be exactly as high as the entity there, and no corner can be below it.");
                foreach (Direction side in HelperFunctions.GetSides())
                {
                    List<Direction> sideCorners = HelperFunctions.GetAffectedCorners(side);
                    if (Mathf.Abs(node.Altitude[sideCorners[0]] - node.Altitude[sideCorners[1]]) > World.MAX_NODE_STEEPNESS) ThrowValidationError($"The node of the entity on {node.Coordinates} is too steep.");
                }
            }
        }

        public override void ResolveReferences()
        {
            foreach (CompProperties props in Components) props.ResolveReferences();
        }
    }

    /// <summary>
    /// What actors remember about an entity when they don't see it right now.
    /// <br/>In all cases, they always know where it really is while they see it, and forget it if they see the place where they last saw it after it was removed from the world.
    /// </summary>
    public enum ExploredBehaviour
    {
        /// <summary>
        /// Actors remember where they have last seen it, until they see that place again and it isn't there anymore.
        /// </summary>
        ForgetWhenGone,

        /// <summary>
        /// Actors always remember where they have last seen it, even if they know that it isn't there anymore. Useful for characters, to know where they disappeared.
        /// </summary>
        KeepLastSeen,

        /// <summary>
        /// Actors don't remember it. It is either visible or unexplored.
        /// </summary>
        None
    }

    public enum WaterBehaviour
    {
        /// <summary>
        /// The entity can be placed on water and will be fully above the water surface.
        /// </summary>
        AboveWater,

        /// <summary>
        /// The entity can be placed on water and will be sink halway below the water surface.
        /// <br/>Useful to simulate swimming characters.
        /// </summary>
        HalfBelowWaterSurface,

        /// <summary>
        /// The entity cannot be placed on water.
        /// </summary>
        Forbidden
    }
}
