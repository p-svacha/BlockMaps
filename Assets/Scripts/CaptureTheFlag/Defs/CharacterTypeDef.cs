using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Defines what kind of being a character is, for everything that only certain characters can do or use.
    /// </summary>
    public class CharacterTypeDef : Def { }

    public static class CharacterTypeDefs
    {
        public static List<CharacterTypeDef> GetDefs()
        {
            return new List<CharacterTypeDef>()
            {
                new CharacterTypeDef()
                {
                    DefName = "Human",
                    Label = "human",
                    Description = "Can use most items.",
                },

                new CharacterTypeDef()
                {
                    DefName = "Dog",
                    Label = "dog",
                    Description = "Can carry items in the mouth.",
                },
            };
        }
    }

    [DefOf]
    public static class CharacterTypeDefOf
    {
        public static CharacterTypeDef Human;
        public static CharacterTypeDef Dog;
    }
}
