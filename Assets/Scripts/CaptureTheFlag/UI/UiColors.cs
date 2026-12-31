using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// The colors used in the UI of Capture The Flag. Blue is for everything important or interactable, like titles and buttons. White is for standard text, grey for everything that is not interactable. Yellow is the signal for whose turn it is.
    /// </summary>
    public static class UiColors
    {
        public static readonly Color IMPORTANT = new Color(0.702f, 0.718f, 0.98f);
        public static readonly Color STANDARD = new Color(0.9f, 0.9f, 0.92f);
        public static readonly Color NOT_INTERACTABLE = new Color(0.45f, 0.45f, 0.48f);

        public static readonly Color DETAIL = new Color(0.66f, 0.67f, 0.7f); // For additional information next to something more important

        public static readonly Color SIGNAL = new Color(1f, 0.85f, 0.15f); // For characters that can act right now

        public static readonly Color GOOD = new Color(0.45f, 0.75f, 0.4f);
        public static readonly Color NEUTRAL = new Color(0.9f, 0.75f, 0.35f);
        public static readonly Color BAD = new Color(0.8f, 0.3f, 0.3f);

        private const float PLAYER_COLOR_BRIGHTENING = 0.45f; // Pure player colors are hard to read on dark backgrounds

        public static readonly Color TARGET_HIGHLIGHT = new Color(IMPORTANT.r, IMPORTANT.g, IMPORTANT.b, 0.6f); // For entities in the world

        public static Color GetSentimentColor(Sentiment sentiment)
        {
            return sentiment switch
            {
                Sentiment.Good => GOOD,
                Sentiment.Neutral => NEUTRAL,
                Sentiment.Bad => BAD,
                _ => throw new System.Exception($"Sentiment {sentiment} has no color.")
            };
        }

        /// <summary>
        /// Returns a brighter version of the color of the player, for everything thin like text and lines.
        /// </summary>
        public static Color GetPlayerColor(Actor actor) => Color.Lerp(actor.Color, Color.white, PLAYER_COLOR_BRIGHTENING);

        /// <summary>
        /// Returns the text with tags so that it is displayed in the color for important things.
        /// </summary>
        public static string Highlight(string text) => SetColor(text, IMPORTANT);

        /// <summary>
        /// Returns the text with tags so that it is displayed smaller and less prominent than the text next to it.
        /// </summary>
        public static string Detail(string text) => $"<size=85%>{SetColor(text, DETAIL)}</size>";

        /// <summary>
        /// Returns the name of the character with tags so that it is displayed in the color of their player.
        /// </summary>
        public static string GetColoredName(CtfCharacter character) => SetColor(character.LabelCap, GetPlayerColor(character.Actor));

        /// <summary>
        /// Returns the text with tags so that it is displayed in the given color.
        /// </summary>
        public static string SetColor(string text, Color color) => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";
    }
}
