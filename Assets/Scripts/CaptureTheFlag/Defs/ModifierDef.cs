using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Defines a temporary or permanent effect on a character.
    /// <br/>The description should be as short as possible, and empty if there are only skill changes (the UI already lists them).
    /// </summary>
    public class ModifierDef : Def
    {
        /// <summary>
        /// If this is something good or bad for the character. Only used for display.
        /// </summary>
        public Sentiment Sentiment { get; init; } = Sentiment.Good;

        /// <summary>
        /// How many stars get added to or removed from skills. Removing never lowers a skill below SkillDef.MIN_LEVEL_WHEN_LOWERED.
        /// </summary>
        public Dictionary<SkillDef, int> SkillChanges { get; init; } = new();

        /// <summary>
        /// How many action points the character has more or less each turn, which is also their maximum.
        /// </summary>
        public float ActionPointsPerTurnChange { get; init; } = 0f;

        /// <summary>
        /// Something that happens once, every time a character gets this modifier.
        /// </summary>
        public System.Action<CtfCharacter> ImmediateEffect { get; init; } = null;

        /// <summary>
        /// Something that happens when the turns of this modifier run out, but not when it gets removed before.
        /// </summary>
        public System.Action<CtfCharacter> EndEffect { get; init; } = null;

        /// <summary>
        /// If true, the character gets no action points at the start of the turn and can't use any abilities, not even free ones.
        /// </summary>
        public bool PreventsActing { get; init; } = false;

        /// <summary>
        /// If true, nothing happens when the character is on the same tile as an opponent that could be tagged.
        /// </summary>
        public bool PreventsTagging { get; init; } = false;

        /// <summary>
        /// If true, the character can also be tagged in neutral territory, not only in the one of the opponent.
        /// </summary>
        public bool IsTaggableInNeutral { get; init; } = false;

        /// <summary>
        /// How the opponent can see the character. Invisible characters can still be tagged when an opponent ends up on the same tile.
        /// </summary>
        public VisibilityMode VisibilityMode { get; init; } = VisibilityMode.Normal;

        /// <summary>
        /// How the character sees, if it's different from the rest of the world.
        /// </summary>
        public VisionMode? VisionModeOverride { get; init; } = null;

        /// <summary>
        /// If true, the character also sees invisible characters and traps.
        /// </summary>
        public bool SeesInvisible { get; init; } = false;

        /// <summary>
        /// What is attached to the character while having this modifier, either one model or many scattered over the body.
        /// </summary>
        public AttachmentProperties Attachment { get; init; } = null;

        /// <summary>
        /// If true, the attached model has the color of the opponent, for things that belong to them.
        /// </summary>
        public bool AttachmentHasOpponentColor { get; init; } = false;

        public int GetSkillChange(SkillDef skill) => SkillChanges.TryGetValue(skill, out int change) ? change : 0;
    }

    public static class ModifierDefs
    {
        private const string ItemTexturePath = "CaptureTheFlag/Items/";

        public static List<ModifierDef> GetDefs()
        {
            AttachmentProperties flagAttachment = new AttachmentProperties()
            {
                Model = Resources.Load<GameObject>("Models/EntityModels/flag/flag_fbx"),
                Point = AttachmentPointType.Carry,
                PlayerColorMaterialIndex = 1,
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
                    ImmediateEffect = character => character.SetActionPointsToZero(),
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
                    Attachment = new AttachmentProperties()
                    {
                        Scatter = new ScatterProperties()
                        {
                            Models = LoadSplashModels("SlimeBlob", "SlimeDrip", "SlimeDripLong"),
                            Amount = 20,
                            MinScale = 0.45f,
                            MaxScale = 0.9f,
                            HangsDown = true,
                        },
                    },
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
        public static ModifierDef CarryingFlag;
        public static ModifierDef HoldingOwnFlag;
        public static ModifierDef InOwnFlagZone;
    }
}
