using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockmapFramework;

namespace CaptureTheFlag.UI
{
    /// <summary>
    /// UI element that shows the level of a skill as stars, with its details as a tooltip.
    /// </summary>
    public class UI_SkillRow : MonoBehaviour
    {
        [Header("Colors")]
        public Color FilledStarColor;
        public Color EmptyStarColor;
        public Color AddedStarColor;
        public Color RemovedStarColor;

        [Header("Elements")]
        public TextMeshProUGUI LabelText;
        public List<Image> Stars;
        public TooltipTarget Tooltip;

        public void Init(CtfCharacter character, SkillDef skill)
        {
            LabelText.text = skill.LabelCap;

            int level = character.GetSkillLevel(skill);
            int baseLevel = character.GetBaseSkillLevel(skill);
            for (int i = 0; i < Stars.Count; i++)
            {
                if (i < level) Stars[i].color = i < baseLevel ? FilledStarColor : AddedStarColor;
                else Stars[i].color = i < baseLevel ? RemovedStarColor : EmptyStarColor;
            }

            Tooltip.Title = skill.LabelCap;
            Tooltip.Text = character.GetSkillDetailsText(skill);
        }
    }
}
