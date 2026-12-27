using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    public static class ModifierDefs
    {
        public static List<ModifierDef> GetDefs()
        {
            return new List<ModifierDef>()
            {
                new ModifierDef()
                {
                    DefName = "Jailed",
                    Label = "jailed",
                    Description = "Unable to do anything.",
                    UiSprite = ResourceManager.LoadSprite("CaptureTheFlag/ActionIcons/Jail"),
                    IsGood = false,
                    PreventsActing = true,
                },
            };
        }
    }
}
