using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockmapFramework;

namespace CaptureTheFlag.UI
{
    public class UI_CharacterInfo : MonoBehaviour
    {
        private CtfMatch Match;

        [Header("Elements")]
        public TextMeshProUGUI TitleText;
        public Button InfoButton;

        public TextMeshProUGUI ActionPointsPerTurnText;
        public UI_ProgressBar ActionBar;
        public TextMeshProUGUI StaminaPerTurnText;
        public UI_ProgressBar StaminaBar;

        public Image ItemIcon;
        public Button ItemButton;
        public Image ItemFrame;

        public GameObject GeneralSkillsContainer;
        public GameObject MovementSkillsContainer;

        public GameObject ModifierContainer;

        [Header("Prefabs")]
        public UI_SkillRow SkillRowPrefab;
        public UI_Modifier ModifierPrefab;

        // internal
        private CtfCharacter displayedCharacter;
        private TooltipTarget ItemTooltip;
        private Color EmptyItemFrameColor;

        private void Awake()
        {
            InfoButton.onClick.AddListener(() => UI_EntityInfoWindow.Instance.Show(Match.SelectedCharacter, DefDatabase<SkillDef>.AllDefs.Select(x => Match.SelectedCharacter.GetSkillInfo(x)).ToList()));
            ItemButton.onClick.AddListener(Item_OnClick);
            ItemTooltip = ItemButton.gameObject.AddComponent<TooltipTarget>();
            EmptyItemFrameColor = ItemFrame.color;
        }

        public void Init(CtfMatch match)
        {
            Match = match;
        }

        /// <summary>
        /// Called every frame.
        /// </summary>
        public void UpdateCharacterInfo()
        {
            if(Match.SelectedCharacter == null)
            {
                if (gameObject.activeSelf) gameObject.SetActive(false);
                displayedCharacter = null;
                return;
            }

            if(Match.SelectedCharacter != null)
            {
                CtfCharacter c = Match.SelectedCharacter;
                if (!gameObject.activeSelf) gameObject.SetActive(true);

                // Some elements only need to be redrawn when the selected character or their modifiers change
                if (c != displayedCharacter)
                {
                    RefreshSkills(c);
                    RefreshModifiers(c);
                    ActionPointsPerTurnText.text = $"+{c.ActionPointsPerTurn} / turn";
                    StaminaPerTurnText.text = $"+{c.StaminaRegeneration.ToString("0.#")} / turn";

                    displayedCharacter = c;
                }

                // Some elements need to be redrawn every frame
                TitleText.text = c.LabelCap;
                if (!c.IsInCurrentPhase) TitleText.text += $"  <size=70%>{UiColors.SetColor($"Acts in {c.Phase} phase", UiColors.BAD)}</size>";
                ActionBar.SetValue(c.ActionPoints, c.MaxActionPoints, showText: true, "0.#");
                StaminaBar.SetValue(c.Stamina, c.MaxStamina, showText: true, "0.#");
                RefreshItemDisplay(c);

                if (Match.HoveredAction != null)
                {
                    if (Match.HoveredAction.CanPerformNow() || c.CurrentAction == Match.HoveredAction)
                    {
                        ShowActionPreview(c, Match.HoveredAction);
                    }
                }
            }
        }

        /// <summary>
        /// Shows the held item with a frame in the color of its rarity, or a cross if the character can't hold items.
        /// </summary>
        private void RefreshItemDisplay(CtfCharacter c)
        {
            CtfItem item = c.HeldItem;

            // Icon
            ItemIcon.gameObject.SetActive(item != null || !c.CanHoldItems);
            ItemIcon.sprite = item != null ? item.UiSprite : ResourceManager.LoadSprite("CaptureTheFlag/Icons/Cross");
            ItemIcon.color = item != null ? Color.white : UiColors.NOT_INTERACTABLE;

            // Frame
            ItemFrame.color = item != null ? item.Rarity.Color : EmptyItemFrameColor;

            // Button is only highlighted when clicking it does something
            bool isInteractable = item != null || Match.CanAddItemInDevMode(c);
            ColorBlock buttonColors = ItemButton.colors;
            buttonColors.highlightedColor = isInteractable ? Color.Lerp(buttonColors.normalColor, Color.white, 0.15f) : buttonColors.normalColor;
            ItemButton.colors = buttonColors;

            // Tooltip
            if (item != null)
            {
                ItemTooltip.Title = item.LabelCap;
                ItemTooltip.Text = $"{UiColors.SetColor(item.Rarity.LabelCap, item.Rarity.Color)}\n{item.Description}\n\n{GetCategoryText(item.Category)}";
            }
            else
            {
                ItemTooltip.Title = "No item";
                ItemTooltip.Text = c.CanHoldItems ? "This character isn't holding an item." : "This character can't hold items.";
            }
        }

