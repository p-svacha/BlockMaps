using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TheThoriumChallenge
{
    public static class SpeciesDefs
    {
        public static List<EntityDef> GetDefs()
        {
            // Base defs

            EntityDef BaseCreature = new EntityDef()
            {
                EntityClass = typeof(Creature),
                Impassable = false,
                BlocksVision = false,
                VisionColliderType = VisionColliderType.NodeBased,
                ExploredBehaviour = ExploredBehaviour.KeepLastSeen,
                RenderProperties = new EntityRenderProperties()
                {
                    RenderType = EntityRenderType.StandaloneModel,
                    PositionType = PositionType.CenterPoint,
                }
            };

            // Final defs

            return new List<EntityDef>()
            {
                new EntityDef(BaseCreature)
                {
                    DefName = "Squishgrub",
                    Label = "squishgrub",
                    Description = "A small, squishy larva with sharp mandibles.",
                    Dimensions = new Vector3Int(1, 1, 1),
                    VisionRange = 5f,
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_Movement(),
                        new CompProperties_Creature()
                        {
                            HPPerLevel = 3.3f,
                            MovementSpeed = 0.5f,
                            BiteStrengthPerLevel = 0.8f,
                            XpPerLevel = 10,

                            Classes = new List<CreatureClassDef>()
                            {
                                CreatureClassDefOf.Squishy,
                                CreatureClassDefOf.Insect
                            },

                            InternalizedAbilities = new List<AbilityDef>()
                            {
                                AbilityDefOf.Move,
                                AbilityDefOf.Bite,
                            }
                        }
                    }
                },

                new EntityDef(BaseCreature)
                {
                    DefName = "Snapper",
                    Label = "snapper",
                    Description = "A small, heavily armored reptilian with a powerful bite and slow movement. Prefers to clamp onto prey and hold on.",
                    Dimensions = new Vector3Int(1, 1, 1),
                    VisionRange = 6f,
                    Components = new List<CompProperties>()
                    {
                        new CompProperties_Movement(),
                        new CompProperties_Creature()
                        {
                            HPPerLevel = 4f,
                            MovementSpeed = 0.5f,
                            BiteStrengthPerLevel = 1f,
                            XpPerLevel = 10,

                            Classes = new List<CreatureClassDef>()
                            {
                                CreatureClassDefOf.Armored
                            },

                            InternalizedAbilities = new List<AbilityDef>()
                            {
                                AbilityDefOf.Move,
                                AbilityDefOf.Bite,
                            }
                        }
                    }
                }
            };
        }
    }

    [DefOf]
    public class SpeciesDefOf
    {
        public static EntityDef Squishgrub;
        public static EntityDef Snapper;
    }
}
