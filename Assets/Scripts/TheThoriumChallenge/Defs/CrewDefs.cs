using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static BlockmapFramework.GlobalEntityDefs;

namespace TheThoriumChallenge
{
    public static class CrewDefs
    {
        public static List<EntityDef> GetDefs()
        {
            EntityDef CrewMemberBase = new EntityDef()
            {
                EntityClass = typeof(Creature),
                UiSprite = Resources.Load<Sprite>("CaptureTheFlag/Characters/human_avatar"),
                Dimensions = new Vector3Int(1, 3, 1),
                Impassable = false,
                BlocksVision = false,
                WaterBehaviour = WaterBehaviour.HalfBelowWaterSurface,
                ExploredBehaviour = ExploredBehaviour.KeepLastSeen,
                RenderProperties = new EntityRenderProperties()
                {
                    RenderType = EntityRenderType.StandaloneModel,
                    Model = Resources.Load<GameObject>(EntityModelPath + "human/human_fbx"),
                    PlayerColorMaterialIndex = 0,
                    PositionType = PositionType.CenterPoint,
                },
                Components = new List<CompProperties>()
                {
                    new CompProperties_Movement()
                }
            };

            return new List<EntityDef>()
            {
                new EntityDef(CrewMemberBase)
                {
                    DefName = "CrewMember",
                    Label = "crew member"
                },
            };
            
        }
    }
}
