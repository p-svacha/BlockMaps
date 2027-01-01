using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Plants that only exist in Capture The Flag. They are added to the map by CtfMapGenerator.
    /// </summary>
    public static class PlantDefs
    {
        private const string PlantModelPath = "CaptureTheFlag/Models/Plants/";

        public static List<EntityDef> GetDefs()
        {
            return new List<EntityDef>()
            {
                new EntityDef()
                {
                    DefName = "MysberryBush",
                    Label = "Mysberry Bush",
                    Description = "Grows up to 3 Mysberries over time.",
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(PlantModelPath + "MysberryBush"),
                    Dimensions = new Vector3Int(2, 2, 2), // Hides dogs, but humans can look over it
                    Impassable = true,
                    BlocksVision = true,
                    MaxGroundAltitudeDifference = 1,
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneModel,
                        Model = Resources.Load<GameObject>(PlantModelPath + "MysberryBush"),
                        PositionType = PositionType.LowestPoint,
                        AttachmentPoints = new Dictionary<AttachmentPointType, List<AttachmentPoint>>()
                        {
                            {
                                AttachmentPointType.Fruit, new List<AttachmentPoint>()
                                {
                                    new AttachmentPoint() { Position = new Vector3(-0.5f, 0.7f, -0.46f), Rotation = new Vector3(-28f, 20f, 28f) },
                                    new AttachmentPoint() { Position = new Vector3(0.61f, 0.7f, -0.1f), Rotation = new Vector3(-8f, 0f, -35f) },
                                    new AttachmentPoint() { Position = new Vector3(-0.1f, 0.68f, 0.58f), Rotation = new Vector3(35f, 0f, 6f) },
                                }
                            },
                        },
                    },
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_GrowsItems()
                        {
                            Item = EntityDefOf.CtfItem_Mysberry,
                            Attachment = new AttachmentProperties()
                            {
                                Model = Resources.Load<GameObject>(PlantModelPath + "Mysberry"),
                                Point = AttachmentPointType.Fruit,
                                ColorMaterialIndex = 0,
                            },
                            MaxItems = 3,
                            MaxItemsAtStart = 2,
                            MinTurns = 3,
                            MaxTurns = 10,
                        },
                    },
                },
            };
        }
    }

    public static partial class EntityDefOf
    {
        public static EntityDef MysberryBush;
    }
}
