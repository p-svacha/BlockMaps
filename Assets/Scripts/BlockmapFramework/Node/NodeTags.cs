namespace BlockmapFramework
{
    /// <summary>
    /// Contains all node tags that are shared between world generators and the projects using them.
    /// </summary>
    public static class NodeTags
    {
        /// <summary>
        /// Marks nodes that projects should not spawn their important entities on, like characters.
        /// </summary>
        public const string NO_SPAWN = "NO_SPAWN";
    }
}
