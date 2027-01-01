using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Entities that get placed by items.
    /// </summary>
    public static class PlaceableDefs
    {
        private const string PlaceableModelPath = "CaptureTheFlag/Models/Placeables/";

        private static EntityDef TrapBaseDef = new EntityDef()
        {
            Dimensions = new Vector3Int(2, 1, 2),
            Impassable = false,
            BlocksVision = false,
            VisibilityMode = VisibilityMode.Invisible,
            MaxGroundAltitudeDifference = 0,
            RenderProperties = new EntityRenderProperties(), // Each trap has its own
        };

        public static List<EntityDef> GetDefs()
        {
            return new List<EntityDef>()
            {
                new EntityDef()
                {
                    DefName = "Camera",
                    Label = "Camera",
                    Description = "Sees everything around it for a few turns.",
                    UiSprite = HelperFunctions.TextureToSprite("CaptureTheFlag/Items/Camera"),
                    Dimensions = new Vector3Int(1, 3, 1), // Same height as characters, so that it sees over the same things
                    Impassable = true,
                    BlocksVision = false,
                    VisionRange = SkillValues.VISION_RANGE[1],
                    MaxGroundAltitudeDifference = 1,
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneModel,
                        Model = Resources.Load<GameObject>(PlaceableModelPath + "Camera"),
                        PlayerColorMaterialIndex = 1,
                        PositionType = PositionType.LowestPoint,
                    },
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_Placeable() { Turns = 5 },
                    },
                },

                new EntityDef(TrapBaseDef)
                {
                    DefName = "ColorTrap",
                    Label = "armed Color Trap",
                    Description = "A trap that covers its victim in color.",
                    UiSprite = HelperFunctions.TextureToSprite("CaptureTheFlag/Items/ColorTrap"),
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneModel,
                        Model = Resources.Load<GameObject>(PlaceableModelPath + "ColorTrap"),
                        PlayerColorMaterialIndex = 1,
                    },
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_Placeable(),
                        new CompProperties_Trap()
                        {
                            GivenModifiers = new Dictionary<ModifierDef, int>() { { ModifierDefOf.Colored, 5 } },
                        },
                    },
                },

                new EntityDef(TrapBaseDef)
                {
                    DefName = "SlimeTrap",
                    Label = "armed Slime Trap",
                    Description = "A trap that covers its victim in slime.",
                    UiSprite = HelperFunctions.TextureToSprite("CaptureTheFlag/Items/SlimeTrap"),
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneModel,
                        Model = Resources.Load<GameObject>(PlaceableModelPath + "SlimeTrap"),
                        PlayerColorMaterialIndex = 1,
                    },
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_Placeable(),
                        new CompProperties_Trap()
                        {
                            GivenModifiers = new Dictionary<ModifierDef, int>() { { ModifierDefOf.Slimed, 5 } },
                        },
                    },
                },

                new EntityDef(TrapBaseDef)
                {
                    DefName = "BearTrap",
                    Label = "armed Bear Trap",
                    Description = "A trap that holds its victim in place.",
                    UiSprite = HelperFunctions.TextureToSprite("CaptureTheFlag/Items/BearTrap"),
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneModel,
                        Model = Resources.Load<GameObject>(PlaceableModelPath + "BearTrap"),
                        PlayerColorMaterialIndex = 1,
                    },
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_Placeable(),
                        new CompProperties_Trap()
                        {
                            GivenModifiers = new Dictionary<ModifierDef, int>() { { ModifierDefOf.Trapped, 4 } }, // The current turn and the next 3
                        },
                    },
                },

                new EntityDef(TrapBaseDef)
                {
                    DefName = "JailTrap",
                    Label = "armed Jail Trap",
                    Description = "A trap that sends its victim to jail.",
                    UiSprite = HelperFunctions.TextureToSprite("CaptureTheFlag/Items/JailTrap"),
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneModel,
                        Model = Resources.Load<GameObject>(PlaceableModelPath + "JailTrap"),
                        PlayerColorMaterialIndex = 1,
                    },
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_Placeable(),
                        new CompProperties_Trap()
                        {
                            GivenModifiers = new Dictionary<ModifierDef, int>() { { ModifierDefOf.Jailed, CtfMatch.JAIL_TIME } },
                        },
                    },
                },
            };
        }
    }

    public static partial class EntityDefOf
    {
        public static EntityDef Camera;
        public static EntityDef ColorTrap;
        public static EntityDef SlimeTrap;
        public static EntityDef BearTrap;
        public static EntityDef JailTrap;
    }
}
