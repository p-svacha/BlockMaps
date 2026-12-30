using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static CaptureTheFlag.SkillValues;

namespace CaptureTheFlag
{
    public static class SkillDefs
    {
        public static List<SkillDef> GetDefs()
        {
            return new List<SkillDef>()
            {
                // General
                new SkillDef()
                {
                    DefName = "Vision",
                    Label = "vision",
                    Description = "How far away this character can see things.",
                    Group = SkillGroup.General,
                    LevelDescriptions = new()
                    {
                        "Blind",
                        $"{VISION_RANGE[1]} tiles",
                        $"{VISION_RANGE[2]} tiles",
                        $"{VISION_RANGE[3]} tiles",
                    },
                },

                new SkillDef()
                {
                    DefName = "Endurance",
                    Label = "endurance",
                    Description = "How much energy this character regenerates at the start of each turn.",
                    Group = SkillGroup.General,
                    LevelDescriptions = new()
                    {
                        "No regeneration",
                        $"+{ENERGY_REGENERATION[1]} per turn",
                        $"+{ENERGY_REGENERATION[2]} per turn",
                        $"+{ENERGY_REGENERATION[3]} per turn",
                    },
                },

                new SkillDef()
                {
                    DefName = "Interaction",
                    Label = "interaction",
                    Description = "What this character can do with items and objects in the world, and how far it can throw items.",
                    Group = SkillGroup.General,
                    LevelDescriptions = new()
                    {
                        "Can't interact with items or objects",
                        "Can carry, throw and consume items",
                        $"Can also use equipment, all items & doors, throws {THROWING_APTITUDE[2]}x as far",
                        $"Items & doors cost half, throws {THROWING_APTITUDE[3]}x as far",
                    },
                },

                // Movement
                new SkillDef()
                {
                    DefName = "Speed",
                    Label = "speed",
                    Description = "How far this character can move within a turn. The faster, the fewer action points walking costs. Doesn't affect swimming.",
                    Group = SkillGroup.Movement,
                    LevelDescriptions = new()
                    {
                        "Unable to move",
                        "Normal speed",
                        $"{WALKING_APTITUDE[2]}x speed",
                        $"{WALKING_APTITUDE[3]}x speed",
                    },
                },

                new SkillDef()
                {
                    DefName = "Swimming",
                    Label = "swimming",
                    Description = "If this character can swim and how many action points it costs.",
                    Group = SkillGroup.Movement,
                    LevelDescriptions = new()
                    {
                        "Unable to enter water",
                        "Normal speed",
                        $"{SWIMMING_APTITUDE[2]}x speed",
                        $"{SWIMMING_APTITUDE[3]}x speed",
                    },
                },

                new SkillDef()
                {
                    DefName = "Climbing",
                    Label = "climbing",
                    Description = "What this character can climb and how many action points it costs.",
                    Group = SkillGroup.Movement,
                    LevelDescriptions = new()
                    {
                        "Unable to climb",
                        "Only easy things like ladders",
                        $"Up to medium difficulty, {CLIMBING_APTITUDE[2]}x as fast",
                        $"Everything climbable, {CLIMBING_APTITUDE[3]}x as fast",
                    },
                },

                new SkillDef()
                {
                    DefName = "Hiking",
                    Label = "hiking",
                    Description = "How well this character handles rough ground like grass, sand and shrubs, and how steep slopes and stairs can be.",
                    Group = SkillGroup.Movement,
                    LevelDescriptions = new()
                    {
                        "Only flat ground",
                        $"Slopes up to {MAX_SLOPE[1]}, stairs up to {MAX_STAIR_SLOPE[1]}",
                        $"Slopes up to {MAX_SLOPE[2]}, stairs up to {MAX_STAIR_SLOPE[2]}, slowed down 1/3 less",
                        $"Slopes up to {MAX_SLOPE[3]}, stairs up to {MAX_STAIR_SLOPE[3]}, slowed down 2/3 less",
                    },
                },
            };
        }
    }

    [DefOf]
    public static class SkillDefOf
    {
        public static SkillDef Vision;
        public static SkillDef Endurance;
        public static SkillDef Interaction;
        public static SkillDef Speed;
        public static SkillDef Swimming;
        public static SkillDef Climbing;
        public static SkillDef Hiking;
    }
}
