using BlockmapFramework.MeshBuilding;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Lets any ObjectModel fall apart into pieces that fly away and then disappear. Purely visual.
    /// <br/>The surface of the model is cut into triangles of similar size. The ones close to each other form a piece, and each gets some thickness so that the pieces look solid.
    /// </summary>
    public class ShatterEffect
    {
        private const float MIN_PIECE_SIZE = 0.25f; // Approximate length of a piece
        private const int MAX_PIECES = 150; // Approximate, objects with a big surface get bigger pieces instead of more
        private const float MAX_THICKNESS = 0.08f;

        private World World;
        private List<ShatterPiece> Pieces = new();

        public bool IsDone => Pieces.Count == 0;

        #region Init

        /// <summary>
        /// Creates the pieces out of the model, which is no longer needed afterwards.
        /// </summary>
        /// <param name="hitFrom">The position the object was hit from, the pieces fly away from there. If null, the object just falls apart.</param>
        public ShatterEffect(World world, ObjectModel model, Vector3? hitFrom)
        {
            World = world;

            List<Material> materials = new List<Material>();
            List<MeshTriangle> triangles = GetWorldTriangles(model, materials);
            if (triangles.Count == 0) return;

            float pieceSize = Mathf.Max(MIN_PIECE_SIZE, Mathf.Sqrt(triangles.Sum(GetArea) / MAX_PIECES));
            Vector3 modelCenter = GetCenter(triangles);

            // All triangles in the same cell of a randomly rotated grid form a piece
            Quaternion gridRotation = Random.rotation;
            IEnumerable<IGrouping<Vector3Int, MeshTriangle>> pieces = triangles
                .SelectMany(t => Split(t, pieceSize))
                .GroupBy(t => Vector3Int.FloorToInt(gridRotation * (GetCenter(t) - modelCenter) / pieceSize));

            foreach (IGrouping<Vector3Int, MeshTriangle> piece in pieces) Pieces.Add(CreatePiece(piece.ToList(), materials, pieceSize, modelCenter, hitFrom));
        }

        /// <summary>
        /// Returns all triangles of the model in world space. Their submesh index is the index in the list of materials, which gets filled.
        /// </summary>
        private static List<MeshTriangle> GetWorldTriangles(ObjectModel model, List<Material> materials)
        {
            List<MeshTriangle> triangles = new List<MeshTriangle>();
            foreach (ObjectModelPart part in model.Parts)
            {
                Vector3[] positions = part.Mesh.vertices;
                Vector2[] uvs = part.Mesh.uv;
                MeshVertex[] vertices = new MeshVertex[positions.Length];
                for (int i = 0; i < vertices.Length; i++) vertices[i] = new MeshVertex(part.Transform.MultiplyPoint3x4(positions[i]), uvs.Length > 0 ? uvs[i] : Vector2.zero);

                bool isMirrored = part.Transform.determinant < 0f; // Else the surface would point inwards
                for (int submesh = 0; submesh < Mathf.Min(part.Mesh.subMeshCount, part.Materials.Length); submesh++)
                {
                    int[] indices = part.Mesh.GetTriangles(submesh);
                    for (int i = 0; i < indices.Length; i += 3) triangles.Add(new MeshTriangle(materials.Count, vertices[indices[i]], vertices[indices[isMirrored ? i + 2 : i + 1]], vertices[indices[isMirrored ? i + 1 : i + 2]]));
                    materials.Add(part.Materials[submesh]);
                }
            }
            return triangles;
        }

        /// <summary>
        /// Splits a triangle at a random point of its longest side until no side is longer than the given length.
        /// </summary>
        private static IEnumerable<MeshTriangle> Split(MeshTriangle triangle, float maxLength)
        {
            // Turn it so that the longest side is from vertex 1 to vertex 2
            MeshVertex v1 = triangle.Vertex1, v2 = triangle.Vertex2, v3 = triangle.Vertex3;
            float side1 = Vector3.Distance(v1.Position, v2.Position), side2 = Vector3.Distance(v2.Position, v3.Position), side3 = Vector3.Distance(v3.Position, v1.Position);
            float longestSide = Mathf.Max(side1, side2, side3);
            if (longestSide == side2) (v1, v2, v3) = (v2, v3, v1);
            else if (longestSide == side3) (v1, v2, v3) = (v3, v1, v2);

            if (longestSide <= maxLength) return new List<MeshTriangle>() { triangle };

            float splitPoint = Random.Range(0.35f, 0.65f);
            MeshVertex middle = new MeshVertex(Vector3.Lerp(v1.Position, v2.Position, splitPoint), Vector2.Lerp(v1.UV, v2.UV, splitPoint));
            return Split(new MeshTriangle(triangle.SubmeshIndex, v1, middle, v3), maxLength).Concat(Split(new MeshTriangle(triangle.SubmeshIndex, middle, v2, v3), maxLength));
        }

        private ShatterPiece CreatePiece(List<MeshTriangle> triangles, List<Material> materials, float pieceSize, Vector3 modelCenter, Vector3? hitFrom)
        {
            Vector3 center = GetCenter(triangles);
            float thickness = Mathf.Min(MAX_THICKNESS, pieceSize * 0.3f);

            MeshBuilder meshBuilder = new MeshBuilder();
            foreach (MeshTriangle triangle in triangles) BuildSolidTriangle(meshBuilder, meshBuilder.GetSubmesh(materials[triangle.SubmeshIndex]), triangle, center, thickness);

            return new ShatterPiece(World, meshBuilder.BuildMesh(), meshBuilder.Materials.ToArray(), center, GetStartVelocity(center, modelCenter, hitFrom));
        }

        /// <summary>
        /// Builds a triangle relative to the given center that reaches inwards by the given thickness.
        /// </summary>
        private static void BuildSolidTriangle(MeshBuilder meshBuilder, int submesh, MeshTriangle triangle, Vector3 center, float thickness)
        {
            Vector3 inwards = -GetNormal(triangle).normalized * thickness;
            List<MeshVertex> vertices = triangle.GetVertices();

            // Front and back
            AddTriangle(vertices[0], vertices[1], vertices[2], Vector3.zero, Vector3.zero, Vector3.zero);
            AddTriangle(vertices[0], vertices[2], vertices[1], inwards, inwards, inwards);

            // Sides
            for (int i = 0; i < 3; i++)
            {
                MeshVertex from = vertices[i], to = vertices[(i + 1) % 3];
                AddTriangle(to, from, from, Vector3.zero, Vector3.zero, inwards);
                AddTriangle(to, from, to, Vector3.zero, inwards, inwards);
            }

            // Each triangle has its own vertices, so that the edges are sharp
            void AddTriangle(MeshVertex v1, MeshVertex v2, MeshVertex v3, Vector3 offset1, Vector3 offset2, Vector3 offset3)
            {
                meshBuilder.AddTriangle(submesh, AddVertex(v1, offset1), AddVertex(v2, offset2), AddVertex(v3, offset3));
            }
            MeshVertex AddVertex(MeshVertex vertex, Vector3 offset) => meshBuilder.AddVertex(vertex.Position + offset - center, vertex.UV, Vector2.zero);
        }

        private static Vector3 GetStartVelocity(Vector3 pieceCenter, Vector3 modelCenter, Vector3? hitFrom)
        {
            // Apart from each other
            Vector3 velocity = (pieceCenter - modelCenter).normalized * Random.Range(0.3f, 1.2f);
            velocity += Random.insideUnitSphere * 0.5f;
            velocity.y += Random.Range(0.2f, 1.2f);

            // Away from the hit
            if (hitFrom != null)
            {
                Vector3 hitDirection = modelCenter - (Vector3)hitFrom;
                hitDirection.y = 0f;
                velocity += hitDirection.normalized * Random.Range(0.8f, 3f);
                velocity.y += Random.Range(0f, 1f);
            }

            return velocity;
        }

        private static Vector3 GetNormal(MeshTriangle triangle) => Vector3.Cross(triangle.Vertex2.Position - triangle.Vertex1.Position, triangle.Vertex3.Position - triangle.Vertex1.Position);
        private static float GetArea(MeshTriangle triangle) => GetNormal(triangle).magnitude / 2f;
        private static Vector3 GetCenter(MeshTriangle triangle) => (triangle.Vertex1.Position + triangle.Vertex2.Position + triangle.Vertex3.Position) / 3f;

        /// <summary>
        /// Returns the center of the bounds of all triangles.
        /// </summary>
        private static Vector3 GetCenter(List<MeshTriangle> triangles)
        {
            Bounds bounds = new Bounds(triangles[0].Vertex1.Position, Vector3.zero);
            foreach (MeshTriangle triangle in triangles)
                foreach (MeshVertex vertex in triangle.GetVertices()) bounds.Encapsulate(vertex.Position);
            return bounds.center;
        }

        #endregion

        #region Draw

        /// <summary>
        /// Moves and draws all pieces for this frame.
        /// </summary>
        public void Render(float deltaTime)
        {
            foreach (ShatterPiece piece in Pieces) piece.Update(deltaTime);

            foreach (ShatterPiece piece in Pieces.Where(p => p.IsDone)) piece.Destroy();
            Pieces.RemoveAll(p => p.IsDone);

            foreach (ShatterPiece piece in Pieces) piece.Draw();
        }

        /// <summary>
        /// Ends the effect immediately.
        /// </summary>
        public void Clear()
        {
            foreach (ShatterPiece piece in Pieces) piece.Destroy();
            Pieces.Clear();
        }

        #endregion
    }
}
