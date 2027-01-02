using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static BlockmapFramework.GlobalEntityDefs;

namespace BlockmapFramework
{
    public static class TreeEntityDefs
    {
        public static List<EntityDef> GetDefs()
        {
            // Base defs

            EntityDef TreeBase = new EntityDef()
            {
                Label = "tree",
                Impassable = true,
                BlocksVision = true,
                RenderProperties = new EntityRenderProperties()
                {
                    RenderType = EntityRenderType.StandaloneModel,
                }
            };

            EntityDef PineBase = new EntityDef(TreeBase)
            {
                Label = "pine tree",
                UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "trees/pine_tree_01_fbx"),
                RenderProperties = new EntityRenderProperties(TreeBase.RenderProperties)
                {
                    Model = Resources.Load<GameObject>(EntityModelPath + "trees/pine_tree_01_fbx"),
                },
            };

            EntityDef LogBase = new EntityDef(TreeBase)
            {
                Label = "log",
                Shape = new EntityShape() { TopSurface = SurfaceDefOf.Bark },
                MaxGroundAltitudeDifference = 0,
            };

            // Final defs

            return new List<EntityDef>()
            {
                new EntityDef(PineBase)
                {
                    DefName = "Pine_01_Tiny",
                    Dimensions = new Vector3Int(1, 3, 1),
                    RenderProperties = new EntityRenderProperties(PineBase.RenderProperties)
                    {
                        ModelScale = new Vector3(0.25f, 0.25f, 0.25f),
                    }
                },

                new EntityDef(PineBase)
                {
                    DefName = "Pine_01_Small",
                    Dimensions = new Vector3Int(2, 7, 2),
                    RenderProperties = new EntityRenderProperties(PineBase.RenderProperties)
                    {
                        ModelScale = new Vector3(0.6f, 0.6f, 0.6f),
                    }
                },

                new EntityDef(PineBase)
                {
                    DefName = "Pine_01_Medium",
                    Dimensions = new Vector3Int(3, 10, 3),
                    RenderProperties = new EntityRenderProperties(PineBase.RenderProperties)
                    {
                        ModelScale = new Vector3(0.9f, 0.9f, 0.9f),
                    }
                },

                new EntityDef(PineBase)
                {
                    DefName = "Pine_01_Big",
                    Dimensions = new Vector3Int(4, 13, 4),
                    RenderProperties = new EntityRenderProperties(PineBase.RenderProperties)
                    {
                        ModelScale = new Vector3(1.2f, 1.2f, 1.2f),
                    }
                },

                new EntityDef(TreeBase)
                {
                    DefName = "Palm_Tree_01",
                    Label = "palm tree",
                    Dimensions = new Vector3Int(1, 10, 1),
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "trees/palm_tree_01_fbx"),
                    RenderProperties = new EntityRenderProperties(TreeBase.RenderProperties)
                    {
                        Model = Resources.Load<GameObject>(EntityModelPath + "trees/palm_tree_01_fbx"),
                    },
                },

                new EntityDef(TreeBase)
                {
                    DefName = "Palm_Tree_02",
                    Label = "palm tree",
                    Dimensions = new Vector3Int(1, 10, 1),
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "trees/palm_tree_02_fbx"),
                    RenderProperties = new EntityRenderProperties(TreeBase.RenderProperties)
                    {
                        Model = Resources.Load<GameObject>(EntityModelPath + "trees/palm_tree_02_fbx"),
                        ModelScale = new Vector3(0.2f, 0.2f, 0.2f),
                    },
                },

                new EntityDef(TreeBase)
                {
                    DefName = "Dead_Tree_01",
                    Label = "dead tree",
                    Dimensions = new Vector3Int(1, 8, 1),
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "trees/dead_tree_01_fbx"),
                    RenderProperties = new EntityRenderProperties(TreeBase.RenderProperties)
                    {
                        Model = Resources.Load<GameObject>(EntityModelPath + "trees/dead_tree_01_fbx"),
                        ModelScale = new Vector3(1f, 1f, 1f),
                    },
                },
                new EntityDef(TreeBase)
                {
                    DefName = "Dead_Tree_02",
                    Label = "dead tree",
                    Dimensions = new Vector3Int(1, 10, 1),
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "trees/dead_tree_02_fbx"),
                    RenderProperties = new EntityRenderProperties(TreeBase.RenderProperties)
                    {
                        Model = Resources.Load<GameObject>(EntityModelPath + "trees/dead_tree_02_fbx"),
                        ModelScale = new Vector3(1f, 1f, 1f),
                    },
                },
                new EntityDef(TreeBase)
                {
                    DefName = "Dead_Tree_03",
                    Label = "dead tree",
                    Dimensions = new Vector3Int(1, 10, 1),
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "trees/dead_tree_03_fbx"),
                    RenderProperties = new EntityRenderProperties(TreeBase.RenderProperties)
                    {
                        Model = Resources.Load<GameObject>(EntityModelPath + "trees/dead_tree_03_fbx"),
                        ModelScale = new Vector3(1f, 1f, 1f),
                    },
                },
                new EntityDef(TreeBase)
                {
                    DefName = "Dead_Tree_04",
                    Label = "dead tree",
                    Dimensions = new Vector3Int(1, 6, 1),
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "trees/dead_tree_04_fbx"),
                    RenderProperties = new EntityRenderProperties(TreeBase.RenderProperties)
                    {
                        Model = Resources.Load<GameObject>(EntityModelPath + "trees/dead_tree_04_fbx"),
                        ModelScale = new Vector3(1f, 1f, 1f),
                    },
                },
                new EntityDef(TreeBase)
                {
                    DefName = "Dead_Tree_05",
                    Label = "dead tree",
                    Dimensions = new Vector3Int(1, 10, 1),
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "trees/dead_tree_05_fbx"),
                    RenderProperties = new EntityRenderProperties(TreeBase.RenderProperties)
                    {
                        Model = Resources.Load<GameObject>(EntityModelPath + "trees/dead_tree_05_fbx"),
                        ModelScale = new Vector3(1f, 1f, 1f),
                    },
                },

                new EntityDef(LogBase)
                {
                    DefName = "Log_01_Short",
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "trees/log_01_short_fbx"),
                    Dimensions = new Vector3Int(4, 2, 1),
                    RenderProperties = new EntityRenderProperties(LogBase.RenderProperties)
                    {
                        Model = Resources.Load<GameObject>(EntityModelPath + "trees/log_01_short_fbx"),
                    },
                },

                new EntityDef(LogBase)
                {
                    DefName = "Log_01_Long",
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "trees/log_01_long_fbx"),
                    Dimensions = new Vector3Int(6, 2, 1),
                    RenderProperties = new EntityRenderProperties(LogBase.RenderProperties)
                    {
                        Model = Resources.Load<GameObject>(EntityModelPath + "trees/log_01_long_fbx"),
                    },
                },
            };
        }
    }

    public static partial class EntityDefOf
    {
        public static EntityDef Pine_01_Tiny;
        public static EntityDef Pine_01_Small;
        public static EntityDef Pine_01_Medium;
        public static EntityDef Pine_01_Big;

        public static EntityDef Palm_Tree_01;
        public static EntityDef Palm_Tree_02;

        public static EntityDef Dead_Tree_01;
        public static EntityDef Dead_Tree_02;
        public static EntityDef Dead_Tree_03;
        public static EntityDef Dead_Tree_04;
        public static EntityDef Dead_Tree_05;

        public static EntityDef Log_01_Short;
        public static EntityDef Log_01_Long;
    }
}
