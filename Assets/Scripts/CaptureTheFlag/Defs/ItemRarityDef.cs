using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Defines how often items spawn on the map.
    /// </summary>
    public class ItemRarityDef : Def
    {
        /// <summary>
        /// The color of the frame around items, in the UI and in the world.
        /// </summary>
        public Color Color { get; init; } = Color.white;

        /// <summary>
        /// How likely it is that a spawned item has this rarity, relative to the other rarities. Rarer ones are also more valuable for bots.
        /// </summary>
        public float Commonness { get; init; } = 1f;
    }

    public static class ItemRarityDefs
    {
        public static List<ItemRarityDef> GetDefs()
        {
            return new List<ItemRarityDef>()
            {
                new ItemRarityDef()
                {
                    DefName = "Common",
                    Label = "common",
                    Description = "Found all over the map.",
                    Color = new Color(0.6f, 0.61f, 0.63f),
                    Commonness = 40f,
                },

                new ItemRarityDef()
                {
                    DefName = "Rare",
                    Label = "rare",
                    Description = "Found now and then.",
                    Color = new Color(0.32f, 0.54f, 0.82f),
                    Commonness = 30f,
                },

                new ItemRarityDef()
                {
                    DefName = "Epic",
                    Label = "epic",
                    Description = "Hard to find.",
                    Color = new Color(0.62f, 0.43f, 0.82f),
                    Commonness = 20f,
                },

                new ItemRarityDef()
                {
                    DefName = "Legendary",
                    Label = "legendary",
                    Description = "Very hard to find.",
                    Color = new Color(0.85f, 0.53f, 0.22f),
                    Commonness = 10f,
                },

                new ItemRarityDef()
                {
                    DefName = "Unique",
                    Label = "unique",
                    Description = "There is only one.",
                    Color = new Color(0.90f, 0.82f, 0.45f),
                    Commonness = 1f,
                },
            };
        }
    }

    [DefOf]
    public static class ItemRarityDefOf
    {
        public static ItemRarityDef Common;
        public static ItemRarityDef Rare;
        public static ItemRarityDef Epic;
        public static ItemRarityDef Legendary;
        public static ItemRarityDef Unique;
    }
}
