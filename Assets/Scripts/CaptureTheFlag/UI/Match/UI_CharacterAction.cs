using CaptureTheFlag.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

namespace CaptureTheFlag
{
    /// <summary>
    /// The button of an ability. It is greyed out if the ability is not available, with the reason in the tooltip.
    /// <br/>If the ability can be used on several targets and looks the same for them, they share a button that opens a menu to choose one.
    /// </summary>
    public class UI_CharacterAction : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private List<Action_UseAbility> Actions;
        private bool IsShared => Actions.Count > 1;
        private Image Background;
        private Color AvailableColor;

        [Header("Elements")]
        public Button Button;
        public TextMeshProUGUI TitleText;
        public Image Icon;
        public TextMeshProUGUI CostText;
        public GameObject CooldownTab;
        public TextMeshProUGUI CooldownText;

        public void Init(List<Action_UseAbility> actions)
        {
            Actions = actions;
            Button.onClick.AddListener(OnClick);

            // Unavailable buttons get a grey background instead of being transparent
            Background = Icon.transform.parent.GetComponent<Image>();
            AvailableColor = Background.color;
            ColorBlock buttonColors = Button.colors;
            buttonColors.disabledColor = Color.white;
            Button.colors = buttonColors;

            string label = GetSharedText(Actions.Select(a => a.Label), Actions[0].Def.LabelCap);
            TitleText.text = label;
            Icon.sprite = Actions[0].Icon;

            GetComponent<TooltipTarget>().Type = Tooltip.TooltipType.TitleAndText;
            GetComponent<TooltipTarget>().Title = label;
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
            // Cost, which can depend on the hovered node
            float minCost = Actions.Min(a => a.Cost);
            CostText.text = $"Cost: {minCost.ToString("0.#")}{(Actions.Any(a => a.Cost != minCost) ? "+" : "")}";

            // Cooldown, which is the same for all actions because they belong to the same ability
            int cooldown = Actions[0].Character.GetCooldown(Actions[0].Def);
            CooldownTab.SetActive(cooldown > 0);
            CooldownText.text = cooldown.ToString();

            List<string> unavailableReasons = Actions.Select(a => a.GetUnavailableReasonForPlayer()).ToList();
            bool isAvailable = unavailableReasons.Contains(null);

            Button.interactable = isAvailable;
            Background.color = isAvailable ? AvailableColor : UiColors.NOT_INTERACTABLE;
            if (Actions.Contains(Actions[0].Match.TargetingAction)) Background.color = UiColors.NEUTRAL; // Same as the nodes to choose from

            string description = GetSharedText(Actions.Select(a => a.Description), Actions[0].Def.Description);
            if (Actions[0].Def.CooldownTurns > 0) description += $"\n\nCooldown: {UiColors.Highlight(Actions[0].Def.CooldownTurns.ToString())} turns";
            GetComponent<TooltipTarget>().Text = description + (isAvailable ? "" : $"\n\n<color=red>{string.Join("\n", unavailableReasons.Distinct())}</color>");
        }

        /// <summary>
        /// Returns the text of the actions if it is the same for all of them (like for two doors), else the general one of the ability.
        /// </summary>
        private string GetSharedText(IEnumerable<string> texts, string generalText) => texts.Distinct().Count() == 1 ? texts.First() : generalText;

        private void OnClick()
        {
            if (!Actions.Any(a => a.CanPlayerStartNow())) return;

            GetComponent<TooltipTarget>().HideTooltip();

            if (IsShared) AbilityMenu.Show(Actions);
            else AbilityMenu.Click(Actions[0]);
        }

        public void OnPointerEnter(PointerEventData eventData) => SetHovered(true);
        public void OnPointerExit(PointerEventData eventData) => SetHovered(false);
        private void OnDisable() => SetHovered(false); // The button can also disappear while hovering it

        private void SetHovered(bool isHovered)
        {
            if (Actions == null) return; // The button in the scene is only a placeholder
            if (IsShared) return; // Only shown for the options in the menu, because it is not clear yet which one it will be

            AbilityMenu.SetHovered(Actions[0], isHovered);
        }
    }
}
