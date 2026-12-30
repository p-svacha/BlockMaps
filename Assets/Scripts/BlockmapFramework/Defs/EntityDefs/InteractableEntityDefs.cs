using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static BlockmapFramework.GlobalEntityDefs;

namespace BlockmapFramework
{
    /// <summary>
    /// Entities that can be used to change their state, like doors.
    /// </summary>
    public static class InteractableEntityDefs
    {
        private const string IconPath = "UI/InteractableIcons/";

        public static List<EntityDef> GetDefs()
        {
            return new List<EntityDef>()
            {
                new EntityDef()
                {
                    DefName = "Door",
                    Label = "door",
                    Description = "A simple door that can be opened and closed.",
                    UiSprite = HelperFunctions.TextureToSprite(ThumbnailPath + "Interactables/Door"),
                    VariableHeight = true,
                    Impassable = false,
                    Shape = new EntityShape()
                    {
                        BlockedParts = new Dictionary<Vector2Int, List<Direction>>()
                        {
                            { new Vector2Int(0, 0), new List<Direction>() { Direction.N } },
                        },
                    },
                    VisionColliderType = VisionColliderType.MeshCollider,
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneGenerated,
                        StandaloneRenderFunction = DoorMeshGenerator.GenerateDoorMesh,
                        PositionType = PositionType.Custom,
                        GetWorldPositionFunction = DoorMeshGenerator.GetWorldPosition,
                    },
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_States()
                        {
                            States = new List<EntityState>()
                            {
                                new EntityState()
                                {
                                    Label = "closed",
                                },
                                new EntityState()
                                {
                                    Label = "open",
                                    Rotation = new Vector3(0f, -90f, 0f),
                                    Offset = new Vector3(-DoorMeshGenerator.OPEN_OFFSET, 0f, 0f),
                                    Shape = new EntityShape()
                                    {
                                        BlockedParts = new Dictionary<Vector2Int, List<Direction>>()
                                        {
                                            { new Vector2Int(0, 0), new List<Direction>() { Direction.E } },
                                        },
                                    },
                                },
                            },
                        },
                        new CompProperties_Interactable()
                        {
                            Icon = ResourceManager.LoadSprite(IconPath + "Door"),
                            RequiredSkill = InteractionCategory.Intermediate,
                            InteractionLabels = new List<string>() { "close", "open" },
                        },
                    },
                },

                GetSlidingGateDef("SlidingGate_2", "sliding gate", width: 2),
                GetSlidingGateDef("SlidingGate_3", "wide sliding gate", width: 3),
            };
        }

        /// <summary>
        /// The first half of a sliding gate is where it stands when closed, the second half is the space it needs to open.
        /// </summary>
        private static EntityDef GetSlidingGateDef(string defName, string label, int width)
        {
            return new EntityDef()
            {
                DefName = defName,
                Label = label,
                Description = "A wooden gate that slides to the side.",
                UiSprite = HelperFunctions.TextureToSprite(ThumbnailPath + "Interactables/" + defName),
                Dimensions = new Vector3Int(2 * width, 1, 1),
                VariableHeight = true,
                Impassable = false,
                RequiresFlatTerrain = true,
                Shape = GetSlidingGateShape(startX: 0, width),
                VisionColliderType = VisionColliderType.MeshCollider,
                RenderProperties = new EntityRenderProperties()
                {
                    RenderType = EntityRenderType.StandaloneGenerated,
                    StandaloneRenderFunction = (meshBuilder, height, isMirrored, isPreview) => SlidingGateMeshGenerator.GenerateSlidingGateMesh(meshBuilder, width, height, isMirrored, isPreview),
                },
                Components = new List<CompProperties>()
                {
                    new CompProperties_States()
                    {
                        Duration = 1f,
                        States = new List<EntityState>()
                        {
                            new EntityState()
                            {
                                Label = "closed",
                            },
                            new EntityState()
                            {
                                Label = "open",
                                Offset = new Vector3(width, 0f, 0f),
                                Shape = GetSlidingGateShape(startX: width, width),
                            },
                        },
                    },
                    new CompProperties_Interactable()
                    {
                        Icon = ResourceManager.LoadSprite(IconPath + "SlidingGate"),
                        RequiredSkill = InteractionCategory.Intermediate,
                        InteractionLabels = new List<string>() { "close", "open" },
                    },
                },
            };
        }

        private static EntityShape GetSlidingGateShape(int startX, int width)
        {
            return new EntityShape()
            {
                BlockedParts = Enumerable.Range(startX, width).ToDictionary(x => new Vector2Int(x, 0), x => new List<Direction>() { Direction.N }),
            };
        }
    }

    public static partial class EntityDefOf
    {
        public static EntityDef Door;
        public static EntityDef SlidingGate_2;
        public static EntityDef SlidingGate_3;
    }
}
