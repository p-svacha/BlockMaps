using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static BlockmapFramework.GlobalEntityDefs;

namespace CaptureTheFlag
{
    /// <summary>
    /// Labels of items are names, so every word is capitalized. Descriptions should be as short as possible, with a new line for each effect or sentence.
    /// </summary>
    public static class ItemDefs
    {
        private const string ItemTexturePath = "CaptureTheFlag/Items/";
        private const string BerryTexturePath = "CaptureTheFlag/Berries/";

        private static EntityDef ItemBaseDef = new EntityDef()
        {
            EntityClass = typeof(CtfItem),
            Dimensions = new Vector3Int(1, 2, 1),
            Impassable = false,
            BlocksVision = false,
            CanBeHeldByOtherEntities = true,
            WaterBehaviour = WaterBehaviour.AboveWater,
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
                    Label = "Apple",
                    Description = "+20 Energy",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "Apple"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Consumable,
                            Rarity = ItemRarityDefOf.Common,
                            EnergyRestored = 20f,
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_Carrot",
                    Label = "Carrot",
                    Description = "+10 Energy\n+1 Vision for 5 turns",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "Carrot"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Consumable,
                            Rarity = ItemRarityDefOf.Common,
                            EnergyRestored = 10f,
                            GivenModifiers = new List<ModifierDef>() { ModifierDefOf.Carrot },
                            ModifierTurns = 5,
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_Banana",
                    Label = "Banana",
                    Description = "+10 Energy\n+1 Endurance for 5 turns",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "Banana"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Consumable,
                            Rarity = ItemRarityDefOf.Common,
                            EnergyRestored = 10f,
                            GivenModifiers = new List<ModifierDef>() { ModifierDefOf.Banana },
                            ModifierTurns = 5,
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_JellyBaby",
                    Label = "Jelly Baby",
                    Description = "+10 Energy\n+1 Hiking for 5 turns",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "JellyBaby"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Consumable,
                            Rarity = ItemRarityDefOf.Common,
                            EnergyRestored = 10f,
                            GivenModifiers = new List<ModifierDef>() { ModifierDefOf.JellyBaby },
                            ModifierTurns = 5,
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_Mysberry",
                    Label = "Mysberry",
                    Description = "+2 Action Points\nRandom effect for 2 turns",
                    UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "MysberryRed"),
                    RenderProperties = new EntityRenderProperties(ItemBaseDef.RenderProperties)
                    {
                        // The color is random and says nothing about the effect
                        Variants = new List<EntityVariant>()
                        {
                            new EntityVariant() { VariantName = "Red", Color = new Color32(238, 16, 36, 255), UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "MysberryRed") },
                            new EntityVariant() { VariantName = "Orange", Color = new Color32(255, 122, 0, 255), UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "MysberryOrange") },
                            new EntityVariant() { VariantName = "Yellow", Color = new Color32(255, 214, 0, 255), UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "MysberryYellow") },
                            new EntityVariant() { VariantName = "Green", Color = new Color32(0, 205, 70, 255), UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "MysberryGreen") },
                            new EntityVariant() { VariantName = "Blue", Color = new Color32(0, 98, 255, 255), UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "MysberryBlue") },
                            new EntityVariant() { VariantName = "Pink", Color = new Color32(255, 30, 170, 255), UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "MysberryPink") },
                        },
                    },
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Consumable,
                            Rarity = ItemRarityDefOf.Common,
                            ActionPointsRestored = 2f,
                            GivenModifiers = new List<ModifierDef>()
                            {
                                ModifierDefOf.SpeedBerry,
                                ModifierDefOf.VisionBerry,
                                ModifierDefOf.EnduranceBerry,
                                ModifierDefOf.MagicBerry,
                                ModifierDefOf.EnergyBerry,
                                ModifierDefOf.InvisibilityBerry,
                                ModifierDefOf.XRayBerry,
                                ModifierDefOf.TastelessBerry,
                                ModifierDefOf.SlowBerry,
                                ModifierDefOf.BlurryBerry,
                                ModifierDefOf.SlimeBerry,
                                ModifierDefOf.StunBerry,
                            },
                            ModifierTurns = 2,
                            SpawnsRandomly = false,
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_EnergyDrink",
                    Label = "Energy Drink",
                    Description = "+6 Action Points",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "EnergyDrink"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Consumable,
                            Rarity = ItemRarityDefOf.Rare,
                            ActionPointsRestored = 6f,
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_DogTreat",
                    Label = "Dog Treat",
                    Description = "+10 Energy\n+1 Speed for 2 turns\n+5 Action Points for 2 turns",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "DogTreat"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Consumable,
                            Rarity = ItemRarityDefOf.Rare,
                            UsableBy = CharacterTypeDefOf.Dog,
                            EnergyRestored = 10f,
                            ActionPointsRestored = 5f,
                            GivenModifiers = new List<ModifierDef>() { ModifierDefOf.Zoomies },
                            ModifierTurns = 2,
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_RunningShoes",
                    Label = "Running Shoes",
                    Description = "+1 Speed",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "RunningShoes"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Equipment,
                            Rarity = ItemRarityDefOf.Epic,
                            GivenModifiers = new List<ModifierDef>() { ModifierDefOf.RunningShoes },
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_TrekkingPoles",
                    Label = "Trekking Poles",
                    Description = "+1 Hiking",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "TrekkingPoles"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Equipment,
                            Rarity = ItemRarityDefOf.Rare,
                            GivenModifiers = new List<ModifierDef>() { ModifierDefOf.TrekkingPoles },
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_XRayGlasses",
                    Label = "X-Ray Glasses",
                    Description = "See invisible things.\nSee through walls.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "XRayGlasses"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Equipment,
                            Rarity = ItemRarityDefOf.Legendary,
                            GivenModifiers = new List<ModifierDef>() { ModifierDefOf.XRayGlasses },
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_CamouflageCloak",
                    Label = "Camouflage Cloak",
                    Description = "Invisible for 2 turns.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "CamouflageCloak"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.SingleUse,
                            Rarity = ItemRarityDefOf.Epic,
                            UseCost = 2f,
                            GivenModifiers = new List<ModifierDef>() { ModifierDefOf.Invisible },
                            ModifierTurns = 2,
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_Camera",
                    Label = "Camera",
                    Description = "Sees everything within 5 tiles.\nBlocks its tile.\nLasts 5 turns.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "Camera"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Placeable,
                            Rarity = ItemRarityDefOf.Epic,
                            UseCost = 2f,
                            Effect = new ItemEffect_Place() { PlacedEntity = EntityDefOf.Camera },
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_ColorTrap",
                    Label = "Color Trap",
                    Description = "Stops an opponent.\nMakes them visible for 5 turns.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "ColorTrap"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Placeable,
                            Rarity = ItemRarityDefOf.Rare,
                            UseCost = 2f,
                            Effect = new ItemEffect_Place() { PlacedEntity = EntityDefOf.ColorTrap },
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_SlimeTrap",
                    Label = "Slime Trap",
                    Description = "Stops an opponent.\nLowers all their skills by 1 for 5 turns.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "SlimeTrap"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Placeable,
                            Rarity = ItemRarityDefOf.Rare,
                            UseCost = 2f,
                            Effect = new ItemEffect_Place() { PlacedEntity = EntityDefOf.SlimeTrap },
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_BearTrap",
                    Label = "Bear Trap",
                    Description = "Holds an opponent for 3 turns.\nMakes them visible.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "BearTrap"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Placeable,
                            Rarity = ItemRarityDefOf.Epic,
                            UseCost = 2f,
                            Effect = new ItemEffect_Place() { PlacedEntity = EntityDefOf.BearTrap },
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_JailTrap",
                    Label = "Jail Trap",
                    Description = "Sends an opponent to jail.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "JailTrap"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Placeable,
                            Rarity = ItemRarityDefOf.Legendary,
                            UseCost = 2f,
                            Effect = new ItemEffect_Place() { PlacedEntity = EntityDefOf.JailTrap },
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "CtfItem_Sledgehammer",
                    Label = "Sledgehammer",
                    Description = "Destroys an object or wall next to you.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "Sledgehammer"),
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.SingleUse,
                            Rarity = ItemRarityDefOf.Legendary,
                            UseCost = 4f,
                            Effect = new ItemEffect_Destroy() { Tool = Resources.Load<GameObject>("CaptureTheFlag/Models/Equipment/Sledgehammer") },
                        },
                    },
                },

                new EntityDef(ItemBaseDef)
                {
                    DefName = "Flag",
                    Label = "Flag",
                    Description = "Bring the enemy Flag to your own territory to win.",
                    UiSprite = HelperFunctions.TextureToSprite("CaptureTheFlag/Icons/Flag"),
                    EntityClass = typeof(CtfFlag),
                    Dimensions = new Vector3Int(1, 4, 1),
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneModel,
                        Model = Resources.Load<GameObject>(EntityModelPath + "flag/flag_fbx"),
                        PlayerColorMaterialIndex = 1,
                        PositionType = PositionType.CenterPoint,
                    },
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_CtfItem()
                        {
                            Category = ItemCategoryDefOf.Passive,
                            Rarity = ItemRarityDefOf.Unique,
                            GivenModifiers = new List<ModifierDef>() { ModifierDefOf.CarryingFlag },
                            SpawnsRandomly = false,
                        },
                        new CompProperties_States()
                        {
                            States = new List<EntityState>()
                            {
                                new EntityState() { Label = "placed" },
                                new EntityState() { Label = "dropped", Rotation = new Vector3(75f, 0f, 0f), Offset = new Vector3(0f, 0f, -0.91f), PositionType = PositionType.HighestPoint }, // Tips over around its foot, so the offset puts its middle on the tile
                            },
                        },
                    },
                },
            };
        }

        /// <summary>
        /// Returns all items that can be found on the map or by scavenging.
        /// </summary>
        public static List<EntityDef> GetRandomlySpawningItems()
        {
            return DefDatabase<EntityDef>.AllDefs.Where(d => d.HasCompProperties<CompProperties_CtfItem>() && d.GetCompProperties<CompProperties_CtfItem>().SpawnsRandomly).ToList();
        }

        /// <summary>
        /// Returns a random item out of all that spawn randomly, optionally only one for the given slot. The rarity is chosen first, so that the amount of items per rarity doesn't matter.
        /// </summary>
        public static EntityDef GetRandomItem(ItemSlot? slot = null)
        {
            Dictionary<ItemRarityDef, List<EntityDef>> itemsByRarity = GetRandomlySpawningItems()
                .Where(d => slot == null || d.GetCompProperties<CompProperties_CtfItem>().Category.Slot == slot)
                .GroupBy(d => d.GetCompProperties<CompProperties_CtfItem>().Rarity)
                .ToDictionary(g => g.Key, g => g.ToList());
            ItemRarityDef rarity = itemsByRarity.Keys.ToDictionary(r => r, r => r.Commonness).GetWeightedRandomElement();
            return itemsByRarity[rarity].RandomElement();
        }
    }

    public static partial class EntityDefOf
    {
        public static EntityDef CtfItem_Apple;
        public static EntityDef CtfItem_Carrot;
        public static EntityDef CtfItem_Banana;
        public static EntityDef CtfItem_JellyBaby;
        public static EntityDef CtfItem_Mysberry;
        public static EntityDef CtfItem_EnergyDrink;
        public static EntityDef CtfItem_DogTreat;
        public static EntityDef CtfItem_RunningShoes;
        public static EntityDef CtfItem_TrekkingPoles;
        public static EntityDef CtfItem_XRayGlasses;
        public static EntityDef CtfItem_CamouflageCloak;
        public static EntityDef CtfItem_Camera;
        public static EntityDef CtfItem_ColorTrap;
        public static EntityDef CtfItem_SlimeTrap;
        public static EntityDef CtfItem_BearTrap;
        public static EntityDef CtfItem_JailTrap;
        public static EntityDef CtfItem_Sledgehammer;
        public static EntityDef Flag;
    }
}
