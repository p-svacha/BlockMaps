using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Shows an entity flying through the air to where it is. Only a visual effect, the entity really is at its target the whole time.
    /// <br/>Started with Entity.ShowFlight(), or automatically when an entity falls down.
    /// </summary>
    public class Flight
    {
        private const float GRAVITY = 15f; // Tiles per second²
        private const float MIN_SCALE = 0.2f; // Size at the start for entities that grow while flying

        private Vector3 StartPosition;
        private float Speed; // Tiles per second along the curve
        private float Acceleration; // Tiles per second²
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
        /// Creates a flight that gets faster all the time.
        /// </summary>
        public static Flight CreateFall(Vector3 startPosition) => new Flight(startPosition, speed: 0f, arcHeight: 0f, isGrowing: false) { Acceleration = GRAVITY };

        /// <summary>
        /// Returns where an entity that flies to the given position has to be drawn at the moment, and how big compared to its normal size.
        /// </summary>
        public Vector3 GetCurrentPosition(Vector3 targetPosition, out float scale, out bool isFinished)
        {
            Arc arc = new Arc(StartPosition, targetPosition, Vector3.Distance(StartPosition, targetPosition) * ArcHeight);
            float time = Time.time - StartTime;
            float progress = arc.GetProgress(Speed * time + 0.5f * Acceleration * time * time);

            scale = IsGrowing ? Mathf.Lerp(MIN_SCALE, 1f, progress) : 1f;
            isFinished = progress >= 1f;
            return arc.GetPosition(progress);
        }
    }
}
