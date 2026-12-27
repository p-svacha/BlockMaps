using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// The definition of a wall shape. Each wall consists of a combination of shape + material.
    /// </summary>
    public class WallShapeDef : Def
    {
        /// <summary>
        /// Flag if walls with this shape block vision.
        /// </summary>
        public bool BlocksVision { get; init; } = true;

        /// <summary>
        /// Flag if walls with this can be climbed.
        /// </summary>
        public bool IsClimbable { get; init; } = true;

        /// <summary>
        /// How much space of the node the wall takes up on the side (both in meters and %).
        /// </summary>
        public float Width { get; init; } = 0.1f;

        /// <summary>
        /// Flag if this shape is applicable in node corners instead of node sides.
        /// </summary>
        public bool IsCornerShape { get; init; } = false;

        /// <summary>
        /// The function that is used to draw a wall piece with this shape. The last parameter is the height in altitude steps, which is always 1 for shapes that can't be stretched.
        /// </summary>
        public Action<World, MeshBuilder, Vector3Int, Vector3Int, Direction, Material, bool, int> RenderFunction { get; init; } = null;
    }

    /// <summary>
    /// The collection of all WallShapeDefs that are useful globally for all projects.
    /// </summary>
    public static class GlobalWallShapeDefs
    {
        private static string PreviewSpriteBasePath => "Editor/Thumbnails/WallShapes/";

        public static List<WallShapeDef> Defs = new List<WallShapeDef>()
        {
            new WallShapeDef()
            {
                DefName = "Solid",
                Label = "solid",
                Description = "A solid wall side piece",
                UiSprite = Resources.Load<Sprite>(PreviewSpriteBasePath + "solid"),
                RenderFunction = (world, meshBuilder, globalCellPosition, localCellPosition, side, material, isMirrored, height) => WallMeshGenerator.DrawSolidWall(meshBuilder, localCellPosition, side, material, height),
            },

            new WallShapeDef()
            {
                DefName = "Corner",
                Label = "corner",
                Description = "A solid wall corner piece",
                UiSprite = Resources.Load<Sprite>(PreviewSpriteBasePath + "corner"),
                IsClimbable = false,
                IsCornerShape = true,
                RenderFunction = (world, meshBuilder, globalCellPosition, localCellPosition, side, material, isMirrored, height) => WallMeshGenerator.DrawCornerWall(meshBuilder, localCellPosition, side, material, height),
            },

            new WallShapeDef()
            {
                DefName = "Slope",
                Label = "slope",
                Description = "A solid wall side piece with a sloped top",
                UiSprite = Resources.Load<Sprite>(PreviewSpriteBasePath + "slope"),
                IsClimbable = false,
                RenderFunction = (world, meshBuilder, globalCellPosition, localCellPosition, side, material, isMirrored, height) => WallMeshGenerator.DrawSlopeWall(meshBuilder, localCellPosition, side, material, isMirrored),
            },

            new WallShapeDef()
            {
                DefName = "Window",
                Label = "window",
                Description = "A wall side piece with a see-through glass window",
                UiSprite = Resources.Load<Sprite>(PreviewSpriteBasePath + "window"),
                BlocksVision = false,
                RenderFunction = (world, meshBuilder, globalCellPosition, localCellPosition, side, material, isMirrored, height) => WallMeshGenerator.DrawWindowWall(world, meshBuilder, globalCellPosition, localCellPosition, side, material, isMirrored),
            },
        };
    }

    [DefOf]
    public static class WallShapeDefOf
    {
        public static WallShapeDef Solid;
        public static WallShapeDef Corner;
        public static WallShapeDef Window;
        public static WallShapeDef Slope;
    }
}
