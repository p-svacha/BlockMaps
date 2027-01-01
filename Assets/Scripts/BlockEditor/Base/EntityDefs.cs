using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static BlockmapFramework.GlobalEntityDefs;

namespace WorldEditor
{
    public static class EntityDefs
    {
        public static List<EntityDef> Defs = new List<EntityDef>()
        {
            new EntityDef()
            {
                DefName = "EditorDynamicCharacter",
                Label = "Dynamic Character",
                Description = "A character whose moving attributes can be set dynamically in the editor",
                UiSprite = HelperFunctions.TextureToSprite("Editor/Icons/DynamicCharacter"),
                EntityClass = typeof(EditorMovingEntity),
                VariableHeight = true,
                Impassable = false,
                ExploredBehaviour = ExploredBehaviour.KeepLastSeen,
                RenderProperties = new EntityRenderProperties()
                {
                    RenderType = EntityRenderType.StandaloneModel,
                    Model = Resources.Load<GameObject>(EntityModelPath + "character/character_fbx"),
                    PositionType = PositionType.CenterPoint,
                },
                Components = new List<CompProperties>()
                {
                    new CompProperties_Movement() { },
                },
            }
        };
    }

    [DefOf]
    public static class EntityDefOf
    {
        public static EntityDef EditorDynamicCharacter;
    }
}
