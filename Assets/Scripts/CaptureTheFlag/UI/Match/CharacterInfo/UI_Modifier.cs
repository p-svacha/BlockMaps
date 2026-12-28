using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockmapFramework;

namespace CaptureTheFlag.UI
{
    /// <summary>
    /// UI element that shows an active modifier of a character, with its details as a tooltip.
    /// </summary>
    public class UI_Modifier : MonoBehaviour
    {
        [Header("Elements")]
        public Image Frame;
        public Image Icon;
        public TextMeshProUGUI TurnsText;
        public TooltipTarget Tooltip;

        public void Init(Modifier modifier)
        {
            Frame.color = UiColors.GetSentimentColor(modifier.Def.Sentiment);
            Icon.sprite = modifier.Def.UiSprite;
            TurnsText.text = modifier.HasLimit ? modifier.TurnsLeft.ToString() : "";

            Tooltip.Title = modifier.Def.LabelCap;
            Tooltip.Text = GetTooltipText(modifier);
        }

        private string GetTooltipText(Modifier modifier)
        {
            // Description (can be empty) and skill changes
            List<string> lines = new List<string>();
            if (modifier.Def.Description != "") lines.Add(modifier.Def.Description);
            foreach (KeyValuePair<SkillDef, int> change in modifier.Def.SkillChanges) lines.Add($"{UiColors.Highlight(change.Value.ToString("+0;-0"))} {change.Key.LabelCap}");
            string text = string.Join("\n", lines);

            // Duration
            if (modifier.HasLimit) text += $"\n\n{UiColors.Highlight(modifier.TurnsLeft.ToString())} {(modifier.TurnsLeft == 1 ? "turn" : "turns")} left";

            return text;
        }
    }
}
