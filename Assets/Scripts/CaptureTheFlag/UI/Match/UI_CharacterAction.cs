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
    public class UI_CharacterAction : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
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
            Icon.sprite = action.Icon;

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
            CostText.text = $"Cost: {Action.Cost.ToString("0.#")}"; // Can depend on the hovered node

            string unavailableReason = Action.GetUnavailableReason();
            bool isAvailable = unavailableReason == null;

            Button.interactable = isAvailable;
            Background.color = isAvailable ? AvailableColor : UiColors.NOT_INTERACTABLE;
            if (Action.Match.TargetingAction == Action) Background.color = UiColors.NEUTRAL; // Same as the nodes to choose from

            GetComponent<TooltipTarget>().Text = Action.Description + (isAvailable ? "" : $"\n\n<color=red>{unavailableReason}</color>");
        }

        private void OnClick()
        {
            if (!Action.CanPerformNow()) return;

            GetComponent<TooltipTarget>().HideTooltip();

            if (Action.Def.NeedsConfirmation) AskForConfirmation();
            else UseAbility();
        }

        private void AskForConfirmation()
        {
            ContextMenu.Instance.Show(new List<ContextMenuOption>()
            {
                new ContextMenuOption($"Yes, {Action.Def.Label}", UseAbility),
                new ContextMenuOption("Cancel", () => { }),
            });
        }

        private void UseAbility()
        {
            if (Action.CanPerformNow()) Action.Match.UseAbility(Action);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            Action.Match.HoveredAction = Action;
            ShowTargetHighlight(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ShowTargetHighlight(false);
        }

        private void OnDisable()
        {
            ShowTargetHighlight(false); // The button can also disappear while hovering it
        }

        /// <summary>
        /// Highlights what this ability would be used on in the world, so that it is clear which one it is.
        /// </summary>
        private void ShowTargetHighlight(bool show)
        {
            if (Action == null) return; // The button in the scene is only a placeholder
            if (Action.Target == null || (show && !Action.Target.IsInWorld)) return; // Held items are not in the world

            Action.Target.ShowHighlight(show ? UiColors.TARGET_HIGHLIGHT : null);
        }
    }
}
