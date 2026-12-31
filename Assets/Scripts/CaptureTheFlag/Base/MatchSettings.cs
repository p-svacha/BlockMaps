using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Everything that can be chosen in the game setup.
    /// </summary>
    public class MatchSettings
    {
        // Selections when entering the game setup for the first time in a session
        private const int DEFAULT_WORLD_GENERATOR_DROPDOWN_INDEX = 1; // Forest
        private const int DEFAULT_WORLD_SIZE_DROPDOWN_INDEX = 3; // Standard
        private const int DEFAULT_SPAWN_TYPE_DROPDOWN_INDEX = (int)CharacterSpawnType.OwnTerritory + 1; // The first option is "Random"
        private const ItemFrequency DEFAULT_ITEM_FREQUENCY = ItemFrequency.Medium;
        private const MultiplayerMode DEFAULT_MULTIPLAYER_MODE = MultiplayerMode.SemiSimultaneous;

        /// <summary>
        /// The last selections of the player in this session. New game setups start with them.
        /// </summary>
        private static MatchSettings LastSelections;

        // Lobby dropdown inputs
        public int WorldGeneratorDropdownIndex { get; private set; }
        public string WorldGeneratorDropdownOption { get; private set; }

        public int WorldSizeDropdownIndex { get; private set; }
        public string WorldSizeDropdownOption { get; private set; }

        public int SpawnTypeDropdownIndex { get; private set; }
        public string SpawnTypeDropdownOption { get; private set; }

        // Real values used for match initialization
        public int Seed { get; private set; }
        public int WorldGeneratorIndex { get; private set; }
        public int WorldSize { get; private set; }
        public CharacterSpawnType SpawnType { get; private set; }
        public ItemFrequency ItemFrequency { get; private set; }
        public MultiplayerMode MultiplayerMode { get; private set; } // Has no effect in singleplayer

        public MatchSettings()
        {
            Seed = new System.Random().Next();

            SetWorldGeneratorDropdownIndex(LastSelections?.WorldGeneratorDropdownIndex ?? DEFAULT_WORLD_GENERATOR_DROPDOWN_INDEX);
            SetMapSizeDropdownIndex(LastSelections?.WorldSizeDropdownIndex ?? DEFAULT_WORLD_SIZE_DROPDOWN_INDEX);
            SetSpawnTypeDropdownIndex(LastSelections?.SpawnTypeDropdownIndex ?? DEFAULT_SPAWN_TYPE_DROPDOWN_INDEX);
            SetItemFrequency(LastSelections?.ItemFrequency ?? DEFAULT_ITEM_FREQUENCY);
            SetMultiplayerMode(LastSelections?.MultiplayerMode ?? DEFAULT_MULTIPLAYER_MODE);
        }

        public MatchSettings(int[] settings)
        {
            Seed = settings[0];
            WorldGeneratorDropdownIndex = settings[1];
            WorldGeneratorIndex = settings[2];
            WorldSizeDropdownIndex = settings[3];
            WorldSize = settings[4];
            SpawnTypeDropdownIndex = settings[5];
            SpawnType = (CharacterSpawnType)settings[6];
            ItemFrequency = (ItemFrequency)settings[7];
            MultiplayerMode = (MultiplayerMode)settings[8];

            WorldGeneratorDropdownOption = WorldGeneratorDropdownIndex == 0 ? "Random" : CtfMatch.WorldGenerators[WorldGeneratorDropdownIndex - 1].Label;
            WorldSizeDropdownOption = WorldSizeDropdownIndex == 0 ? "Random" : CtfMatch.MapSizes.Keys.ToList()[WorldSizeDropdownIndex - 1];
            SpawnTypeDropdownOption = SpawnTypeDropdownIndex == 0 ? "Random" : HelperFunctions.GetEnumDescription((CharacterSpawnType)(SpawnTypeDropdownIndex - 1));
        }

        public void SetWorldGeneratorDropdownIndex(int index)
        {
            WorldGeneratorDropdownIndex = index;
            WorldGeneratorDropdownOption = index == 0 ? "Random" : CtfMatch.WorldGenerators[index - 1].Label;

            if (index == 0) WorldGeneratorIndex = new System.Random().Next(CtfMatch.WorldGenerators.Count);
            else WorldGeneratorIndex = index - 1;
        }

        public void SetMapSizeDropdownIndex(int index)
        {
            WorldSizeDropdownIndex = index;
            WorldSizeDropdownOption = index == 0 ? "Random" : CtfMatch.MapSizes.Keys.ToList()[index - 1];

            if (index == 0)
            {
                int worldSizeIndex = new System.Random().Next(CtfMatch.MapSizes.Count);
                WorldSize = CtfMatch.MapSizes.Values.ToList()[worldSizeIndex];
            }
            else
            {
                WorldSize = CtfMatch.MapSizes.Values.ToList()[index - 1];
            }
        }

        public void SetSpawnTypeDropdownIndex(int index)
        {
            SpawnTypeDropdownIndex = index;
            SpawnTypeDropdownOption = index == 0 ? "Random" : HelperFunctions.GetEnumDescription((CharacterSpawnType)(index - 1));

            if (index == 0)
            {
                SpawnType = HelperFunctions.GetRandomEnumValue<CharacterSpawnType>();
            }
            else
            {
                SpawnType = (CharacterSpawnType)(index - 1);
            }
        }

        public void SetItemFrequency(ItemFrequency frequency)
        {
            ItemFrequency = frequency;
        }

        public void SetMultiplayerMode(MultiplayerMode mode)
        {
            MultiplayerMode = mode;
        }

        /// <summary>
        /// Makes new game setups in this session start with the current selections.
        /// </summary>
        public void RememberSelections()
        {
            LastSelections = this;
        }

        public int[] ToIntArray()
        {
            return new int[]
            {
                Seed,
                WorldGeneratorDropdownIndex,
                WorldGeneratorIndex,
                WorldSizeDropdownIndex,
                WorldSize,
                SpawnTypeDropdownIndex,
                (int)SpawnType,
                (int)ItemFrequency,
                (int)MultiplayerMode,
            };
        }
    }
}
