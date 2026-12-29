using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework.WorldGeneration
{
    /// <summary>
    /// The definition of a procedurally generated feature that can be placed on the map, that consists of various world objects.
    /// </summary>
    public class MapGenFeatureDef : Def
    {
        /// <summary>
        /// Function used to generate the map feature.
        /// </summary>
        public System.Action<World, Parcel, BlockmapNode, bool> GenerateAction { get; init; } = (world, parcel, node, updateWorld) => throw new System.Exception("GenerateAction not defined");
    }

    /// <summary>
    /// The collection of all MapGenFeatureDefs that are useful globally for all projects.
    /// </summary>
    public static class GlobalMapGenFeatureDefs
    {
        public static List<MapGenFeatureDef> Defs = new List<MapGenFeatureDef>()
        {
            new MapGenFeatureDef()
            {
                DefName = "Shack",
                Label = "shack",
                Description = "A one-story shack.",
                GenerateAction = ShackGenerator.GenerateShack
            },

            new MapGenFeatureDef()
            {
                DefName = "Bridge",
                Label = "bridge",
                Description = "A wooden bridge over the water at the hovered node. Leads approximately along the longer side of the parcel and is as wide as the shorter one.",
                GenerateAction = WalkwayGenerator.GenerateBridge
            },
        };
    }
}
