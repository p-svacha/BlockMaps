using BlockmapFramework;
using BlockmapFramework.WorldGeneration;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WorldEditor
{
    public class WorldModifierDef : Def
    {
        /// <summary>
        /// The function that contains the logic for the modifier.
        /// </summary>
        public System.Action<World> ModifierAction { get; init; } = null;
    }

    public static class WorldModifierDefs
    {
        public static List<WorldModifierDef> Defs = new List<WorldModifierDef>()
        {
            new WorldModifierDef()
            {
                DefName = "Desert_BaseHeightMap",
                Label = "set desert base heightmap",
                Description = "Applies the base height map of the desert world generator to the whole map.",
                ModifierAction = WorldGenerator_Desert.ApplyBaseHeightmap,
            },

            new WorldModifierDef()
            {
                DefName = "Desert_SetSurface",
                Label = "set desert base surface",
                Description = "Applies the base surfaces of the desert world generator to the whole map.",
                ModifierAction = WorldGenerator_Desert.SetBaseSurfaces,
            },

            new WorldModifierDef()
            {
                DefName = "Desert_AddDunes",
                Label = "add dunes",
                Description = "Adds sandy dunes to some parts of the map.",
                ModifierAction = (w) => WorldGenerator_Desert.AddDunes(w, new()),
            },

            new WorldModifierDef()
            {
                DefName = "Desert_AddShrubs",
                Label = "add desert shrubs",
                Description = "Adds desert shrubs to some parts of the map.",
                ModifierAction = (w) => WorldGenerator_Desert.AddShrubClusters(w, new()),
            },

            new WorldModifierDef()
            {
                DefName = "Desert_AddMesas",
                Label = "add mesas",
                Description = "Adds some mesas (elevated flat mountains) scattered around the map.",
                ModifierAction = (w) => WorldGenerator_Desert.AddMesas(w, new()),
            },
        };
    }
}
