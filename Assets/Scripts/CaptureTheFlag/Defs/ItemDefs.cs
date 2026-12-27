using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static BlockmapFramework.GlobalEntityDefs;

namespace CaptureTheFlag
{
    public static class ItemDefs
    {
        private const string ItemTexturePath = "CaptureTheFlag/Items/";

        private static EntityDef ItemBaseDef = new EntityDef()
        {
            EntityClass = typeof(CtfItem),
            Dimensions = new Vector3Int(1, 2, 1),
            Impassable = false,
            BlocksVision = false,
            CanBeHeldByOtherEntities = true,
            ExploredBehaviour = ExploredBehaviour.ExploredUntilNotSeenOnLastKnownPosition,
            RenderProperties = new EntityRenderProperties()
            {
                RenderType = EntityRenderType.StandaloneModel,
                Model = Resources.Load<GameObject>("CaptureTheFlag/Models/item_frame_fbx"),
                PositionType = PositionType.HighestPoint,
            }
        };

        public static List<EntityDef> GetDefs()
        {
            return new List<EntityDef>()
            {
                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_Apple",
                    Label = "apple",
                    Description = "Restores 20 stamina.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "Apple"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Consumable,
                            Rarity = ItemRarityDefOf.Common,
                            StaminaRestored = 20f,
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_Carrot",
                    Label = "carrot",
                    Description = "Restores 10 stamina and gives +1 vision for 5 turns.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "Carrot"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Consumable,
                            Rarity = ItemRarityDefOf.Common,
                            StaminaRestored = 10f,
                            GivenModifier = ModifierDefOf.Carrot,
                            ModifierTurns = 5,
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_RunningShoes",
                    Label = "running shoes",
                    Description = "Gives +1 speed.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "RunningShoes"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Passive,
                            Rarity = ItemRarityDefOf.Rare,
                            GivenModifier = ModifierDefOf.RunningShoes,
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_CamouflageCloak",
                    Label = "camouflage cloak",
                    Description = "Makes the character invisible for 2 turns.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "CamouflageCloak"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Simple,
                            Rarity = ItemRarityDefOf.Epic,
                            UseCost = 2f,
                            GivenModifier = ModifierDefOf.Invisible,
                            ModifierTurns = 2,
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_ColorTrap",
                    Label = "color trap",
                    Description = "Can be placed up to 4 tiles away. An opponent who walks onto it stops there and stays visible for 5 turns.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "ColorTrap"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Simple,
                            Rarity = ItemRarityDefOf.Rare,
                            UseCost = 2f,
                            PlacedEntity = EntityDefOf.ColorTrap,
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_BearTrap",
                    Label = "bear trap",
                    Description = "Can be placed up to 4 tiles away. An opponent who walks onto it can't do anything for the rest of this turn and the next 3, and is visible during that time.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "BearTrap"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Simple,
                            Rarity = ItemRarityDefOf.Epic,
                            UseCost = 2f,
                            PlacedEntity = EntityDefOf.BearTrap,
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_JailTrap",
                    Label = "jail trap",
                    Description = "Can be placed up to 4 tiles away. An opponent who walks onto it goes to jail.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "JailTrap"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Simple,
                            Rarity = ItemRarityDefOf.Legendary,
                            UseCost = 2f,
                            PlacedEntity = EntityDefOf.JailTrap,
                        },
                    },
                },
            };
        }
    }

    public static partial class EntityDefOf
    {
        public static EntityDef CtfItem_Apple;
        public static EntityDef CtfItem_Carrot;
        public static EntityDef CtfItem_RunningShoes;
        public static EntityDef CtfItem_CamouflageCloak;
        public static EntityDef CtfItem_ColorTrap;
        public static EntityDef CtfItem_BearTrap;
        public static EntityDef CtfItem_JailTrap;
    }
}
