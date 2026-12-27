using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockmapFramework;

namespace BlockmapFramework.UI
{
    public class UI_SkillRow : MonoBehaviour
    {
        [Header("Elements")]
        public TextMeshProUGUI LabelText;
        public GameObject ValueContainer;
        public GameObject ValueBar;
        public TextMeshProUGUI ValueText;

        /// <summary>
        /// Shows a value with its details as a tooltip. The bar behind the value is filled according to the given ratio (0-1).
        /// </summary>
        public void Init(EntityInfoEntry entry, float barRatio = 0f)
        {
            LabelText.text = entry.Label;
            ValueText.text = entry.Value;
            SetBarRatio(barRatio);

            TooltipTarget tooltip = GetComponent<TooltipTarget>();
            tooltip.Title = entry.Label;
            tooltip.Text = entry.Details;
        }

        /// <summary>
        /// Shows this row as a title for the rows below it.
        /// </summary>
        public void InitAsTitle(string title)
        {
            LabelText.text = $"<b>{title}</b>";
            ValueContainer.SetActive(false);
            Destroy(GetComponent<TooltipTarget>());
        }

        private void SetBarRatio(float ratio)
        {
            ValueBar.GetComponent<RectTransform>().anchorMax = new Vector2(ratio, 1f);
        }
    }
}
