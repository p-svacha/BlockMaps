using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// The meshes used for the vision colliders of block walls. They are shared by all block walls and only consist of the outside face, so they can't be hit from inside the block.
    /// <br/>Each mesh is 1x1 big and gets scaled to the correct height in WallColumn.
    /// </summary>
    public static class BlockWallColliderMeshes
    {
        private static Mesh SolidMesh;
        private static Mesh SlopeMesh;
        private static Mesh SlopeMeshMirrored;

        public static void CreateAllMeshes()
        {
            float start = -0.5f;
            float end = 0.5f;

            // Solid
            MeshBuilder meshBuilder = new MeshBuilder();
            int submesh = meshBuilder.AddDummySubmesh();
            meshBuilder.BuildPlane(submesh, new Vector3(start, 0f, 0f), new Vector3(end, 0f, 0f), new Vector3(end, 1f, 0f), new Vector3(start, 1f, 0f), Vector2.zero, Vector2.one, mirror: true);
            SolidMesh = meshBuilder.BuildMesh();

            // Slope
            MeshBuilder meshBuilderSlope = new MeshBuilder();
            int submeshSlope = meshBuilderSlope.AddDummySubmesh();
            meshBuilderSlope.BuildTriangle(submeshSlope, new Vector3(end, 0f, 0f), new Vector3(start, 1f, 0f), new Vector3(start, 0f, 0f), mirror: true);
            SlopeMesh = meshBuilderSlope.BuildMesh();

            // Slope mirrored
            MeshBuilder meshBuilderMirrored = new MeshBuilder();
            int submeshMirrored = meshBuilderMirrored.AddDummySubmesh();
            meshBuilderMirrored.BuildTriangle(submeshMirrored, new Vector3(start, 0f, 0f), new Vector3(end, 1f, 0f), new Vector3(end, 0f, 0f));
            SlopeMeshMirrored = meshBuilderMirrored.BuildMesh();
        }

        /// <summary>
        /// Returns the mesh that matches the shape of the given block wall.
        /// </summary>
        public static Mesh GetMesh(Wall wall)
        {
            if (wall.Shape == WallShapeDefOf.Solid) return SolidMesh;
            if (wall.Shape == WallShapeDefOf.Slope) return wall.IsMirrored ? SlopeMeshMirrored : SlopeMesh;
            throw new System.Exception($"Wall shape {wall.Shape.DefName} is not supported for block walls.");
        }
    }
}
