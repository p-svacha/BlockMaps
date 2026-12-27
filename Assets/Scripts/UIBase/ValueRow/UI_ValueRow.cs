using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace BlockmapFramework
{
    /// <summary>
    /// UI element that shows the label and value of an EntityInfoEntry, with its details as a tooltip.
    /// </summary>
    public class UI_ValueRow : MonoBehaviour
    {
        [Header("Elements")]
        public TextMeshProUGUI LabelText;
        public TextMeshProUGUI ValueText;

        public void Init(EntityInfoEntry entry)
        {
            LabelText.text = entry.Label;
            ValueText.text = entry.Value;

            TooltipTarget tooltip = GetComponent<TooltipTarget>();
            tooltip.Title = entry.Label;
            tooltip.Text = entry.Details;
        }
    }
}
