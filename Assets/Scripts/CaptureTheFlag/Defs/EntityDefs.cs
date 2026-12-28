using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using static BlockmapFramework.GlobalEntityDefs;

namespace CaptureTheFlag
{
    public static class EntityDefs
    {
        public static List<EntityDef> GetCharacterDefs()
        {
            EntityDef HumanBase = new EntityDef()
            {
                EntityClass = typeof(CtfCharacter),
                UiSprite = Resources.Load<Sprite>("CaptureTheFlag/Characters/human_avatar"),
                Dimensions = new Vector3Int(1, 3, 1),
                Impassable = false,
                BlocksVision = false,
                WaterBehaviour = WaterBehaviour.HalfBelowWaterSurface,
                RenderProperties = new EntityRenderProperties()
                {
                    RenderType = EntityRenderType.StandaloneModel,
                    Model = Resources.Load<GameObject>(EntityModelPath + "human/human_fbx"),
                    PlayerColorMaterialIndex = 0,
                    PositionType = PositionType.CenterPoint,
                    AttachmentPoints = new Dictionary<AttachmentPointType, AttachmentPoint>()
                    {
                        { AttachmentPointType.Carry, new AttachmentPoint() { Position = new Vector3(0f, 0.45f, 0.38f), Rotation = new Vector3(0f, 180f, 0f) } }, // On the back
                        { AttachmentPointType.Feet, new AttachmentPoint() { Scale = new Vector3(0.6f, 0.6f, 0.6f) } },
                    },
                },
                Components = new List<CompProperties>()
                {
                    new CompProperties_Movement() { },
                    new CompProperties_CtfCharacter()
                    {
                        Avatar = Resources.Load<Sprite>("CaptureTheFlag/Characters/human_avatar"),
                        SkillLevels = new Dictionary<SkillDef, int>()
                        {
                            { SkillDefOf.Speed, 1 },
                            { SkillDefOf.Stamina, 2 },
                            { SkillDefOf.Vision, 2 },
                            { SkillDefOf.Interaction, 3 },
                            { SkillDefOf.Climbing, 1 },
                            { SkillDefOf.Swimming, 1 },
                            { SkillDefOf.Vaulting, 2 },
                            { SkillDefOf.Hiking, 1 },
                        },
                    },
                },
            };

            EntityDef DogBase = new EntityDef()
            {
                EntityClass = typeof(CtfCharacter),
                UiSprite = Resources.Load<Sprite>("CaptureTheFlag/Characters/dog_avatar"),
                Impassable = false,
                BlocksVision = false,
                WaterBehaviour = WaterBehaviour.HalfBelowWaterSurface,
                RenderProperties = new EntityRenderProperties()
                {
                    RenderType = EntityRenderType.StandaloneModel,
                    Model = Resources.Load<GameObject>(EntityModelPath + "dog/dog_2_fbx"),
                    PlayerColorMaterialIndex = 1,
                    PositionType = PositionType.CenterPoint,
                    AttachmentPoints = new Dictionary<AttachmentPointType, AttachmentPoint>()
                    {
                        { AttachmentPointType.Carry, new AttachmentPoint() { Position = new Vector3(0.38f, 0.39f, -0.42f), Rotation = new Vector3(0f, 0f, 90f), Scale = new Vector3(0.6f, 0.6f, 0.6f) } }, // Sideways in the mouth
                        { AttachmentPointType.Feet, new AttachmentPoint() { Scale = new Vector3(0.6f, 0.6f, 0.6f) } },
                    },
                },
                Components = new List<CompProperties>()
                {
                    new CompProperties_Movement() { },
                    new CompProperties_CtfCharacter()
                    {
                        Avatar = Resources.Load<Sprite>("CaptureTheFlag/Characters/dog_avatar"),
                        SkillLevels = new Dictionary<SkillDef, int>()
                        {
                            { SkillDefOf.Speed, 2 },
                            { SkillDefOf.Stamina, 1 },
                            { SkillDefOf.Vision, 1 },
                            { SkillDefOf.Interaction, 1 },
                            { SkillDefOf.Climbing, 0 },
                            { SkillDefOf.Swimming, 2 },
                            { SkillDefOf.Vaulting, 2 },
                            { SkillDefOf.Hiking, 2 },
                        },
                    },
                },
            };

            EntityDef alberto = new EntityDef(HumanBase)
            {
                DefName = "Human1",
                Label = "Climber",
                Description = "Very good and fast climber."
            };
            alberto.GetCompProperties<CompProperties_CtfCharacter>().SkillLevels[SkillDefOf.Climbing] = 3;
            alberto.GetCompProperties<CompProperties_CtfCharacter>().SkillLevels[SkillDefOf.Hiking] = 3;

            EntityDef usain = new EntityDef(HumanBase)
            {
                DefName = "Human2",
                Label = "Sprinter",
                Description = "Tall guy who is extremely fast but recovers slowly, meaning he needs to rest often.",
                Dimensions = new Vector3Int(1, 4, 1),
            };
            usain.RenderProperties.ModelScale = new Vector3(1f, 1.3f, 1f);
            usain.GetCompProperties<CompProperties_CtfCharacter>().SkillLevels[SkillDefOf.Speed] = 3;
            usain.GetCompProperties<CompProperties_CtfCharacter>().SkillLevels[SkillDefOf.Stamina] = 1;
            usain.GetCompProperties<CompProperties_CtfCharacter>().SkillLevels[SkillDefOf.Hiking] = 1;

            EntityDef eluid = new EntityDef(HumanBase)
            {
                DefName = "Human3",
                Label = "Jogger",
                Description = "Quite fast and recovers very quickly, meaning he will almost never need rest."
            };
            eluid.GetCompProperties<CompProperties_CtfCharacter>().SkillLevels[SkillDefOf.Speed] = 2;
            eluid.GetCompProperties<CompProperties_CtfCharacter>().SkillLevels[SkillDefOf.Stamina] = 3;

            EntityDef veronica = new EntityDef(HumanBase)
            {
                DefName = "Human4",
                Label = "Scout",
                Description = "Extremely good vision, making her a great scout."
            };
            veronica.GetCompProperties<CompProperties_CtfCharacter>().SkillLevels[SkillDefOf.Vision] = 3;

            EntityDef katie = new EntityDef(HumanBase)
            {
                DefName = "Human5",
                Label = "Swimmer",
                Description = "Very fast swimmer."
            };
            katie.GetCompProperties<CompProperties_CtfCharacter>().SkillLevels[SkillDefOf.Swimming] = 3;

            EntityDef yaroslava = new EntityDef(HumanBase)
            {
                DefName = "Human6",
                Label = "Jumper",
                Description = "Very skilled at jumping over high obstacles and onto high platforms. She can also absorb higher drops."
            };
            yaroslava.GetCompProperties<CompProperties_CtfCharacter>().SkillLevels[SkillDefOf.Vaulting] = 3;

            EntityDef blotto = new EntityDef(DogBase)
            {
                DefName = "Dog1",
                Label = "Chevap",
                Description = "Bigger dog that can run fast, but low vision and needs to rest for longer periods of time.",
            };

            EntityDef pierette = new EntityDef(DogBase)
            {
                DefName = "Dog2",
                Label = "Cici",
                Description = "Smaller dog that can run fast and fit through low gaps, but can't hop as high."
            };

            return new List<EntityDef>()
            {
                alberto,
                usain,
                eluid,
                veronica,
                katie,
                yaroslava,
                blotto,
                pierette
            };
        }

