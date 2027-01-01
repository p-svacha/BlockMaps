using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    public static class AbilityDefs
    {
        private const string IconPath = "CaptureTheFlag/ActionIcons/";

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
                    Group = AbilityGroup.World,
                },

                new AbilityDef()
                {
                    DefName = "UseLadder",
                    Label = "use ladder",
                    Description = "Climb to the other end of the ladder.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "Ladder"),
                    AbilityClass = typeof(Ability_UseLadder),
                    Group = AbilityGroup.World,
                },

                new AbilityDef()
                {
                    DefName = "PickGrownItem",
                    Label = "pick",
                    Description = "Take it from the plant and carry it.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "PickGrownItem"),
                    AbilityClass = typeof(Ability_PickGrownItem),
                    Cost = 2f,
                    Group = AbilityGroup.World,
                    RequiredInteraction = InteractionCategory.Basic,
                },

                new AbilityDef()
                {
                    DefName = "ConsumeGrownItem",
                    Label = "consume",
                    Description = "Consume it directly from the plant.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "ConsumeGrownItem"),
                    AbilityClass = typeof(Ability_ConsumeGrownItem),
                    Cost = 2f,
                    Group = AbilityGroup.World,
                    RequiredInteraction = InteractionCategory.Basic,
                },

                new AbilityDef()
                {
                    DefName = "PickUpItem",
                    Label = "pick up item",
                    Description = "Pick up the item on this tile.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "PickUp"),
                    AbilityClass = typeof(Ability_PickUpItem),
                    Group = AbilityGroup.Item,
                    RequiredInteraction = InteractionCategory.Basic,
                },

                new AbilityDef()
                {
                    DefName = "SwapItem",
                    Label = "swap item",
                    Description = "Drop your item and pick up the one on this tile.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "Swap"),
                    AbilityClass = typeof(Ability_SwapItem),
                    Group = AbilityGroup.Item,
                    RequiredInteraction = InteractionCategory.Basic,
                },

                // Order of the options when clicking on a held item
                new AbilityDef()
                {
                    DefName = "UseItem",
                    Label = "use item",
                    Description = "Get the effect of the item.\n\nIt is gone afterwards.",
                    AbilityClass = typeof(Ability_UseItem),
                    Group = AbilityGroup.Item,
                },

                new AbilityDef()
                {
                    DefName = "ThrowItem",
                    Label = "throw item",
                    Description = "Throw the carried item onto a visible tile.\n\nCosts more the farther and higher it is.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "Throw"),
                    AbilityClass = typeof(Ability_ThrowItem),
                    Group = AbilityGroup.Item,
                    RequiredInteraction = InteractionCategory.Basic,
                },

                new AbilityDef()
                {
                    DefName = "DropItem",
                    Label = "drop item",
                    Description = "Put the item on this tile.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "Drop"),
                    AbilityClass = typeof(Ability_DropItem),
                    Group = AbilityGroup.Item,
                    RequiredInteraction = InteractionCategory.Basic,
                },

                new AbilityDef()
                {
                    DefName = "PlaceFlag",
                    Label = "place flag",
                    Description = "Put your Flag on this tile, with a new flag zone around it.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "PlaceFlag"),
                    AbilityClass = typeof(Ability_PlaceFlag),
                    Group = AbilityGroup.Item,
                    RequiredInteraction = InteractionCategory.Basic,
                },

                new AbilityDef()
                {
                    DefName = "Scavenge",
                    Label = "scavenge",
                    Description = "Find a random item to carry.\n\nOnly in enemy territory.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "Scavenge"),
                    AbilityClass = typeof(Ability_Scavenge),
                    Cost = 6f,
                    Group = AbilityGroup.Special,
                    CooldownTurns = 5,
                },

                new AbilityDef()
                {
                    DefName = "Rest",
                    Label = "rest",
                    Description = "Do nothing for the whole turn to regain double energy.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "Rest"),
                    AbilityClass = typeof(Ability_Rest),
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
        public static AbilityDef PickGrownItem;
        public static AbilityDef ConsumeGrownItem;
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
