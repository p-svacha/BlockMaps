using BlockmapFramework;
using CaptureTheFlag.AI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag.UI
{
    /// <summary>
    /// Shows a tooltip for what is hovered in the world, after the same delay as for UI elements.
    /// </summary>
    public class WorldTooltip
    {
        private const int BOT_DECISION_WIDTH = 420; // px

        private CtfMatch Match;

        // What is hovered right now
        private string Title = "";
        private string Text = ""; // Empty if there is nothing to show
        private float HoverTime; // seconds
        private bool IsShown;

        public WorldTooltip(CtfMatch match)
        {
            Match = match;
        }

        /// <summary>
        /// Gets called every frame.
        /// </summary>
        public void Update()
        {
            string title = "";
            string text = "";
            bool isBotDecision = false;
            if (CanBeShown()) GetContent(out title, out text, out isBotDecision);

            // Something else is hovered
            if (title != Title || text != Text)
            {
                Hide();
                Title = title;
                Text = text;
                HoverTime = 0f;
            }
            if (Text == "" || IsShown) return;

            HoverTime += Time.deltaTime;
            if (HoverTime < TooltipTarget.DELAY && !isBotDecision) return;

            Tooltip.TooltipType type = Title == "" ? Tooltip.TooltipType.TextOnly : Tooltip.TooltipType.TitleAndText;
            if (isBotDecision) Tooltip.Instance.Init(type, Title, Text, BOT_DECISION_WIDTH);
            else Tooltip.Instance.Init(type, Title, Text);
            IsShown = true;
        }

        public void Hide()
        {
            if (!IsShown) return; // Don't hide tooltips of other UI elements

            Tooltip.Instance.Hide();
            IsShown = false;
        }

        private bool CanBeShown()
        {
            if (Match.World == null || Match.TargetingAction != null || ContextMenu.Instance.IsShown) return false;
            return !HelperFunctions.IsMouseOverUiExcept(Match.UI.CharacterLabelsContainer);
        }

        /// <summary>
        /// Returns what the tooltip says about what is hovered right now. The text is empty if there is nothing to say.
        /// </summary>
        private void GetContent(out string title, out string text, out bool isBotDecision)
        {
            title = "";
            text = "";
            isBotDecision = false;

            // How a bot decided what to do (only in dev mode)
            CtfCharacter hoveredCharacter = Match.HoveredCharacter;
            if (hoveredCharacter != null)
            {
                if (!Match.DevMode || hoveredCharacter.Owner is not AIPlayer bot) return;

                title = bot.GetDevModeLabel(hoveredCharacter);
                text = bot.GetDecisionText(hoveredCharacter);
                isBotDecision = true;
                return;
            }

            // Item, placeable or plant
            Entity hoveredEntity = Match.World.HoveredEntity;
            if (hoveredEntity is CtfItem || (hoveredEntity != null && (hoveredEntity.HasComponent<Comp_Placeable>() || hoveredEntity.HasComponent<Comp_GrowsItems>())))
            {
                title = hoveredEntity.LabelCapWord;
                text = hoveredEntity is CtfItem item ? item.TooltipText : hoveredEntity.Description;
                return;
            }

            // Why the selected character can't go there
            CtfCharacter selectedCharacter = Match.SelectedCharacter;
            if (selectedCharacter != null && selectedCharacter.IsInWorld && Match.World.HoveredNode != null) text = selectedCharacter.GetMissingSkillText(Match.World.HoveredNode) ?? "";
        }
    }
}
