using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
            // Description (can be empty) and changes
            List<string> lines = new List<string>();
            if (modifier.Def.Description != "") lines.Add(modifier.Def.Description);
            Dictionary<SkillDef, int> skillChanges = modifier.Def.SkillChanges;
            bool changesAllTheSame = skillChanges.Count == DefDatabase<SkillDef>.AllDefs.Count && skillChanges.Values.Distinct().Count() == 1;
            if (changesAllTheSame) lines.Add($"{UiColors.Highlight(skillChanges.Values.First().ToString("+0;-0"))} to all skills");
            else foreach (KeyValuePair<SkillDef, int> change in skillChanges) lines.Add($"{UiColors.Highlight(change.Value.ToString("+0;-0"))} {change.Key.LabelCap}");
            if (modifier.Def.ActionPointsPerTurnChange != 0f) lines.Add($"{UiColors.Highlight(modifier.Def.ActionPointsPerTurnChange.ToString("+0.#;-0.#"))} Action Points per turn");
            string text = string.Join("\n", lines);

            // Duration
            if (modifier.HasLimit) text += $"\n\n{UiColors.Highlight(modifier.TurnsLeft.ToString())} {(modifier.TurnsLeft == 1 ? "turn" : "turns")} left";

            return text;
        }
    }
}
