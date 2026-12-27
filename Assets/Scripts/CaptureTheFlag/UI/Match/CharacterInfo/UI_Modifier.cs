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
        [Header("Colors")]
        public Color GoodColor;
        public Color BadColor;

        [Header("Elements")]
        public Image Frame;
        public Image Icon;
        public TextMeshProUGUI TurnsText;
        public TooltipTarget Tooltip;

        public void Init(Modifier modifier)
        {
            Frame.color = modifier.Def.IsGood ? GoodColor : BadColor;
            Icon.sprite = modifier.Def.UiSprite;
            TurnsText.text = modifier.HasLimit ? modifier.TurnsLeft.ToString() : "";

            Tooltip.Title = modifier.Def.LabelCap;
            Tooltip.Text = GetTooltipText(modifier);
        }

        private string GetTooltipText(Modifier modifier)
        {
            string text = modifier.Def.Description;

            // Skill changes
            if (modifier.Def.SkillChanges.Count > 0) text += "\n";
            foreach (KeyValuePair<SkillDef, int> change in modifier.Def.SkillChanges) text += $"\n{UiColors.Highlight(change.Value.ToString("+0;-0"))} {change.Key.LabelCap}";

            // Duration
            if (modifier.HasLimit) text += $"\n\n{UiColors.Highlight(modifier.TurnsLeft.ToString())} {(modifier.TurnsLeft == 1 ? "turn" : "turns")} left";

            return text;
        }
    }
}
