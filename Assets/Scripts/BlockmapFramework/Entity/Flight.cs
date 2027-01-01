using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Shows an entity flying through the air to where it is. Only a visual effect, the entity really is at its target the whole time.
    /// <br/>Started with Entity.ShowFlight().
    /// </summary>
    public class Flight
    {
        private const float MIN_SCALE = 0.2f; // Size at the start for entities that grow while flying

        private Vector3 StartPosition;
        private float Speed; // Tiles per second along the curve
        private float ArcHeight; // Relative to the distance
        private bool IsGrowing;
        private float StartTime;

        public Flight(Vector3 startPosition, float speed, float arcHeight, bool isGrowing)
        {
            StartPosition = startPosition;
            Speed = speed;
            ArcHeight = arcHeight;
            IsGrowing = isGrowing;
            StartTime = Time.time;
        }

        /// <summary>
        /// Returns where an entity that flies to the given position has to be drawn at the moment, and how big compared to its normal size.
        /// </summary>
        public Vector3 GetCurrentPosition(Vector3 targetPosition, out float scale, out bool isFinished)
        {
            Arc arc = new Arc(StartPosition, targetPosition, Vector3.Distance(StartPosition, targetPosition) * ArcHeight);
            float progress = arc.GetProgress((Time.time - StartTime) * Speed);

            scale = IsGrowing ? Mathf.Lerp(MIN_SCALE, 1f, progress) : 1f;
            isFinished = progress >= 1f;
            return arc.GetPosition(progress);
        }
    }
}
