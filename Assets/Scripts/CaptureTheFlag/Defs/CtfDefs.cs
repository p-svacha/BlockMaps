using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Loads all defs of Capture The Flag. Also used by the editor, so that it always knows the same ones as the game.
    /// </summary>
    public static class CtfDefs
    {
        /// <summary>
        /// Adds all Capture The Flag defs to their databases. The global defs need to be added first.
        /// <br/>The order matters, because some defs use others.
        /// </summary>
        public static void AddAllDefs()
        {
            DefDatabase<SkillDef>.AddDefs(SkillDefs.GetDefs());
            DefDatabase<ModifierDef>.AddDefs(ModifierDefs.GetDefs());
            DefDatabase<AbilityDef>.AddDefs(AbilityDefs.GetDefs());
            DefDatabase<NotificationDef>.AddDefs(NotificationDefs.GetDefs());
            DefDatabase<CharacterTypeDef>.AddDefs(CharacterTypeDefs.GetDefs());
            DefDatabase<EntityDef>.AddDefs(EntityDefs.GetCharacterDefs());
            DefDatabase<ItemCategoryDef>.AddDefs(ItemCategoryDefs.GetDefs());
            DefDatabase<ItemRarityDef>.AddDefs(ItemRarityDefs.GetDefs());
            DefDatabase<EntityDef>.AddDefs(PlaceableDefs.GetDefs());
            DefDatabase<EntityDef>.AddDefs(ItemDefs.GetDefs());
            DefDatabase<EntityDef>.AddDefs(PlantDefs.GetDefs());
        }
    }
}
