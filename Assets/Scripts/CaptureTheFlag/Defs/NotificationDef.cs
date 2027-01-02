using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Defines a kind of notification that tells the player that something happened.
    /// <br/>The UiSprite must be white with a transparent background, because it gets the color of the sentiment.
    /// </summary>
    public class NotificationDef : Def
    {
        /// <summary>
        /// If this is something good or bad for the player.
        /// </summary>
        public Sentiment Sentiment { get; init; } = Sentiment.Neutral;

        /// <summary>
        /// The text that is shown to the player, with {0}, {1}, ... for everything that is different each time.
        /// </summary>
        public string Text { get; init; } = "";

        /// <summary>
        /// A new notification removes an older one with the same group and about the same entity from the list. Null if it never replaces any.
        /// </summary>
        public string ReplaceGroup { get; init; } = null;

        /// <summary>
        /// If hovering the notification shows an arrow to where it leads.
        /// </summary>
        public bool ShowsArrow { get; init; } = true;

        /// <summary>
        /// The ability that clicking the notification starts to use with the own character it is about, if possible right now. Null if none.
        /// </summary>
        public AbilityDef StartedAbility { get; init; } = null;

        /// <summary>
        /// Returns if a notification about the given entity is no longer relevant, so that it gets removed from the list. Null if it stays until the player removes it.
        /// </summary>
        public System.Func<Entity, bool> IsOutdated { get; init; } = null;

        public override bool Validate()
        {
            if (Text == "") ThrowValidationError("Notifications must have a Text.");

            return base.Validate();
        }
    }

    public static class NotificationDefs
    {
        private const string IconPath = "CaptureTheFlag/Icons/";

        public static List<NotificationDef> GetDefs()
        {
            return new List<NotificationDef>()
            {
                new NotificationDef()
                {
                    DefName = "OpponentSpotted",
                    Label = "opponent spotted",
                    Description = "An opponent became visible.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "Vision"),
                    Text = "Enemy {0} spotted.",
                    ReplaceGroup = "OpponentSpotted",
                },

                new NotificationDef()
                {
                    DefName = "SpottedByOpponent",
                    Label = "spotted by opponent",
                    Description = "A visible opponent sees an own character.",
                    UiSprite = ResourceManager.LoadSprite(IconPath + "DoubleVision"),
                    Text = "Enemy {0} has spotted {1}.",
                    ReplaceGroup = "OpponentSpotted",
                },

                new NotificationDef()
                {
                    DefName = "OpponentInFlagZone",
                    Label = "opponent in flag zone",
                    Description = "A visible opponent entered the own flag zone.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "FlagVision"),
                    Sentiment = Sentiment.Bad,
                    Text = "Enemy {0} entered your flag zone.",
                    ReplaceGroup = "OpponentInFlagZone",
                },

                new NotificationDef()
                {
                    DefName = "OpponentTurnedInvisible",
                    Label = "opponent turned invisible",
                    Description = "A visible opponent became invisible.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "Hidden"),
                    Text = "Enemy {0} turned invisible.",
                },

                new NotificationDef()
                {
                    DefName = "OpponentConsumedItem",
                    Label = "opponent consumed item",
                    Description = "A visible opponent got the effect of an item.",
                    UiSprite = ResourceManager.LoadSprite("CaptureTheFlag/ActionIcons/Consume"),
                    Text = "Enemy {0} {1} {2}.",
                },

                new NotificationDef()
                {
                    DefName = "OpponentFlagFound",
                    Label = "enemy flag found",
                    Description = "The placed flag of the opponent became visible for the first time at this place.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "FlagFound"),
                    Sentiment = Sentiment.Good,
                    Text = "You found the enemy Flag.",
                },

                new NotificationDef()
                {
                    DefName = "FlagTaken",
                    Label = "flag taken",
                    Description = "An opponent picked up the own flag.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "Flag"),
                    Sentiment = Sentiment.Bad,
                    Text = "The enemy took your Flag.",
                    ReplaceGroup = "FlagTaken",
                },

                new NotificationDef()
                {
                    DefName = "OpponentFlagLost",
                    Label = "enemy flag lost",
                    Description = "An own character was tagged while carrying the flag of the opponent.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "FlagLost"),
                    Sentiment = Sentiment.Bad,
                    Text = "You lost the enemy Flag, {0} was tagged by enemy {1}.",
                },

                new NotificationDef()
                {
                    DefName = "FlagRecovered",
                    Label = "flag recovered",
                    Description = "An own character got the own flag back.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "Flag"),
                    Sentiment = Sentiment.Good,
                    Text = "{0} got your Flag back.",
                },

                new NotificationDef()
                {
                    DefName = "FlagPlaced",
                    Label = "flag placed",
                    Description = "The own flag was placed without the player choosing where.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "Flag"),
                    Text = "Your Flag was placed automatically.",
                },

                new NotificationDef()
                {
                    DefName = "OpponentFlagPlaced",
                    Label = "enemy flag placed",
                    Description = "The opponent gave their flag a new place after getting it back.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "Flag"),
                    Text = "The enemy placed their Flag again.",
                },

                new NotificationDef()
                {
                    DefName = "OpponentTagged",
                    Label = "opponent tagged",
                    Description = "An opponent was tagged.",
                    UiSprite = ResourceManager.LoadSprite("CaptureTheFlag/ActionIcons/Jail"),
                    Sentiment = Sentiment.Good,
                    Text = "{0} tagged enemy {1}.",
                },

                new NotificationDef()
                {
                    DefName = "OwnCharacterTagged",
                    Label = "character tagged",
                    Description = "An own character was tagged.",
                    UiSprite = ResourceManager.LoadSprite("CaptureTheFlag/ActionIcons/Jail"),
                    Sentiment = Sentiment.Bad,
                    Text = "{0} was tagged by enemy {1}.",
                },

                new NotificationDef()
                {
                    DefName = "TrapSpotted",
                    Label = "trap spotted",
                    Description = "A trap of the opponent became visible.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "Trap"),
                    Text = "Enemy {0} spotted.",
                },

                new NotificationDef()
                {
                    DefName = "OpponentTrapped",
                    Label = "opponent stepped on trap",
                    Description = "An opponent stepped on an own trap.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "Trap"),
                    Sentiment = Sentiment.Good,
                    Text = "Enemy {0} stepped on your {1}.",
                },

                new NotificationDef()
                {
                    DefName = "OwnCharacterTrapped",
                    Label = "character stepped on trap",
                    Description = "An own character stepped on a trap of the opponent.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "Trap"),
                    Sentiment = Sentiment.Bad,
                    Text = "{0} stepped on an {1}.",
                },

                new NotificationDef()
                {
                    DefName = "PlaceableDestroyed",
                    Label = "placeable destroyed",
                    Description = "An opponent destroyed something the player placed.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "Destroyed"),
                    Sentiment = Sentiment.Bad,
                    Text = "{0} was destroyed.",
                },

                new NotificationDef()
                {
                    DefName = "ObjectDestroyed",
                    Label = "object destroyed",
                    Description = "The player saw how an opponent destroyed something that doesn't belong to the player.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "Destroyed"),
                    Text = "{0} was destroyed.",
                },

                new NotificationDef()
                {
                    DefName = "ObjectFellApart",
                    Label = "object fell apart",
                    Description = "The time of something the player placed or sees has run out.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "Destroyed"),
                    Text = "{0} fell apart.",
                },

                new NotificationDef()
                {
                    DefName = "ReleasedFromJail",
                    Label = "character released from jail",
                    Description = "An own character is no longer in jail.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "Unlocked"),
                    Sentiment = Sentiment.Good,
                    Text = "{0} is out of jail, choose where to respawn.",
                    ShowsArrow = false,
                    StartedAbility = AbilityDefOf.Respawn,
                    IsOutdated = entity => entity.IsInWorld,
                },

                new NotificationDef()
                {
                    DefName = "Desync",
                    Label = "desync",
                    Description = "The games of the players are no longer the same in multiplayer.",
                    UiSprite = HelperFunctions.TextureToSprite(IconPath + "Cross"),
                    Sentiment = Sentiment.Bad,
                    Text = "The games are out of sync.",
                },
            };
        }
    }

    [DefOf]
    public static class NotificationDefOf
    {
        public static NotificationDef OpponentSpotted;
        public static NotificationDef SpottedByOpponent;
        public static NotificationDef OpponentInFlagZone;
        public static NotificationDef OpponentTurnedInvisible;
        public static NotificationDef OpponentConsumedItem;
        public static NotificationDef OpponentFlagFound;
        public static NotificationDef FlagTaken;
        public static NotificationDef OpponentFlagLost;
        public static NotificationDef FlagRecovered;
        public static NotificationDef FlagPlaced;
        public static NotificationDef OpponentFlagPlaced;
        public static NotificationDef OpponentTagged;
        public static NotificationDef OwnCharacterTagged;
        public static NotificationDef TrapSpotted;
        public static NotificationDef OpponentTrapped;
        public static NotificationDef OwnCharacterTrapped;
        public static NotificationDef PlaceableDestroyed;
        public static NotificationDef ObjectDestroyed;
        public static NotificationDef ObjectFellApart;
        public static NotificationDef ReleasedFromJail;
        public static NotificationDef Desync;
    }
}
