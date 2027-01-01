using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static BlockmapFramework.GlobalEntityDefs;

namespace BlockmapFramework
{
    public static class FenceEntityDefs
    {
        public static List<EntityDef> GetDefs()
        {
            // Base defs

            EntityDef FenceBase = new EntityDef()
            {
                VariableHeight = true,
                Impassable = false,
                BlocksVision = false,
                VisionColliderType = VisionColliderType.NodeBased,
                ClimbProperties = new EntityClimbProperties(),
                RenderProperties = new EntityRenderProperties()
                {
                    RenderType = EntityRenderType.Batch,
                    PositionType = PositionType.FollowGround,
                },
            };

            // Final defs

            return new List<EntityDef>()
            {
                new EntityDef(FenceBase)
                {
                    DefName = "WoodenFence",
                    Label = "wooden fence",
                    Description = "A simple wooden fence.",
                    UiSprite = HelperFunctions.TextureToSprite(ThumbnailPath + "Fences/WoodenFence"),
                    Shape = new EntityShape()
                    {
                        BlockedParts = new Dictionary<Vector2Int, List<Direction>>()
                        {
                            { new Vector2Int(0, 0), new List<Direction>() { Direction.N } },
                        },
                    },
                    RenderProperties = new EntityRenderProperties(FenceBase.RenderProperties)
                    {
                        BatchRenderFunction = MeshGen_WoodenFence.DrawSide,
                    },
                },

                new EntityDef(FenceBase)
                {
                    DefName = "WoodenFence_Corner",
                    Label = "wooden fence corner",
                    Description = "A single post on the corner of a node, to close the gap between two fences.",
                    UiSprite = HelperFunctions.TextureToSprite(ThumbnailPath + "Fences/WoodenFence"),
                    Shape = new EntityShape()
                    {
                        BlockedParts = new Dictionary<Vector2Int, List<Direction>>()
                        {
                            { new Vector2Int(0, 0), new List<Direction>() { Direction.NE } },
                        },
                    },
                    RenderProperties = new EntityRenderProperties(FenceBase.RenderProperties)
                    {
                        BatchRenderFunction = MeshGen_WoodenFence.DrawCorner,
                    },
                },
            };
        }
    }

    public static partial class EntityDefOf
    {
        public static EntityDef WoodenFence;
        public static EntityDef WoodenFence_Corner;
    }
}
