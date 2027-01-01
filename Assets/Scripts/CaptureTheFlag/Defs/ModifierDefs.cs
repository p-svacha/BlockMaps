using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    public static class ModifierDefs
    {
        private const string ItemTexturePath = "CaptureTheFlag/Items/";
        private const string BerryTexturePath = "CaptureTheFlag/Berries/";

        public static List<ModifierDef> GetDefs()
        {
            AttachmentProperties flagAttachment = new AttachmentProperties()
            {
                Model = Resources.Load<GameObject>("Models/EntityModels/flag/flag_fbx"),
                Point = AttachmentPointType.Carry,
                PlayerColorMaterialIndex = 1,
            };

            AttachmentProperties slimeAttachment = new AttachmentProperties()
            {
                Scatter = new ScatterProperties()
                {
                    Models = LoadSplashModels("SlimeBlob", "SlimeDrip", "SlimeDripLong"),
                    Amount = 20,
                    MinScale = 0.45f,
                    MaxScale = 0.9f,
                    HangsDown = true,
                },
            };

            return new List<ModifierDef>()
            {
                new ModifierDef()
                {
                    DefName = "Jailed",
                    Label = "jailed",
                    Description = "Can't do anything.",
                    UiSprite = ResourceManager.LoadSprite("CaptureTheFlag/ActionIcons/Jail"),
                    Sentiment = Sentiment.Bad,
                    ImmediateEffect = character => character.MoveToJail(),
                    EndEffect = character => character.Owner.OnCharacterGotReleasedFromJail(character),
                    PreventsActing = true,
                },

                new ModifierDef()
                {
                    DefName = "Respawned",
                    Label = "respawned",
                    Description = "Can't do anything.",
                    UiSprite = HelperFunctions.TextureToSprite("CaptureTheFlag/Icons/Unlocked"),
                    Sentiment = Sentiment.Neutral,
                    PreventsActing = true,
                },

                new ModifierDef()
                {
                    DefName = "Carrot",
                    Label = "Carrot",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "Carrot"),
                    SkillChanges = new Dictionary<SkillDef, int>() { { SkillDefOf.Vision, 1 } },
                },

                new ModifierDef()
                {
                    DefName = "Banana",
                    Label = "Banana",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "Banana"),
                    SkillChanges = new Dictionary<SkillDef, int>() { { SkillDefOf.Endurance, 1 } },
                },

                new ModifierDef()
                {
                    DefName = "JellyBaby",
                    Label = "Jelly Baby",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "JellyBaby"),
                    SkillChanges = new Dictionary<SkillDef, int>() { { SkillDefOf.Hiking, 1 } },
                },

                new ModifierDef()
                {
                    DefName = "Zoomies",
                    Label = "Zoomies",
                    UiSprite = HelperFunctions.TextureToSprite("CaptureTheFlag/Icons/Lightning"), // No attachment on purpose, the opponent shouldn't know about it
                    SkillChanges = new Dictionary<SkillDef, int>() { { SkillDefOf.Speed, 1 } },
                    ActionPointsPerTurnChange = 5f,
                },

                new ModifierDef()
                {
                    DefName = "RunningShoes",
                    Label = "Running Shoes",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "RunningShoes"),
                    SkillChanges = new Dictionary<SkillDef, int>() { { SkillDefOf.Speed, 1 } },
                    Attachment = new AttachmentProperties()
                    {
                        Model = Resources.Load<GameObject>("CaptureTheFlag/Models/Equipment/RunningShoes"),
                        Point = AttachmentPointType.Feet,
                    },
                },

                new ModifierDef()
                {
                    DefName = "TrekkingPoles",
                    Label = "Trekking Poles",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "TrekkingPoles"),
                    SkillChanges = new Dictionary<SkillDef, int>() { { SkillDefOf.Hiking, 1 } },
                    Attachment = new AttachmentProperties()
                    {
                        Model = Resources.Load<GameObject>("CaptureTheFlag/Models/Equipment/TrekkingPoles"),
                        Point = AttachmentPointType.Feet,
                    },
                },

                new ModifierDef()
                {
                    DefName = "XRayGlasses",
                    Label = "X-Ray Glasses",
                    Description = "Sees invisible things.\nSees through walls.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "XRayGlasses"),
                    VisionModeOverride = VisionMode.XRay,
                    SeesInvisible = true,
                    Attachment = new AttachmentProperties()
                    {
                        Model = Resources.Load<GameObject>("CaptureTheFlag/Models/Equipment/XRayGlasses"),
                        Point = AttachmentPointType.Head,
                    },
                },

                new ModifierDef()
                {
                    DefName = "Invisible",
                    Label = "invisible",
                    Description = "Can't be seen by the opponent.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "CamouflageCloak"),
                    VisibilityMode = VisibilityMode.Invisible,
                },

                new ModifierDef()
                {
                    DefName = "Colored",
                    Label = "colored",
                    Description = "Always seen by the opponent.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "ColorTrap"),
                    Sentiment = Sentiment.Bad,
                    VisibilityMode = VisibilityMode.Revealed,
                    Attachment = new AttachmentProperties()
                    {
                        Scatter = new ScatterProperties()
                        {
                            Models = LoadSplashModels("PaintPink", "PaintYellow", "PaintBlue", "PaintOrange"),
                            Amount = 22,
                            MinScale = 0.45f,
                            MaxScale = 0.9f,
                        },
                    },
                },

                new ModifierDef()
                {
                    DefName = "Trapped",
                    Label = "trapped",
                    Description = "Can't do anything.\nAlways seen by the opponent.",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "BearTrap"),
                    Sentiment = Sentiment.Bad,
                    PreventsActing = true,
                    VisibilityMode = VisibilityMode.Revealed,
                    Attachment = new AttachmentProperties()
                    {
                        Model = Resources.Load<GameObject>("CaptureTheFlag/Models/Placeables/BearTrap"),
                        Point = AttachmentPointType.Feet,
                        PlayerColorMaterialIndex = 1,
                    },
                    AttachmentHasOpponentColor = true,
                },

                new ModifierDef()
                {
                    DefName = "Slimed",
                    Label = "slimed",
                    UiSprite = HelperFunctions.TextureToSprite(ItemTexturePath + "SlimeTrap"),
                    Sentiment = Sentiment.Bad,
                    SkillChanges = DefDatabase<SkillDef>.AllDefs.ToDictionary(s => s, s => -1),
                    Attachment = slimeAttachment,
                },

                new ModifierDef()
                {
                    DefName = "SpeedBerry",
                    Label = "Speed Berry",
                    UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "SpeedBerry"),
                    SkillChanges = new Dictionary<SkillDef, int>() { { SkillDefOf.Speed, 1 } },
                },

                new ModifierDef()
                {
                    DefName = "VisionBerry",
                    Label = "Vision Berry",
                    UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "VisionBerry"),
                    SkillChanges = new Dictionary<SkillDef, int>() { { SkillDefOf.Vision, 1 } },
                },

                new ModifierDef()
                {
                    DefName = "EnduranceBerry",
                    Label = "Endurance Berry",
                    UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "EnduranceBerry"),
                    SkillChanges = new Dictionary<SkillDef, int>() { { SkillDefOf.Endurance, 1 } },
                },

                new ModifierDef()
                {
                    DefName = "MagicBerry",
                    Label = "Magic Berry",
                    UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "MagicBerry"),
                    SkillChanges = DefDatabase<SkillDef>.AllDefs.ToDictionary(s => s, s => 1),
                },

                new ModifierDef()
                {
                    DefName = "EnergyBerry",
                    Label = "Energy Berry",
                    Description = "Gave 10 Energy.",
                    UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "EnergyBerry"),
                    ImmediateEffect = character => character.AddEnergy(10f),
                },

                new ModifierDef()
                {
                    DefName = "InvisibilityBerry",
                    Label = "Invisibility Berry",
                    Description = "Can't be seen by the opponent.",
                    UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "InvisibilityBerry"),
                    VisibilityMode = VisibilityMode.Invisible,
                },

                new ModifierDef()
                {
                    DefName = "XRayBerry",
                    Label = "X-Ray Berry",
                    Description = "Sees invisible things.\nSees through walls.",
                    UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "XRayBerry"),
                    VisionModeOverride = VisionMode.XRay,
                    SeesInvisible = true,
                },

                new ModifierDef()
                {
                    DefName = "TastelessBerry",
                    Label = "Tasteless Berry",
                    Description = "No effect.",
                    UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "TastelessBerry"),
                    Sentiment = Sentiment.Neutral,
                },

                new ModifierDef()
                {
                    DefName = "SlowBerry",
                    Label = "Slow Berry",
                    UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "SlowBerry"),
                    Sentiment = Sentiment.Bad,
                    SkillChanges = new Dictionary<SkillDef, int>() { { SkillDefOf.Speed, -1 } },
                },

                new ModifierDef()
                {
                    DefName = "BlurryBerry",
                    Label = "Blurry Berry",
                    UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "BlurryBerry"),
                    Sentiment = Sentiment.Bad,
                    SkillChanges = new Dictionary<SkillDef, int>() { { SkillDefOf.Vision, -1 } },
                },

                new ModifierDef()
                {
                    DefName = "SlimeBerry",
                    Label = "Slime Berry",
                    UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "SlimeBerry"),
                    Sentiment = Sentiment.Bad,
                    SkillChanges = DefDatabase<SkillDef>.AllDefs.ToDictionary(s => s, s => -1),
                    Attachment = slimeAttachment,
                },

                new ModifierDef()
                {
                    DefName = "StunBerry",
                    Label = "Stun Berry",
                    Description = "Can't do anything.",
                    UiSprite = HelperFunctions.TextureToSprite(BerryTexturePath + "StunBerry"),
                    Sentiment = Sentiment.Bad,
                    PreventsActing = true,
                },

                new ModifierDef()
                {
                    DefName = "CarryingFlag",
                    Label = "carrying the flag",
                    Description = "Wins in own territory.\nCan be tagged in neutral territory.",
                    UiSprite = HelperFunctions.TextureToSprite("CaptureTheFlag/Icons/Flag"),
                    IsTaggableInNeutral = true,
                    Attachment = flagAttachment,
                    AttachmentHasOpponentColor = true,
                },

                new ModifierDef()
                {
                    DefName = "HoldingOwnFlag",
                    Label = "holding own flag",
                    Description = "The flag is placed when this ends.",
                    UiSprite = HelperFunctions.TextureToSprite("CaptureTheFlag/Icons/Flag"),
                    Sentiment = Sentiment.Neutral,
                    Attachment = flagAttachment,
                },

                new ModifierDef()
                {
                    DefName = "InOwnFlagZone",
                    Label = "in own flag zone",
                    Description = "Can't tag opponents.\nGets moved out of the zone when this ends.",
                    UiSprite = HelperFunctions.TextureToSprite("CaptureTheFlag/Icons/Flag"),
                    Sentiment = Sentiment.Bad,
                    EndEffect = character => character.MoveOutOfOwnFlagZone(),
                    PreventsTagging = true,
                },
            };
        }

        private static List<GameObject> LoadSplashModels(params string[] names) => names.Select(name => Resources.Load<GameObject>("CaptureTheFlag/Models/Splashes/" + name)).ToList();
    }

    [DefOf]
    public static class ModifierDefOf
    {
        public static ModifierDef Jailed;
        public static ModifierDef Respawned;
        public static ModifierDef Carrot;
        public static ModifierDef Banana;
        public static ModifierDef JellyBaby;
        public static ModifierDef Zoomies;
        public static ModifierDef RunningShoes;
        public static ModifierDef TrekkingPoles;
        public static ModifierDef XRayGlasses;
        public static ModifierDef Invisible;
        public static ModifierDef Colored;
        public static ModifierDef Trapped;
        public static ModifierDef Slimed;
        public static ModifierDef SpeedBerry;
        public static ModifierDef VisionBerry;
        public static ModifierDef EnduranceBerry;
        public static ModifierDef MagicBerry;
        public static ModifierDef EnergyBerry;
        public static ModifierDef InvisibilityBerry;
        public static ModifierDef XRayBerry;
        public static ModifierDef TastelessBerry;
        public static ModifierDef SlowBerry;
        public static ModifierDef BlurryBerry;
        public static ModifierDef SlimeBerry;
        public static ModifierDef StunBerry;
        public static ModifierDef CarryingFlag;
        public static ModifierDef HoldingOwnFlag;
        public static ModifierDef InOwnFlagZone;
    }
}
