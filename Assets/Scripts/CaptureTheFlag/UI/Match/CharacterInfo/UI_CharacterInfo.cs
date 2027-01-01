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
        public TextMeshProUGUI EnergyPerTurnText;
        public UI_ProgressBar EnergyBar;

        public UI_ItemSlot CarrySlot;
        public UI_ItemSlot EquipmentSlot;

        public GameObject GeneralSkillsContainer;
        public GameObject MovementSkillsContainer;

        public GameObject ModifierContainer;

        [Header("Prefabs")]
        public UI_SkillRow SkillRowPrefab;
        public UI_Modifier ModifierPrefab;

        // internal
        private CtfCharacter displayedCharacter;

        private void Awake()
        {
            InfoButton.onClick.AddListener(() => UI_EntityInfoWindow.Instance.Show(Match.SelectedCharacter, DefDatabase<SkillDef>.AllDefs.Select(x => Match.SelectedCharacter.GetSkillInfo(x)).ToList()));
        }

        public void Init(CtfMatch match)
        {
            Match = match;
            CarrySlot.Init(match, ItemSlot.Carry);
            EquipmentSlot.Init(match, ItemSlot.Equipment);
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
                    EnergyPerTurnText.text = $"+{c.EnergyRegeneration.ToString("0.#")} / turn";

                    displayedCharacter = c;
                }

                // Some elements need to be redrawn every frame
                TitleText.text = c.LabelCap;
                if (!c.IsInCurrentPhase) TitleText.text += $"  <size=70%>{UiColors.SetColor($"Acts in {c.Phase} phase", UiColors.BAD)}</size>";
                ActionBar.SetValue(c.ActionPoints, c.MaxActionPoints, showText: true, "0.#");
                EnergyBar.SetValue(c.Energy, c.MaxEnergy, showText: true, "0.#");
                CarrySlot.Refresh(c);
                EquipmentSlot.Refresh(c);

                if (Match.HoveredAction != null && Match.HoveredAction.Character == c && !Match.HoveredAction.IsDone) // The cost of a done action is already paid
                {
                    // Moves are also shown if they are not possible because of an opponent that the player can't see
                    if (Match.HoveredAction is Action_Movement || Match.HoveredAction.CanPerformNow() || c.CurrentAction == Match.HoveredAction)
                    {
                        ShowActionPreview(c, Match.HoveredAction);
                    }
                }
            }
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

            if (Match.CanChangeModifiersInDevMode) Instantiate(ModifierPrefab, ModifierContainer.transform).InitAsDevModeButton(() => ShowDevModeMenu(c));
        }

        /// <summary>
        /// Shows a list of all modifiers, where a click adds or removes one.
        /// </summary>
        private void ShowDevModeMenu(CtfCharacter c)
        {
            ContextMenu.Instance.Show(DefDatabase<ModifierDef>.AllDefs.Select(def => new ContextMenuOption($"{(c.HasModifier(def) ? "Remove" : "Add")} {def.LabelCapWord}", () => ToggleModifier(c, def), isEnabled: c.IsInWorld || c.HasModifier(def))).ToList());
        }

        private void ToggleModifier(CtfCharacter c, ModifierDef def)
        {
            if (Match.CanChangeModifiersInDevMode) Match.ToggleModifierInDevMode(c, def);
        }

        /// <summary>
        /// Redraws everything in the next update.
        /// </summary>
        public void Redraw()
        {
            displayedCharacter = null;
        }

        /// <summary>
        /// Gets called when the modifiers of any character change.
        /// </summary>
        public void OnModifiersChanged(CtfCharacter c)
        {
            if (c == displayedCharacter) Redraw();
        }

        private void ShowActionPreview(CtfCharacter c, CharacterAction action)
        {
            ActionBar.SetPendingValue(c.ActionPoints, c.ActionPoints - action.Cost, c.MaxActionPoints, valueFormat: "0.#", ActionBar.ProgressBar.GetComponent<Image>().color, Color.black);
            EnergyBar.SetPendingValue(c.Energy, c.Energy - action.EnergyCost, c.MaxEnergy, valueFormat: "0.#", EnergyBar.ProgressBar.GetComponent<Image>().color, Color.black);
        }
    }
}
