using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// The colors used in the UI of Capture The Flag. Blue is for everything important or interactable, like titles and buttons. White is for standard text, grey for everything that is not interactable.
    /// </summary>
    public static class UiColors
    {
        public static readonly Color IMPORTANT = new Color(0.702f, 0.718f, 0.98f);
        public static readonly Color STANDARD = new Color(0.9f, 0.9f, 0.92f);
        public static readonly Color NOT_INTERACTABLE = new Color(0.45f, 0.45f, 0.48f);

        /// <summary>
        /// Returns the text with tags so that it is displayed in the color for important things.
        /// </summary>
        public static string Highlight(string text) => SetColor(text, IMPORTANT);

        /// <summary>
        /// Returns the text with tags so that it is displayed in the given color.
        /// </summary>
        public static string SetColor(string text, Color color) => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";
    }
}
