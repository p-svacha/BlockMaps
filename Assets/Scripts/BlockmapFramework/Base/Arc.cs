using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// A curve through the air from one position to another, used for everything that hops or flies.
    /// <br/>Progress is always a value from 0 (start) to 1 (end).
    /// </summary>
    public class Arc
    {
        private const int NUM_SEGMENTS = 12; // For everything that needs the length of the curve

        private Vector3 Start;
        private Vector3 End;
        private float Height; // How far the middle of the curve is above the straight line from start to end

        public Arc(Vector3 start, Vector3 end, float height)
        {
            Start = start;
            End = end;
            Height = height;
        }

        /// <summary>
        /// Returns the position on the curve at the given progress.
        /// </summary>
        public Vector3 GetPosition(float progress)
        {
            return Vector3.Lerp(Start, End, progress) + new Vector3(0f, 4f * Height * progress * (1f - progress), 0f);
        }

        /// <summary>
        /// Returns the progress of something that has moved the given distance along the curve.
        /// </summary>
        public float GetProgress(float distance)
        {
            Vector3 segmentStart = Start;
            for (int i = 1; i <= NUM_SEGMENTS; i++)
            {
                Vector3 segmentEnd = GetPosition(i / (float)NUM_SEGMENTS);
                float segmentLength = Vector3.Distance(segmentStart, segmentEnd);
                if (distance < segmentLength) return (i - 1 + distance / segmentLength) / NUM_SEGMENTS;

                distance -= segmentLength;
                segmentStart = segmentEnd;
            }
            return 1f;
        }

        /// <summary>
        /// Returns a list of points along the curve, including start and end.
        /// </summary>
        public List<Vector3> GetPoints()
        {
            List<Vector3> points = new List<Vector3>();
            for (int i = 0; i <= NUM_SEGMENTS; i++) points.Add(GetPosition(i / (float)NUM_SEGMENTS));
            return points;
        }
    }
}
