using BlockmapFramework.MeshBuilding;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Creates a mesh out of many small models that are spread over the surface of another mesh, like splashes of paint.
    /// <br/>The models are bent so that they lie on the surface everywhere, and bigger surfaces get bigger models instead of more.
    /// </summary>
    public static class ScatterMeshGenerator
    {
        private const int CANDIDATES_PER_MODEL = 12; // The one farthest away from all others is taken, so that the models are spread evenly
        private const float MIN_UPWARDS_DIRECTION = -0.5f; // Nothing on parts of the surface that look towards the ground, like the soles of feet
        private const float RAY_OFFSET = 0.001f; // So that rays don't hit the triangle they start from

        /// <summary>
        /// Adds all models to the mesh builder.
        /// </summary>
        /// <param name="surfaceScale">The scale the surface is drawn with. The mesh fits on the scaled surface, without distorting the models.</param>
        /// <param name="seed">The same seed always leads to the same result on the same surface.</param>
        public static void BuildScatterMesh(MeshBuilder meshBuilder, Mesh surface, Vector3 surfaceScale, ScatterProperties properties, int seed)
        {
            System.Random random = new System.Random(seed); // Own one, because this must not have an effect on the random values of the simulation
            List<SurfaceTriangle> triangles = GetTriangles(surface, surfaceScale);
            float totalArea = triangles.Sum(t => t.Area);

            List<Vector3> positions = new List<Vector3>();
            for (int i = 0; i < properties.Amount; i++)
            {
                if (!TryGetPosition(triangles, totalArea, positions, random, out Vector3 position, out Vector3 normal)) continue;
                positions.Add(position);

                GameObject model = properties.Models[random.Next(properties.Models.Count)];
                float scale = Mathf.Lerp(properties.MinScale, properties.MaxScale, (float)random.NextDouble()) * Mathf.Sqrt(totalArea);
                Quaternion rotation = GetRotation(normal, properties.HangsDown, random);
                AddModel(meshBuilder, model, position, rotation, scale, triangles);
            }
        }

        private static List<SurfaceTriangle> GetTriangles(Mesh mesh, Vector3 scale)
        {
            Vector3[] vertices = mesh.vertices.Select(v => Vector3.Scale(v, scale)).ToArray();
            int[] indices = mesh.triangles;

            List<SurfaceTriangle> triangles = new List<SurfaceTriangle>();
            for (int i = 0; i < indices.Length; i += 3) triangles.Add(new SurfaceTriangle(vertices[indices[i]], vertices[indices[i + 1]], vertices[indices[i + 2]]));
            return triangles;
        }

        /// <summary>
        /// Looks for a random position on the surface that can be seen from outside and is far away from the given ones.
        /// </summary>
        private static bool TryGetPosition(List<SurfaceTriangle> triangles, float totalArea, List<Vector3> otherPositions, System.Random random, out Vector3 position, out Vector3 normal)
        {
            position = Vector3.zero;
            normal = Vector3.up;
            float bestDistance = -1f;

            for (int i = 0; i < CANDIDATES_PER_MODEL; i++)
            {
                SurfaceTriangle triangle = GetRandomTriangle(triangles, totalArea, random);
                Vector3 candidate = triangle.GetRandomPosition(random);
                if (triangle.Normal.y < MIN_UPWARDS_DIRECTION) continue;

                float distance = otherPositions.Count == 0 ? 0f : otherPositions.Min(p => Vector3.Distance(p, candidate));
                if (distance <= bestDistance) continue;

                // Parts of a model can be inside of other parts
                if (triangles.Any(t => t.IsHit(candidate + triangle.Normal * RAY_OFFSET, triangle.Normal))) continue;

                position = candidate;
                normal = triangle.Normal;
                bestDistance = distance;
            }

            return bestDistance >= 0f;
        }

        /// <summary>
        /// Returns a random triangle, where bigger ones are more likely.
        /// </summary>
        private static SurfaceTriangle GetRandomTriangle(List<SurfaceTriangle> triangles, float totalArea, System.Random random)
        {
            float value = (float)random.NextDouble() * totalArea;
            foreach (SurfaceTriangle triangle in triangles)
            {
                value -= triangle.Area;
                if (value < 0f) return triangle;
            }
            return triangles.Last();
        }

        /// <summary>
        /// Returns the rotation of a model whose upper side looks away from the surface.
        /// </summary>
        private static Quaternion GetRotation(Vector3 normal, bool hangsDown, System.Random random)
        {
            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, normal);
            if (hangsDown && up.magnitude > 0.1f) return Quaternion.LookRotation(up, normal);
            return Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
        }

        private static void AddModel(MeshBuilder meshBuilder, GameObject model, Vector3 position, Quaternion rotation, float scale, List<SurfaceTriangle> triangles)
        {
            Mesh mesh = model.GetComponent<MeshFilter>().sharedMesh;
            Material[] materials = model.GetComponent<MeshRenderer>().sharedMaterials;

            // Only the part of the surface that the model can reach is relevant
            float reach = (mesh.bounds.center.magnitude + mesh.bounds.extents.magnitude) * scale;
            List<SurfaceTriangle> trianglesInReach = triangles.Where(t => t.GetMinDistance(position) <= reach).ToList();

            // Pull all vertices to the surface and keep only their height above it. Many have the same position, so they are only calculated once
            Dictionary<Vector2, Vector3> surfacePositions = new Dictionary<Vector2, Vector3>();
            List<MeshVertex> vertices = new List<MeshVertex>();
            foreach (Vector3 vertex in mesh.vertices)
            {
                Vector2 flatPosition = new Vector2(vertex.x, vertex.z);
                if (!surfacePositions.TryGetValue(flatPosition, out Vector3 surfacePosition))
                {
                    surfacePosition = GetClosestPoint(trianglesInReach, position + rotation * new Vector3(vertex.x, 0f, vertex.z) * scale);
                    surfacePositions.Add(flatPosition, surfacePosition);
                }
                vertices.Add(meshBuilder.AddVertex(surfacePosition + rotation * Vector3.up * (vertex.y * scale), Vector2.zero));
            }

            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                int submesh = meshBuilder.GetSubmesh(materials[i]);
                int[] indices = mesh.GetTriangles(i);
                for (int j = 0; j < indices.Length; j += 3) meshBuilder.AddTriangle(submesh, vertices[indices[j]], vertices[indices[j + 1]], vertices[indices[j + 2]]);
            }
        }

        /// <summary>
        /// Returns the point on any of the triangles that is closest to the given one.
        /// </summary>
        private static Vector3 GetClosestPoint(List<SurfaceTriangle> triangles, Vector3 point)
        {
            Vector3 closest = Vector3.zero;
            float closestDistance = float.MaxValue;
            foreach (SurfaceTriangle triangle in triangles)
            {
                if (triangle.GetMinDistance(point) >= closestDistance) continue; // Much faster than calculating the exact point

                Vector3 pointOnTriangle = triangle.GetClosestPoint(point);
                float distance = Vector3.Distance(pointOnTriangle, point);
                if (distance >= closestDistance) continue;

                closest = pointOnTriangle;
                closestDistance = distance;
            }
            return closest;
        }
    }
}
