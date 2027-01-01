using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    public static class WallMeshGenerator
    {
        public const float WallWidth = 0.1f;

        /// <summary>
        /// Block walls are drawn this much inside of the block, so that everything else lying on the border between two nodes (stairs, curbs, walls) is always drawn in front of them without z-fighting.
        /// </summary>
        private const float BLOCK_WALL_INSET = 0.002f;

        /// <summary>
        /// Block walls reach this much into the ground, so that there is no visible gap at the bottom because of the inset.
        /// </summary>
        private const float BLOCK_WALL_BOTTOM_EXTENSION = 0.02f;

        /// <summary>
        /// Values stored in the first component of UV2 of each vertex, read by the wall shaders.
        /// <br/>UV2 goes up to 1 in meshes that don't set it, so fog of war is a higher value than that.
        /// </summary>
        private const float VERTEX_VISIBLE = 0f;
        private const float VERTEX_FOG_OF_WAR = 2f;

        #region Full chunk mesh

        /// <summary>
        /// Adds all walls of a chunk that are visible or explored by the given actor to a MeshBuilder.
        /// <br/>Identical walls directly above each other within a wall column are drawn as one piece.
        /// </summary>
        public static void DrawWalls(Chunk chunk, MeshBuilder meshBuilder, Actor activeVisionActor)
        {
            foreach (List<WallColumn> columns in chunk.WallColumns.Values)
            {
                foreach (WallColumn column in columns) DrawWallColumn(meshBuilder, column, activeVisionActor);
            }

            if (chunk.World.DisplaySettings.IsVisionCutoffEnabled) DrawCutFaces(chunk, meshBuilder, activeVisionActor);
        }

        private static void DrawWallColumn(MeshBuilder meshBuilder, WallColumn column, Actor activeVisionActor)
        {
            List<Wall> walls = column.Walls;
            int index = 0;
            while (index < walls.Count)
            {
                Wall bottomWall = walls[index];
                VisibilityType vis = bottomWall.GetVisibility(activeVisionActor);

                // Get how many walls can be drawn together with this one
                int numWalls = 1;
                while (index + numWalls < walls.Count && CanBeDrawnTogether(bottomWall, walls[index + numWalls]) && walls[index + numWalls].GetVisibility(activeVisionActor) == vis) numWalls++;
                index += numWalls;

                if (vis == VisibilityType.Unrevealed) continue;

                // Draw
                int height = walls[index - 1].MaxAltitude - bottomWall.MinAltitude + 1;
                int firstVertex = meshBuilder.Vertices.Count;
                DrawWall(meshBuilder, bottomWall, height);
                SetVertexVisibility(meshBuilder, firstVertex, vis);
            }
        }

        /// <summary>
        /// Returns if two walls of the same column can be drawn as one higher piece. Only possible for shapes that look the same when stretched.
        /// </summary>
        private static bool CanBeDrawnTogether(Wall wall, Wall otherWall)
        {
            if (wall.Shape != WallShapeDefOf.Solid && wall.Shape != WallShapeDefOf.Corner) return false;
            return wall.Shape == otherWall.Shape && wall.Material == otherWall.Material;
        }

        /// <summary>
        /// Draws the flat faces that close all solid bodies where the vision cutoff cuts through them, so that you can't look inside.
        /// </summary>
        private static void DrawCutFaces(Chunk chunk, MeshBuilder meshBuilder, Actor activeVisionActor)
        {
            float worldHeight = (chunk.World.DisplaySettings.VisionCutoffAltitude + 1) * World.NodeHeight;

            foreach (List<DynamicNode> nodes in chunk.DynamicNodes)
            {
                foreach (DynamicNode node in nodes)
                {
                    VisibilityType vis = node.GetCutFaceVisibility(activeVisionActor);
                    if (vis == VisibilityType.Unrevealed) continue;

                    int submesh = meshBuilder.GetSubmesh(chunk.World.CliffMaterial.Material);
                    int firstVertex = meshBuilder.Vertices.Count;
                    float x = node.LocalCoordinates.x;
                    float z = node.LocalCoordinates.y;
                    meshBuilder.BuildPlane(submesh, new Vector3(x, worldHeight, z), new Vector3(x + 1f, worldHeight, z), new Vector3(x + 1f, worldHeight, z + 1f), new Vector3(x, worldHeight, z + 1f), Vector2.zero, Vector2.one);
                    SetVertexVisibility(meshBuilder, firstVertex, vis);
                }
            }
        }

        /// <summary>
        /// Stores the visibility in all vertices that have been added since the given index.
        /// </summary>
        private static void SetVertexVisibility(MeshBuilder meshBuilder, int firstVertex, VisibilityType vis)
        {
            Vector2 value = new Vector2(vis == VisibilityType.FogOfWar ? VERTEX_FOG_OF_WAR : VERTEX_VISIBLE, 0f);
            for (int i = firstVertex; i < meshBuilder.Vertices.Count; i++) meshBuilder.Vertices[i].UV2 = value;
        }

        #endregion

        #region Single wall pieces

        /// <summary>
        /// Adds the mesh of an existing wall to a MeshBuilder. Can be higher than the wall to draw identical walls above it as one piece.
        /// </summary>
        public static void DrawWall(MeshBuilder meshBuilder, Wall wall, int height)
        {
            if (wall.IsBlockWall) DrawBlockWall(meshBuilder, wall, height);
            else DrawWall(wall.Chunk.World, meshBuilder, wall.GlobalCellCoordinates, wall.LocalCellCoordinates, wall.Side, wall.Shape, wall.Material, wall.IsMirrored, height);
        }

        /// <summary>
        /// Adds the mesh of a single wall piece to a MeshBuilder. The height is in altitude steps.
        /// </summary>
        public static void DrawWall(World world, MeshBuilder meshBuilder, Vector3Int globalCellPosition, Vector3Int localCellPosition, Direction side, WallShapeDef shape, WallMaterialDef material, bool isMirrored, int height = 1)
        {
            shape.RenderFunction(world, meshBuilder, globalCellPosition, localCellPosition, side, material.Material, isMirrored, height);
        }

        /// <summary>
        /// Adds a stack of identical block walls with the given one at the bottom to a MeshBuilder. Only the outside face is drawn.
        /// </summary>
        private static void DrawBlockWall(MeshBuilder meshBuilder, Wall wall, int height)
        {
            int submesh = meshBuilder.GetSubmesh(wall.Material.Material);
            float endY = height * World.NodeHeight;

            if (wall.Shape == WallShapeDefOf.Solid)
            {
                bool standsOnGround = wall == wall.Column.Walls[0] && wall.MinAltitude > wall.BlockNode.BottomAltitude;
                float startY = standsOnGround ? -BLOCK_WALL_BOTTOM_EXTENSION : 0f;

                Vector3 p1 = new Vector3(0f, startY, BLOCK_WALL_INSET);
                Vector3 p2 = new Vector3(1f, startY, BLOCK_WALL_INSET);
                Vector3 p3 = new Vector3(1f, endY, BLOCK_WALL_INSET);
                Vector3 p4 = new Vector3(0f, endY, BLOCK_WALL_INSET);
                meshBuilder.BuildPlane(wall.LocalCellCoordinates, wall.Side, submesh, p1, p2, p3, p4);
            }
            else if (wall.Shape == WallShapeDefOf.Slope)
            {
                float startX = wall.IsMirrored ? 1f : 0f;
                float endX = wall.IsMirrored ? 0f : 1f;

                Vector3 p1 = new Vector3(startX, 0f, BLOCK_WALL_INSET);
                Vector3 p2 = new Vector3(endX, endY, BLOCK_WALL_INSET);
                Vector3 p3 = new Vector3(endX, 0f, BLOCK_WALL_INSET);
                meshBuilder.BuildTriangle(wall.LocalCellCoordinates, wall.Side, submesh, p1, p2, p3, !wall.IsMirrored);
            }
            else throw new System.Exception($"Wall shape {wall.Shape.DefName} is not supported for block walls.");
        }

        public static void DrawSolidWall(MeshBuilder meshBuilder, Vector3Int localCellPosition, Direction side, Material material, int height)
        {
            int submesh = meshBuilder.GetSubmesh(material);

            float startX = 0;
            float dimX = 1f;
            float startY = 0f;
            float dimY = height * World.NodeHeight;
            float startZ = 0f;
            float dimZ = WallWidth;
            Vector3 pos = new Vector3(startX, startY, startZ);
            Vector3 dim = new Vector3(dimX, dimY, dimZ);
            meshBuilder.BuildCube(localCellPosition, side, submesh, pos, dim);
        }

        public static void DrawCornerWall(MeshBuilder meshBuilder, Vector3Int localCellPosition, Direction side, Material material, int height)
        {
            int submesh = meshBuilder.GetSubmesh(material);

            float startX = 0;
            float dimX = WallWidth;
            float startY = 0f;
            float dimY = height * World.NodeHeight;
            float startZ = 0f;
            float dimZ = WallWidth;
            Vector3 pos = new Vector3(startX, startY, startZ);
            Vector3 dim = new Vector3(dimX, dimY, dimZ);
            meshBuilder.BuildCube(localCellPosition, side, submesh, pos, dim);
        }

        public static void DrawSlopeWall(MeshBuilder meshBuilder, Vector3Int localCellPosition, Direction side, Material material, bool isMirrored)
        {
            int submesh = meshBuilder.GetSubmesh(material);

            float startX = isMirrored ? 1f : 0f;
            float endX = isMirrored ? 0f : 1f;

            // Front triangle
            Vector3 ft1 = new Vector3(startX, 0f, 0f);
            Vector3 ft2 = new Vector3(endX, World.NodeHeight, 0f);
            Vector3 ft3 = new Vector3(endX, 0f, 0f);
            meshBuilder.BuildTriangle(localCellPosition, side, submesh, ft1, ft2, ft3, !isMirrored);

            // Back triangle
            Vector3 bt1 = new Vector3(startX, 0f, WallWidth);
            Vector3 bt2 = new Vector3(endX, World.NodeHeight, WallWidth);
            Vector3 bt3 = new Vector3(endX, 0f, WallWidth);
            meshBuilder.BuildTriangle(localCellPosition, side, submesh, bt1, bt2, bt3, isMirrored);

            // Side plane
            Vector3 sp1 = new Vector3(endX, 0f, 0f);
            Vector3 sp2 = new Vector3(endX, World.NodeHeight, 0f);
            Vector3 sp3 = new Vector3(endX, World.NodeHeight, WallWidth);
            Vector3 sp4 = new Vector3(endX, 0f, WallWidth);
            meshBuilder.BuildPlane(localCellPosition, side, submesh, sp1, sp2, sp3, sp4, !isMirrored);

            // Top sloped plane
            Vector3 tsp1 = new Vector3(startX, 0f, 0f);
            Vector3 tsp2 = new Vector3(endX, World.NodeHeight, 0f);
            Vector3 tsp3 = new Vector3(endX, World.NodeHeight, WallWidth);
            Vector3 tsp4 = new Vector3(startX, 0f, WallWidth);
            meshBuilder.BuildPlane(localCellPosition, side, submesh, tsp1, tsp2, tsp3, tsp4, isMirrored);
        }


        private const float WindowMargin = 0.1f;
        private const float WindowWidth = 0.05f;
        public static void DrawWindowWall(World world, MeshBuilder meshBuilder, Vector3Int globalCellPosition, Vector3Int localCellPosition, Direction side, Material material, bool isMirrored)
        {
            // Define submeshes
            int outsideSubmesh = meshBuilder.GetSubmesh(material);
            int glassSubmesh = meshBuilder.GetSubmesh("Materials/NodeMaterials/Glass");

            // Define some positional values
            float xWindowStart = WindowMargin;
            float xWindowEnd = 1f - WindowMargin;
            float windowLength = 1f - 2 * WindowMargin;

            float yWindowStart = WindowMargin;
            float yWindowEnd = World.NodeHeight - WindowMargin;
            float windowHeight = World.NodeHeight - 2 * WindowMargin;

            // check for adjacent windows that we can merge into
            bool connectAbove = ShouldConnectWindowInDirection(world, globalCellPosition, side, Direction.N);
            bool connectBelow = ShouldConnectWindowInDirection(world, globalCellPosition, side, Direction.S);
            bool connectLeft = ShouldConnectWindowInDirection(world, globalCellPosition, side, Direction.W);
            bool connectRight = ShouldConnectWindowInDirection(world, globalCellPosition, side, Direction.E);

            bool connectTL = ShouldConnectWindowInDirection(world, globalCellPosition, side, Direction.NW);
            bool connectTR = ShouldConnectWindowInDirection(world, globalCellPosition, side, Direction.NE);
            bool connectBL = ShouldConnectWindowInDirection(world, globalCellPosition, side, Direction.SW);
            bool connectBR = ShouldConnectWindowInDirection(world, globalCellPosition, side, Direction.SE);


            // Center (always window glass)
            DrawGlassPane(meshBuilder, localCellPosition, side, glassSubmesh, new Vector2(xWindowStart, yWindowStart), new Vector2(windowLength, windowHeight));

            // Top-center
            if (connectAbove) DrawGlassPane(meshBuilder, localCellPosition, side, glassSubmesh, new Vector2(xWindowStart, yWindowEnd), new Vector2(windowLength, WindowMargin));
            else DrawSolidWallCube(meshBuilder, localCellPosition, side, outsideSubmesh, new Vector2(xWindowStart, yWindowEnd), new Vector2(windowLength, WindowMargin));

            // Top-left
            if (connectTL) DrawGlassPane(meshBuilder, localCellPosition, side, glassSubmesh, new Vector2(0f, yWindowEnd), new Vector2(WindowMargin, WindowMargin));
            else DrawSolidWallCube(meshBuilder, localCellPosition, side, outsideSubmesh, new Vector2(0f, yWindowEnd), new Vector2(WindowMargin, WindowMargin));

            // Top-right
            if (connectTR) DrawGlassPane(meshBuilder, localCellPosition, side, glassSubmesh, new Vector2(xWindowEnd, yWindowEnd), new Vector2(WindowMargin, WindowMargin));
            else DrawSolidWallCube(meshBuilder, localCellPosition, side, outsideSubmesh, new Vector2(xWindowEnd, yWindowEnd), new Vector2(WindowMargin, WindowMargin));

            // Bot-center
            if (connectBelow) DrawGlassPane(meshBuilder, localCellPosition, side, glassSubmesh, new Vector2(xWindowStart, 0f), new Vector2(windowLength, WindowMargin));
            else DrawSolidWallCube(meshBuilder, localCellPosition, side, outsideSubmesh, new Vector2(xWindowStart, 0f), new Vector2(windowLength, WindowMargin));

            // Bot-left
            if (connectBL) DrawGlassPane(meshBuilder, localCellPosition, side, glassSubmesh, new Vector2(0f, 0f), new Vector2(WindowMargin, WindowMargin));
            else DrawSolidWallCube(meshBuilder, localCellPosition, side, outsideSubmesh, new Vector2(0f, 0f), new Vector2(WindowMargin, WindowMargin));

            // Bot-right
            if (connectBR) DrawGlassPane(meshBuilder, localCellPosition, side, glassSubmesh, new Vector2(xWindowEnd, 0f), new Vector2(WindowMargin, WindowMargin));
            else DrawSolidWallCube(meshBuilder, localCellPosition, side, outsideSubmesh, new Vector2(xWindowEnd, 0f), new Vector2(WindowMargin, WindowMargin));

            // center-left
            if (connectLeft) DrawGlassPane(meshBuilder, localCellPosition, side, glassSubmesh, new Vector2(0f, WindowMargin), new Vector2(WindowMargin, windowHeight));
            else DrawSolidWallCube(meshBuilder, localCellPosition, side, outsideSubmesh, new Vector2(0f, WindowMargin), new Vector2(WindowMargin, windowHeight));

            // center-right
            if (connectRight) DrawGlassPane(meshBuilder, localCellPosition, side, glassSubmesh, new Vector2(xWindowEnd, WindowMargin), new Vector2(WindowMargin, windowHeight));
            else DrawSolidWallCube(meshBuilder, localCellPosition, side, outsideSubmesh, new Vector2(xWindowEnd, WindowMargin), new Vector2(WindowMargin, windowHeight));
        }

        private static void DrawSolidWallCube(MeshBuilder meshBuilder, Vector3Int localCellPosition, Direction side, int wallSubmesh, Vector2 start, Vector2 dim2d)
        {
            Vector3 pos = new Vector3(start.x, start.y, 0f);
            Vector3 dim = new Vector3(dim2d.x, dim2d.y, WallWidth);
            meshBuilder.BuildCube(localCellPosition, side, wallSubmesh, pos, dim);
        }
        private static void DrawGlassPane(MeshBuilder meshBuilder, Vector3Int localCellPosition, Direction side, int glassSubmesh, Vector2 start, Vector2 dim)
        {
            float zFrontPane = WindowWidth / 2f;
            float zBackPane = WallWidth - WindowWidth / 2f;

            // Window pane front
            meshBuilder.BuildPlane(localCellPosition, side, glassSubmesh,
                new Vector3(start.x, start.y, zFrontPane),
                new Vector3(start.x + dim.x, start.y, zFrontPane),
                new Vector3(start.x + dim.x, start.y + dim.y, zFrontPane),
                new Vector3(start.x, start.y + dim.y, zFrontPane)
                );

            // Window pane back
            meshBuilder.BuildPlane(localCellPosition, side, glassSubmesh,
                new Vector3(start.x, start.y, zBackPane),
                new Vector3(start.x + dim.x, start.y, zBackPane),
                new Vector3(start.x + dim.x, start.y + dim.y, zBackPane),
                new Vector3(start.x, start.y + dim.y, zBackPane),
                mirror: true
                );
        }

        private static bool ShouldConnectWindowInDirection(World world, Vector3Int globalCellCoordinates, Direction side, Direction dir)
        {
            if (HelperFunctions.IsSide(dir))
            {
                Wall adjWall = world.GetWallKnownBy(world.ActiveVisionActor, HelperFunctions.GetAdjacentWallCellCoordinates(globalCellCoordinates, side, dir), side);
                return (adjWall != null && adjWall.Shape == WallShapeDefOf.Window);
            }
            else
            {
                Wall adjWall = world.GetWallKnownBy(world.ActiveVisionActor, HelperFunctions.GetAdjacentWallCellCoordinates(globalCellCoordinates, side, dir), side);
                bool connectPrev = ShouldConnectWindowInDirection(world, globalCellCoordinates, side, HelperFunctions.GetPreviousDirection8(dir));
                bool connectNext = ShouldConnectWindowInDirection(world, globalCellCoordinates, side, HelperFunctions.GetNextDirection8(dir));
                return (adjWall != null && adjWall.Shape == WallShapeDefOf.Window && connectPrev && connectNext);
            }
        }

        #endregion
    }
}
