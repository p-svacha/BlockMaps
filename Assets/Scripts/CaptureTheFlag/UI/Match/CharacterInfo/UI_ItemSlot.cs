using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace CaptureTheFlag.UI
{
    /// <summary>
    /// Shows what the selected character holds in one of their item slots.
    /// </summary>
    public class UI_ItemSlot : MonoBehaviour
    {
        private CtfMatch Match;
        private ItemSlot Slot;

        [Header("Elements")]
        public Image Icon;
        public Button Button;
        public Image Frame;

        // internal
        private TooltipTarget Tooltip;
        private Color EmptyFrameColor;

        private void Awake()
        {
            Button.onClick.AddListener(OnClick);
            Tooltip = Button.gameObject.AddComponent<TooltipTarget>();
            EmptyFrameColor = Frame.color;
        }

        public void Init(CtfMatch match, ItemSlot slot)
        {
            Match = match;
            Slot = slot;
        }

        /// <summary>
        /// Shows the item with a frame in the color of its rarity, or a cross if the character can't hold items in this slot.
        /// </summary>
        public void Refresh(CtfCharacter c)
        {
            CtfItem item = c.GetItem(Slot);

            // Icon
            Icon.gameObject.SetActive(item != null || !c.CanHoldItemsIn(Slot));
            Icon.sprite = item != null ? item.UiSprite : ResourceManager.LoadSprite("CaptureTheFlag/Icons/Cross");
            Icon.color = item != null ? Color.white : UiColors.NOT_INTERACTABLE;

            // Frame
            Frame.color = item != null ? item.Rarity.Color : EmptyFrameColor;

            // Button is only highlighted when clicking it does something
            bool isInteractable = item != null || Match.CanAddItemInDevMode(c, Slot);
            ColorBlock buttonColors = Button.colors;
            buttonColors.highlightedColor = isInteractable ? Color.Lerp(buttonColors.normalColor, Color.white, 0.15f) : buttonColors.normalColor;
            Button.colors = buttonColors;

            // Tooltip
            InteractionCategory slotInteraction = SkillValues.INTERACTION_ITEM_SLOT[Slot];
            if (item != null)
            {
                Tooltip.Title = item.LabelCapWord;
                Tooltip.Text = $"{UiColors.SetColor(item.Rarity.LabelCap, item.Rarity.Color)}\n{item.Description}\n\n{UiColors.Highlight(item.Category.LabelCap)}";
                if (item.Category.RequiredInteraction > slotInteraction) Tooltip.Text += $"\n{GetRequirementText(item.Category.RequiredInteraction)}"; // Else everyone who can hold it can also use it
            }
            else
            {
                Tooltip.Title = $"{Slot} Slot";
                Tooltip.Text = c.CanHoldItemsIn(Slot) ? "Empty" : GetRequirementText(slotInteraction);
            }
        }

        private string GetRequirementText(InteractionCategory interaction) => UiColors.SetColor($"Needs {SkillDefOf.Interaction.LabelCap} {(int)interaction}", UiColors.NOT_INTERACTABLE);

        /// <summary>
        /// Shows all available abilities that have something to do with this slot. In dev mode, an item can be added if it is empty.
        /// </summary>
        private void OnClick()
        {
            CtfCharacter character = Match.SelectedCharacter;
            if (character == null) return;

            List<ContextMenuOption> options = new List<ContextMenuOption>();
            foreach (Action_UseAbility ability in character.ShownAbilities)
            {
                if (ability.Target is CtfItem item && item.Slot == Slot && ability.CanPerformNow()) options.Add(new ContextMenuOption(ability.Label, () => PerformItemAbility(ability)));
            }
            if (Match.CanAddItemInDevMode(character, Slot))
            {
                foreach (EntityDef itemDef in DefDatabase<EntityDef>.AllDefs.Where(d => d.HasCompProperties<CompProperties_CtfItem>() && d.GetCompProperties<CompProperties_CtfItem>().Category.Slot == Slot))
                {
                    if (itemDef == EntityDefOf.Flag && !character.Opponent.Flag.IsInWorld) continue; // Someone holds it
                    options.Add(new ContextMenuOption($"Add {itemDef.LabelCapWord}", () => AddItem(character, itemDef)));
                }
            }
            if (options.Count > 0) ContextMenu.Instance.Show(options);
        }

        private void AddItem(CtfCharacter character, EntityDef itemDef)
        {
            if (Match.CanAddItemInDevMode(character, Slot)) Match.AddItemInDevMode(character, itemDef);
        }

        private void PerformItemAbility(Action_UseAbility ability)
        {
            if (ability.CanPerformNow()) Match.UseAbility(ability);
        }
    }
}
