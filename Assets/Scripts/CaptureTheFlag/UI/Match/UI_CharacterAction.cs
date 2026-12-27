using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

namespace CaptureTheFlag
{
    /// <summary>
    /// The button of an ability. It is greyed out if the ability is not available, with the reason in the tooltip.
    /// </summary>
    public class UI_CharacterAction : MonoBehaviour, IPointerEnterHandler
    {
        private Action_UseAbility Action;
        private Image Background;
        private Color AvailableColor;

        [Header("Elements")]
        public Button Button;
        public TextMeshProUGUI TitleText;
        public Image Icon;
        public TextMeshProUGUI CostText;

        public void Init(Action_UseAbility action)
        {
            Action = action;
            Button.onClick.AddListener(OnClick);

            // Unavailable buttons get a grey background instead of being transparent
            Background = Icon.transform.parent.GetComponent<Image>();
            AvailableColor = Background.color;
            ColorBlock buttonColors = Button.colors;
            buttonColors.disabledColor = Color.white;
            Button.colors = buttonColors;

            TitleText.text = action.Label;
            Icon.sprite = action.Def.UiSprite;
            CostText.text = $"Cost: {action.Cost.ToString("0.#")}";

            GetComponent<TooltipTarget>().Type = Tooltip.TooltipType.TitleAndText;
            GetComponent<TooltipTarget>().Title = action.Label;
            Refresh();
        }

        private void Update()
        {
            Refresh();
        }

        /// <summary>
        /// Updates everything that depends on if the ability is available.
        /// </summary>
        private void Refresh()
        {
            string unavailableReason = Action.GetUnavailableReason();
            bool isAvailable = unavailableReason == null;

            Button.interactable = isAvailable;
            Background.color = isAvailable ? AvailableColor : UiColors.NOT_INTERACTABLE;

            GetComponent<TooltipTarget>().Text = Action.Def.Description + (isAvailable ? "" : $"\n\n<color=red>{unavailableReason}</color>");
        }

        private void OnClick()
        {
            if (!Action.CanPerformNow()) return;

            GetComponent<TooltipTarget>().HideTooltip();
            Action.Match.PerformPlayerAction(Action);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            Action.Match.HoveredAction = Action;
        }
    }
}
