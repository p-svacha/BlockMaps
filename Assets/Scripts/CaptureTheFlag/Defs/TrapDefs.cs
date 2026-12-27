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
        private const float PLATE_MARGIN = 0.1f;
        private const float PLATE_HEIGHT = 0.06f;
        private const float BUTTON_SIZE = 0.8f;
        private const float BUTTON_HEIGHT = 0.14f;

        private static EntityDef TrapBaseDef = new EntityDef()
        {
            Dimensions = new Vector3Int(2, 1, 2),
            Impassable = false,
            BlocksVision = false,
            VisibilityMode = VisibilityMode.Invisible,
            RequiresFlatTerrain = true,
            RenderProperties = new EntityRenderProperties()
            {
                RenderType = EntityRenderType.StandaloneGenerated,
                StandaloneRenderFunction = GenerateTrapMesh,
            },
        };

        public static List<EntityDef> GetDefs()
        {
            return new List<EntityDef>()
            {
                new EntityDef(TrapBaseDef)
                {
                    DefName = "ColorTrap",
                    Label = "armed color trap",
                    Description = "A trap that covers its victim in color.",
                    UiSprite = HelperFunctions.TextureToSprite("CaptureTheFlag/Items/ColorTrap"),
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
                    DefName = "BearTrap",
                    Label = "armed bear trap",
                    Description = "A trap that holds its victim in place.",
                    UiSprite = HelperFunctions.TextureToSprite("CaptureTheFlag/Items/BearTrap"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_Trap()
                        {
                            GivenModifiers = new Dictionary<ModifierDef, int>() { { ModifierDefOf.Trapped, 4 } }, // The current turn and the next 3
                        },
                    },
                },
            };
        }

        /// <summary>
        /// Simple placeholder with a button on a plate, until there are models for the traps.
        /// </summary>
        private static void GenerateTrapMesh(MeshBuilder meshBuilder, int height, bool isMirrored, bool isPreview)
        {
            int plateSubmesh = meshBuilder.GetSubmesh(isPreview ? MaterialManager.BuildPreviewMaterial : MaterialManager.LoadMaterial("Materials/NodeMaterials/MetalDark"));
            int buttonSubmesh = meshBuilder.GetSubmesh(isPreview ? MaterialManager.BuildPreviewMaterial : MaterialManager.LoadMaterial("Materials/NodeMaterials/TilesBlue"));

            float plateSize = 2f - 2 * PLATE_MARGIN;
            meshBuilder.BuildCube(plateSubmesh, new Vector3(-plateSize / 2f, 0f, -plateSize / 2f), new Vector3(plateSize, PLATE_HEIGHT, plateSize));
            meshBuilder.BuildCube(buttonSubmesh, new Vector3(-BUTTON_SIZE / 2f, 0f, -BUTTON_SIZE / 2f), new Vector3(BUTTON_SIZE, BUTTON_HEIGHT, BUTTON_SIZE));
        }
    }

    public static partial class EntityDefOf
    {
        public static EntityDef ColorTrap;
        public static EntityDef BearTrap;
    }
}
