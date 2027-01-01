using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework.MeshBuilding
{
    /// <summary>
    /// A triangle on the surface of an existing mesh, to calculate where something is on that surface.
    /// </summary>
    public class SurfaceTriangle
    {
        private Vector3 A;
        private Vector3 B;
        private Vector3 C;

        // Everything around the center within the radius contains the whole triangle
        private Vector3 Center;
        private float Radius;

        public Vector3 Normal { get; private set; }
        public float Area { get; private set; }

        public SurfaceTriangle(Vector3 a, Vector3 b, Vector3 c)
        {
            A = a;
            B = b;
            C = c;

            Center = (a + b + c) / 3f;
            Radius = Mathf.Max(Vector3.Distance(Center, a), Vector3.Distance(Center, b), Vector3.Distance(Center, c));

            Vector3 cross = Vector3.Cross(b - a, c - a);
            Normal = cross.normalized;
            Area = cross.magnitude / 2f;
        }

        public Vector3 GetRandomPosition(System.Random random)
        {
            float a = (float)random.NextDouble();
            float b = (float)random.NextDouble();
            if (a + b > 1f) // Outside of the triangle
            {
                a = 1f - a;
                b = 1f - b;
            }
            return A + (B - A) * a + (C - A) * b;
        }

        /// <summary>
        /// Returns if the ray goes through the triangle, no matter from which side (Moeller-Trumbore algorithm).
        /// </summary>
        public bool IsHit(Vector3 origin, Vector3 direction)
        {
            Vector3 edge1 = B - A;
            Vector3 edge2 = C - A;
            Vector3 p = Vector3.Cross(direction, edge2);
            float determinant = Vector3.Dot(edge1, p);
            if (determinant == 0f) return false; // Parallel

            Vector3 toOrigin = origin - A;
            float u = Vector3.Dot(toOrigin, p) / determinant;
            if (u < 0f || u > 1f) return false;

            Vector3 q = Vector3.Cross(toOrigin, edge1);
            float v = Vector3.Dot(direction, q) / determinant;
            if (v < 0f || u + v > 1f) return false;

            return Vector3.Dot(edge2, q) / determinant > 0f;
        }

        /// <summary>
        /// Returns the point on this triangle that is closest to the given one.
        /// </summary>
        public Vector3 GetClosestPoint(Vector3 point)
        {
            // Straight above or below the triangle
            bool isInside = Vector3.Dot(Vector3.Cross(Normal, B - A), point - A) >= 0f
                && Vector3.Dot(Vector3.Cross(Normal, C - B), point - B) >= 0f
                && Vector3.Dot(Vector3.Cross(Normal, A - C), point - C) >= 0f;
            if (isInside) return point - Normal * Vector3.Dot(point - A, Normal);

            // Else it is on one of the sides
            Vector3 onAB = GetClosestPointOnSide(A, B, point);
            Vector3 onBC = GetClosestPointOnSide(B, C, point);
            Vector3 onCA = GetClosestPointOnSide(C, A, point);

            Vector3 closest = onAB;
            if ((onBC - point).sqrMagnitude < (closest - point).sqrMagnitude) closest = onBC;
            if ((onCA - point).sqrMagnitude < (closest - point).sqrMagnitude) closest = onCA;
            return closest;
        }

        private static Vector3 GetClosestPointOnSide(Vector3 from, Vector3 to, Vector3 point)
        {
            Vector3 side = to - from;
            if (side == Vector3.zero) return from;
            return from + side * Mathf.Clamp01(Vector3.Dot(point - from, side) / side.sqrMagnitude);
        }

        /// <summary>
        /// Returns a distance that the triangle is never closer to the point. Fast, but not exact.
        /// </summary>
        public float GetMinDistance(Vector3 point) => Vector3.Distance(Center, point) - Radius;
    }
}
