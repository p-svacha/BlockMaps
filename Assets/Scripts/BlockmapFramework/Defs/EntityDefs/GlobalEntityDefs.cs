using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace BlockmapFramework
{
    public static class GlobalEntityDefs
    {
        public static string EntityModelPath = "Models/EntityModels/";
        public static string ThumbnailPath = "BlockEditor/Thumbnails/";

        public static List<EntityDef> GetAllGlobalEntityDefs()
        {
            List<EntityDef> Defs = new List<EntityDef>()
            {
                new EntityDef()
                {
                    DefName = "ProcHedge",
                    Label = "hedge",
                    Description = "A solid hedge",
                    UiSprite = HelperFunctions.TextureToSprite(ThumbnailPath + "ProceduralEntities/Hedge"),
                    VariableHeight = true,
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.Batch,
                        PositionType = PositionType.FollowGround,
                        BatchRenderFunction = HedgeMeshGenerator.BuildHedgeMesh,
                    },
                },

                new EntityDef()
                {
                    DefName = "Ladder",
                    Label = "ladder",
                    Description = "A climbable ladder.",
                    EntityClass = typeof(Ladder),
                    VariableHeight = true,
                    WaterBehaviour = WaterBehaviour.AboveWater,
                    Impassable = false,
                    ClimbProperties = new EntityClimbProperties()
                    {
                        SkillRequirement = ClimbingCategory.Basic,
                        CostUp = 0.8f,
                        CostDown = 0.6f,
                        Width = LadderMeshGenerator.LADDER_POLE_SIZE,
                        IsClimbableFromOutside = false,
                    },
                    Shape = new EntityShape()
                    {
                        BlockedParts = new Dictionary<Vector2Int, List<Direction>>()
                        {
                            { new Vector2Int(0, 0), new List<Direction>() { Direction.N } },
                        },
                    },
                    BlocksVision = false,
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneGenerated,
                        StandaloneRenderFunction = LadderMeshGenerator.GenerateLadderMesh,
                        PositionType = PositionType.Custom,
                        GetWorldPositionFunction = Ladder.GetLadderWorldPosition,
                    },
                },

                new EntityDef()
                {
                    DefName = "Car01",
                    Label = "car 1",
                    Description = "A car.",
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "car/car1_fbx"),
                    Dimensions = new Vector3Int(4, 3, 2),
                    Shape = new EntityShape() // Flat hood, windshield as a slope, flat roof
                    {
                        TopSurface = SurfaceDefOf.DiamondPlate,
                        OverrideHeights = new Dictionary<Vector2Int, int>()
                        {
                            { new Vector2Int(0, 0), 2 },
                            { new Vector2Int(0, 1), 2 },
                        },
                        Nodes = new List<EntityNodeProperties>()
                        {
                            new EntityNodeProperties(new Vector2Int(1, 0), HelperFunctions.GetSlopeHeights(2, Direction.E), SurfaceDefOf.DiamondPlate),
                            new EntityNodeProperties(new Vector2Int(1, 1), HelperFunctions.GetSlopeHeights(2, Direction.E), SurfaceDefOf.DiamondPlate),
                        },
                    },
                    MaxGroundAltitudeDifference = 0,
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneModel,
                        Model = Resources.Load<GameObject>(EntityModelPath + "car/car1_fbx"),
                    },
                },

                new EntityDef()
                {
                    DefName = "Car02",
                    Label = "car 2",
                    Description = "A car.",
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "car/car2_fbx"),
                    Dimensions = new Vector3Int(3, 3, 2),
                    Shape = new EntityShape() // Flat hood, flat roof
                    {
                        TopSurface = SurfaceDefOf.DiamondPlate,
                        OverrideHeights = new Dictionary<Vector2Int, int>()
                        {
                            { new Vector2Int(0, 0), 2 },
                            { new Vector2Int(0, 1), 2 },
                        },
                    },
                    MaxGroundAltitudeDifference = 0,
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneModel,
                        Model = Resources.Load<GameObject>(EntityModelPath + "car/car2_fbx"),
                    },
                },

                new EntityDef()
                {
                    DefName = "Car03",
                    Label = "car 3",
                    Description = "A car.",
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "car/car3_fbx"),
                    Dimensions = new Vector3Int(4, 4, 2),
                    Shape = new EntityShape() // Very steep front, flat roof
                    {
                        TopSurface = SurfaceDefOf.DiamondPlate,
                        Nodes = new List<EntityNodeProperties>()
                        {
                            new EntityNodeProperties(new Vector2Int(0, 0), HelperFunctions.GetSlopeHeights(1, Direction.E, steepness: 3), SurfaceDefOf.DiamondPlate),
                            new EntityNodeProperties(new Vector2Int(0, 1), HelperFunctions.GetSlopeHeights(1, Direction.E, steepness: 3), SurfaceDefOf.DiamondPlate),
                        },
                    },
                    MaxGroundAltitudeDifference = 0,
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneModel,
                        Model = Resources.Load<GameObject>(EntityModelPath + "car/car3_fbx"),
                    },
                },

                new EntityDef()
                {
                    DefName = "Crate",
                    Label = "crate",
                    Description = "A crate.",
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "crate/crate01_fbx"),
                    Dimensions = new Vector3Int(2, 4, 2),
                    Shape = new EntityShape() { TopSurface = SurfaceDefOf.Wood },
                    ClimbProperties = new EntityClimbProperties()
                    {
                        SkillRequirement = ClimbingCategory.Basic,
                        Width = 0f,
                    },
                    MaxGroundAltitudeDifference = 0,
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneModel,
                        Model = Resources.Load<GameObject>(EntityModelPath + "crate/crate01_fbx"),
                    },
                },

                new EntityDef()
                {
                    DefName = "Saguaro_01_Big",
                    Label = "saguaro cactus",
                    Description = "",
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "cactus/saguaro01_fbx"),
                    Dimensions = new Vector3Int(1, 12, 1),
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneModel,
                        Model = Resources.Load<GameObject>(EntityModelPath + "cactus/saguaro01_fbx"),
                    },
                },

                new EntityDef()
                {
                    DefName = "Saguaro_01_Medium",
                    Label = "saguaro cactus",
                    Description = "",
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "cactus/saguaro01_fbx"),
                    Dimensions = new Vector3Int(1, 9, 1),
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneModel,
                        Model = Resources.Load<GameObject>(EntityModelPath + "cactus/saguaro01_fbx"),
                        ModelScale = new Vector3(0.75f, 0.75f, 0.75f),
                    },
                },

                new EntityDef()
                {
                    DefName = "Saguaro_01_Small",
                    Label = "saguaro cactus",
                    Description = "",
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "cactus/saguaro01_fbx"),
                    Dimensions = new Vector3Int(1, 6, 1),
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneModel,
                        Model = Resources.Load<GameObject>(EntityModelPath + "cactus/saguaro01_fbx"),
                        ModelScale = new Vector3(0.5f, 0.5f, 0.5f),
                    },
                },
            };

            Defs.AddRange(FenceEntityDefs.GetDefs());
            Defs.AddRange(InteractableEntityDefs.GetDefs());
            Defs.AddRange(RockEntityDefs.GetDefs());
            Defs.AddRange(ShrubEntityDefs.GetDefs());
            Defs.AddRange(TreeEntityDefs.GetDefs());

            return Defs;
        }
    }

    [DefOf]
    public static partial class EntityDefOf
    {
        public static EntityDef ProcHedge;
        public static EntityDef Ladder;

        // Cactus
        public static EntityDef Saguaro_01_Small;
        public static EntityDef Saguaro_01_Medium;
        public static EntityDef Saguaro_01_Big;
    }
}
