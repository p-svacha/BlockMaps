using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.UI
{
    /// <summary>
    /// Everything that happens when the player clicks or hovers an ability, no matter if it is a button or an option in the context menu.
    /// </summary>
    public static class AbilityMenu
    {
        /// <summary>
        /// Opens a context menu to choose one of the given abilities. The ones that are not available are grey and say why.
        /// </summary>
        public static void Show(List<Action_UseAbility> abilities, List<ContextMenuOption> additionalOptions = null)
        {
            List<ContextMenuOption> options = abilities.Select(a => GetOption(a, GetLabel(a), () => Click(a))).ToList();
            if (additionalOptions != null) options.AddRange(additionalOptions);
            if (options.Count > 0) ContextMenu.Instance.Show(options);
        }

        /// <summary>
        /// Uses the ability if it is still possible. Some have to be confirmed first.
        /// </summary>
        public static void Click(Action_UseAbility ability)
        {
            if (!ability.CanPlayerStartNow()) return;

            if (ability.Def.NeedsConfirmation) AskForConfirmation(ability);
            else Use(ability);
        }

        private static void AskForConfirmation(Action_UseAbility ability)
        {
            ContextMenu.Instance.Show(new List<ContextMenuOption>()
            {
                GetOption(ability, $"Yes, {ability.Def.Label}", () => Use(ability)),
                new ContextMenuOption("Cancel", () => { }),
            });
        }

        private static void Use(Action_UseAbility ability)
        {
            if (ability.CanPlayerStartNow()) ability.Match.UseAbility(ability);
        }

        private static ContextMenuOption GetOption(Action_UseAbility ability, string label, System.Action action)
        {
            return new ContextMenuOption(label, action, isEnabled: ability.CanPlayerStartNow(), onHover: isHovered => SetHovered(ability, isHovered));
        }

        private static string GetLabel(Action_UseAbility ability)
        {
            string unavailableReason = ability.GetUnavailableReasonForPlayer();
            return unavailableReason == null ? ability.Label : UiColors.SetColor($"{ability.Label}  <size=80%>{unavailableReason}</size>", UiColors.NOT_INTERACTABLE);
        }

        /// <summary>
        /// Shows what the ability would cost, and highlights what it would be used on in the world, so that it is clear which one it is.
        /// </summary>
        public static void SetHovered(Action_UseAbility ability, bool isHovered)
        {
            if (isHovered) ability.Match.HoveredAction = ability;
            else if (ability.Match.HoveredAction == ability) ability.Match.HoveredAction = null;

            if (ability.Target == null || (isHovered && !ability.Target.IsInWorld)) return; // Held items are not in the world
            ability.Target.World.SetHighlighted(ability.Target, isHovered ? HighlightType.Strong : HighlightType.None);
        }
    }
}