        /// <summary>
        /// The required interaction is only shown if it is more than what is needed to hold the item.
        /// </summary>
        private string GetCategoryText(ItemCategoryDef category)
        {
            string text = UiColors.Highlight(category.LabelCap);
            if (category.RequiredInteraction > SkillValues.INTERACTION_HOLD_ITEMS) text += UiColors.SetColor($" (requires {SkillDefOf.Interaction.LabelCap} {category.RequiredInteraction})", UiColors.NOT_INTERACTABLE);
            return text;
        }

        /// <summary>
        /// Shows all available abilities that have something to do with the held item. In dev mode, an item can be added if there is none.
        /// </summary>
        private void Item_OnClick()
        {
            CtfCharacter character = Match.SelectedCharacter;
            if (character == null) return;

            List<ContextMenuOption> options = new List<ContextMenuOption>();
            foreach (Action_UseAbility ability in character.ShownAbilities)
            {
                if (ability.Target is CtfItem && ability.CanPerformNow()) options.Add(new ContextMenuOption(ability.Label, () => PerformItemAbility(ability)));
            }
            if (Match.CanAddItemInDevMode(character))
            {
                foreach (EntityDef itemDef in DefDatabase<EntityDef>.AllDefs.Where(d => d.HasCompProperties<CompProperties_CtfItem>()))
                {
                    options.Add(new ContextMenuOption($"Add {itemDef.LabelCap}", () => AddItem(character, itemDef)));
                }

                // Only to check how it looks, until the flag can be added as an item too
                if (!character.HasModifier(ModifierDefOf.CarryingFlag)) options.Add(new ContextMenuOption("Show Flag", () => character.AddModifier(ModifierDefOf.CarryingFlag, Modifier.NO_LIMIT)));
                else options.Add(new ContextMenuOption("Hide Flag", () => character.RemoveModifier(ModifierDefOf.CarryingFlag)));
            }
            if (options.Count > 0) ContextMenu.Instance.Show(options);
        }

        private void AddItem(CtfCharacter character, EntityDef itemDef)
        {
            if (Match.CanAddItemInDevMode(character)) Match.AddItemInDevMode(character, itemDef);
        }

        private void PerformItemAbility(Action_UseAbility ability)
        {
            if (ability.CanPerformNow()) Match.UseAbility(ability);
        }

        private void RefreshSkills(CtfCharacter c)
        {
            HelperFunctions.DestroyAllChildredImmediately(GeneralSkillsContainer);
            HelperFunctions.DestroyAllChildredImmediately(MovementSkillsContainer);

            foreach (SkillDef skill in DefDatabase<SkillDef>.AllDefs)
            {
                GameObject container = skill.Group == SkillGroup.General ? GeneralSkillsContainer : MovementSkillsContainer;
                UI_SkillRow skillRow = Instantiate(SkillRowPrefab, container.transform);
                skillRow.Init(c, skill);
            }
        }

        private void RefreshModifiers(CtfCharacter c)
        {
            HelperFunctions.DestroyAllChildredImmediately(ModifierContainer);

            foreach (Modifier modifier in c.Modifiers)
            {
                UI_Modifier modifierElement = Instantiate(ModifierPrefab, ModifierContainer.transform);
                modifierElement.Init(modifier);
            }
        }

        /// <summary>
        /// Gets called when the modifiers of any character change.
        /// </summary>
        public void OnModifiersChanged(CtfCharacter c)
        {
            if (c == displayedCharacter) displayedCharacter = null; // Redraws everything in the next update
        }

        private void ShowActionPreview(CtfCharacter c, CharacterAction action)
        {
            ActionBar.SetPendingValue(c.ActionPoints, c.ActionPoints - action.Cost, c.MaxActionPoints, valueFormat: "0.#", ActionBar.ProgressBar.GetComponent<Image>().color, Color.black);
            StaminaBar.SetPendingValue(c.Stamina, c.Stamina - action.StaminaCost, c.MaxStamina, valueFormat: "0.#", StaminaBar.ProgressBar.GetComponent<Image>().color, Color.black);
        }
    }
}
