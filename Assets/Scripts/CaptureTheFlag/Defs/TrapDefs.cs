using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Traps are entities that get placed by items.
    /// </summary>
    public static class TrapDefs
    {
        private const string TrapModelPath = "CaptureTheFlag/Models/Placeables/";

        private static EntityDef TrapBaseDef = new EntityDef()
        {
            Dimensions = new Vector3Int(2, 1, 2),
            Impassable = false,
            BlocksVision = false,
            VisibilityMode = VisibilityMode.Invisible,
            RequiresFlatTerrain = true,
            RenderProperties = new EntityRenderProperties(), // Each trap has its own
        };

        public static List<EntityDef> GetDefs()
        {
            return new List<EntityDef>()
            {
                new EntityDef(TrapBaseDef)
                {
                    DefName = "ColorTrap",
                    Label = "armed Color Trap",
                    Description = "A trap that covers its victim in color.",
                    UiSprite = HelperFunctions.TextureToSprite("CaptureTheFlag/Items/ColorTrap"),
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneModel,
                        Model = Resources.Load<GameObject>(TrapModelPath + "ColorTrap"),
                        PlayerColorMaterialIndex = 1,
                    },
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_Trap()
                        {
                            GivenModifiers = new Dictionary<ModifierDef, int>() { { ModifierDefOf.Visible, 5 } },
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
                        Model = Resources.Load<GameObject>(TrapModelPath + "SlimeTrap"),
                        PlayerColorMaterialIndex = 1,
                    },
                    Components = new List<CompProperties>()
                    {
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
                        Model = Resources.Load<GameObject>(TrapModelPath + "BearTrap"),
                        PlayerColorMaterialIndex = 1,
                    },
                    Components = new List<CompProperties>()
                    {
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
                        Model = Resources.Load<GameObject>(TrapModelPath + "JailTrap"),
                        PlayerColorMaterialIndex = 1,
                    },
                    Components = new List<CompProperties>()
                    {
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
        public static EntityDef ColorTrap;
        public static EntityDef SlimeTrap;
        public static EntityDef BearTrap;
        public static EntityDef JailTrap;
    }
}
