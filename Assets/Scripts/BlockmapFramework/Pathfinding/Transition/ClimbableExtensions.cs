namespace BlockmapFramework
{
    /// <summary>
    /// Extension class allowing executing logic on classes implementing IClimbable.
    /// </summary>
    public static class ClimbableExtensions
    {
        public static float GetClimbCostUp(this IClimbable climbable, MovingEntity e)
        {
            float cost = climbable.ClimbCostUp;
            if (e != null) cost *= (1f / e.ClimbingAptitude);
            return cost;
        }

        public static float GetClimbCostDown(this IClimbable climbable, MovingEntity e)
        {
            float cost = climbable.ClimbCostDown;
            if (e != null) cost *= (1f / e.ClimbingAptitude);
            return cost;
        }

        /// <summary>
        /// Returns the distance the entity climbs up this climbable per tick.
        /// </summary>
        public static float GetClimbSpeedUp(this IClimbable climbable, MovingEntity e)
            => GetClimbSpeed(climbable.GetClimbCostUp(e), e);

        /// <summary>
        /// Returns the distance the entity climbs down this climbable per tick.
        /// </summary>
        public static float GetClimbSpeedDown(this IClimbable climbable, MovingEntity e)
            => GetClimbSpeed(climbable.GetClimbCostDown(e), e);

        /// <summary>
        /// Climb costs are per altitude step, so climbing takes the same time as walking a path with the same cost.
        /// </summary>
        private static float GetClimbSpeed(float climbCost, MovingEntity e)
            => e.MovementSpeed * GameLoop.TickDeltaTime * World.NodeHeight / climbCost;
    }
}