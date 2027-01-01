namespace BlockmapFramework
{
    /// <summary>
    /// How much an entity or wall stands out, see World.SetHighlighted().
    /// </summary>
    public enum HighlightType
    {
        None,
        /// <summary>
        /// Steady light tint, for everything that something could be done with.
        /// </summary>
        Weak,
        /// <summary>
        /// Pulsing tint, for the things that it is about right now.
        /// </summary>
        Strong,
    }
}
