using BlockmapFramework;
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
        private const float SMALL_ICON_SIZE = 42f; // Icon of the ability when entities are shown next to it
        private const float ENTITY_SIZE = 34f;
        private const float ENTITY_SIZE_SHARED = 28f; // When there are several
        private const float ENTITY_FRAME_WIDTH = 2f;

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
            ShowEntities();

            GetComponent<TooltipTarget>().Type = Tooltip.TooltipType.TitleAndText;
            GetComponent<TooltipTarget>().Title = label;
            Refresh();
        }

        /// <summary>
        /// Shows what the ability is about in the lower right corner, and makes the icon of the ability smaller for that.
        /// </summary>
        private void ShowEntities()
        {
            // Things that look the same are only shown once
            List<Entity> entities = Actions.SelectMany(a => a.ShownEntities).GroupBy(e => (e.UiSprite, e.IsInInventory)).Select(g => g.First()).ToList();
            if (entities.Count == 0) return;

            SetCorner(Icon.rectTransform, new Vector2(0f, 1f), new Vector2(2f, -2f), SMALL_ICON_SIZE);

            float size = entities.Count == 1 ? ENTITY_SIZE : ENTITY_SIZE_SHARED;
            for (int i = 0; i < entities.Count; i++) ShowEntity(entities[i], new Vector2(-1f, 11f + (i * (size + 1f))), size);
        }

        /// <summary>
        /// Held items have the same frame as in the item slots, so that they are easy to tell apart from things in the world.
        /// </summary>
        private void ShowEntity(Entity entity, Vector2 position, float size)
        {
            Transform parent = Icon.transform.parent;
            if (entity is CtfItem item && item.IsInInventory)
            {
                Image frame = CreateImage("frame", parent, item.Rarity.Color);
                SetCorner(frame.rectTransform, new Vector2(1f, 0f), position, size);
                Image background = CreateImage("background", frame.transform, GetComponent<Image>().color);
                Stretch(background.rectTransform, ENTITY_FRAME_WIDTH);
                parent = background.transform;
            }

            Image image = CreateImage("entity", parent, Color.white);
            image.sprite = entity.UiSprite;
            if (parent == Icon.transform.parent) SetCorner(image.rectTransform, new Vector2(1f, 0f), position, size);
            else Stretch(image.rectTransform, 1f);
        }

        private Image CreateImage(string name, Transform parent, Color color)
        {
            Image image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, worldPositionStays: false);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void SetCorner(RectTransform rect, Vector2 corner, Vector2 position, float size)
        {
            rect.anchorMin = corner;
            rect.anchorMax = corner;
            rect.pivot = corner;
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(size, size);
        }

        /// <summary>
        /// Makes the element as big as its parent, except for the margin on all sides.
        /// </summary>
        private void Stretch(RectTransform rect, float margin)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = new Vector2(-2f * margin, -2f * margin);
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
