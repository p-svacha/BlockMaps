using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    public static class AbilityDefs
    {
        private const string IconPath = "CaptureTheFlag/ActionIcons/";
        private const int SCAVENGE_COOLDOWN = 5;

        public static List<AbilityDef> GetDefs()
        {
            return new List<AbilityDef>()
            {
                new AbilityDef()
                {
                    DefName = "Interact",
                    Label = "interact",
                    Description = "Use something nearby, like a door.",
                    AbilityClass = typeof(Ability_Interact),
                },

                new AbilityDef()
                {
                    DefName = "UseLadder",
                    Label = "use ladder",
                    Description = "Climb to the other end of the ladder.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "Ladder"),
                    AbilityClass = typeof(Ability_UseLadder),
                },

                new AbilityDef()
                {
                    DefName = "PickUpItem",
                    Label = "pick up item",
                    Description = "Pick up the item on this tile.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "PickUp"),
                    AbilityClass = typeof(Ability_PickUpItem),
                    RequiredInteraction = InteractionCategory.Basic,
                },

                new AbilityDef()
                {
                    DefName = "SwapItem",
                    Label = "swap item",
                    Description = "Drop your item and pick up the one on this tile.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "Swap"),
                    AbilityClass = typeof(Ability_SwapItem),
                    RequiredInteraction = InteractionCategory.Basic,
                },

                new AbilityDef()
                {
                    DefName = "DropItem",
                    Label = "drop item",
                    Description = "Put the item on this tile.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "Drop"),
                    AbilityClass = typeof(Ability_DropItem),
                    RequiredInteraction = InteractionCategory.Basic,
                },

                new AbilityDef()
                {
                    DefName = "ThrowItem",
                    Label = "throw item",
                    Description = "Throw the carried item onto a visible tile.\n\nCosts more the farther and higher it is.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "Throw"),
                    AbilityClass = typeof(Ability_ThrowItem),
                    RequiredInteraction = InteractionCategory.Basic,
                },

                new AbilityDef()
                {
                    DefName = "PlaceFlag",
                    Label = "place flag",
                    Description = "Put your Flag on this tile, with a new flag zone around it.",
                    UiSprite = HelperFunctions.TextureToSprite("CaptureTheFlag/Icons/Flag"),
                    AbilityClass = typeof(Ability_PlaceFlag),
                    RequiredInteraction = InteractionCategory.Basic,
                },

                new AbilityDef()
                {
                    DefName = "UseItem",
                    Label = "use item",
                    Description = "Get the effect of the item.\n\nIt is gone afterwards.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "Consume"),
                    AbilityClass = typeof(Ability_UseItem),
                },

                new AbilityDef()
                {
                    DefName = "Scavenge",
                    Label = "scavenge",
                    Description = $"Find a random item to carry.\n\nOnly in enemy territory, every {SCAVENGE_COOLDOWN} turns.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "Scavenge"),
                    AbilityClass = typeof(Ability_Scavenge),
                    Cost = 6f,
                    IsSpecial = true,
                    CooldownModifier = ModifierDefOf.Scavenged,
                    CooldownTurns = SCAVENGE_COOLDOWN,
                },

                new AbilityDef()
                {
                    DefName = "Rest",
                    Label = "rest",
                    Description = "Do nothing for the whole turn to regain double energy.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "Rest"),
                    AbilityClass = typeof(Ability_Rest),
                    Cost = 10f,
                },

                new AbilityDef()
                {
                    DefName = "Respawn",
                    Label = "respawn",
                    Description = "Choose a tile at the edge of the map.\n\nCan't act this turn.",
                    UiSprite = HelperFunctions.TextureToSprite("CaptureTheFlag/Icons/Unlocked"),
                    AbilityClass = typeof(Ability_Respawn),
                    IsForOutsideWorld = true,
                },

                // Always last, new abilities go above
                new AbilityDef()
                {
                    DefName = "GoToJail",
                    Label = "go to jail",
                    Description = $"Give up and go to jail for {CtfMatch.JAIL_TIME} turns.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "Jail"),
                    AbilityClass = typeof(Ability_GoToJail),
                    NeedsConfirmation = true,
                },
            };
        }
    }

    [DefOf]
    public static class AbilityDefOf
    {
        public static AbilityDef GoToJail;
        public static AbilityDef Interact;
        public static AbilityDef UseLadder;
        public static AbilityDef PickUpItem;
        public static AbilityDef SwapItem;
        public static AbilityDef DropItem;
        public static AbilityDef ThrowItem;
        public static AbilityDef PlaceFlag;
        public static AbilityDef UseItem;
        public static AbilityDef Scavenge;
        public static AbilityDef Rest;
        public static AbilityDef Respawn;
    }
}