        public static List<EntityDef> GetObjectDefs()
        {
            return new List<EntityDef>() {
                new EntityDef()
                {
                    DefName = "Flag",
                    Label = "flag",
                    Description = "The flag to protect or capture.",
                    UiSprite = HelperFunctions.GetAssetPreviewSprite(EntityModelPath + "flag/flag_fbx"),
                    EntityClass = typeof(Entity),
                    Dimensions = new Vector3Int(1, 2, 1),
                    Impassable = false,
                    BlocksVision = false,
                    WaterBehaviour = WaterBehaviour.AboveWater,
                    RenderProperties = new EntityRenderProperties()
                    {
                        RenderType = EntityRenderType.StandaloneModel,
                        Model = Resources.Load<GameObject>(EntityModelPath + "flag/flag_fbx"),
                        PlayerColorMaterialIndex = 1,
                    },
                },
            };
        }
    }

    [DefOf]
    public static partial class EntityDefOf
    {
        public static EntityDef Flag;
        public static EntityDef ProcHedge;

        public static EntityDef Human1;
        public static EntityDef Human2;
        public static EntityDef Human3;
        public static EntityDef Human4;
        public static EntityDef Human5;
        public static EntityDef Human6;
        public static EntityDef Dog1;
        public static EntityDef Dog2;
    }
}
