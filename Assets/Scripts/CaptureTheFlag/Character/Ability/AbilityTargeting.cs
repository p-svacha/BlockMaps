using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Lets the player choose a node, entity or wall with the mouse for an ability that needs it. Only exists while the player is choosing.
    /// <br/>If the ability places an entity, a preview of it is shown, else the hovered choice is marked. Entities and walls that can be chosen are highlighted, the nodes are shown by the match.
    /// </summary>
    public class AbilityTargeting
    {
        public Action_UseAbility Action { get; private set; }
        public HashSet<IVisionTarget> Choices { get; private set; }

        /// <summary>
        /// What would be chosen at the current mouse position, or null if the ability can't be used there.
        /// </summary>
        public IVisionTarget HoveredChoice { get; private set; }

        private World World => Action.Character.World;
        private ObjectModel Preview = new();
        private BlockmapNode MarkedNode;
        private bool IsShowingTooltip;

        public AbilityTargeting(Action_UseAbility action)
        {
            Action = action;
            Choices = action.GetChoices(onlyVisible: true);
        }

        /// <summary>
        /// Gets called every frame while choosing.
        /// </summary>
        public void Update(bool isMouseOverUi)
        {
            HoveredChoice = null;
            Preview.Clear();

            if (isMouseOverUi) HideTooltip();
            else UpdateHoveredChoice();

            MarkNode(Preview.Parts.Count == 0 ? HoveredChoice as BlockmapNode : null);
            foreach (IVisionTarget choice in Choices) Highlight(choice, choice == HoveredChoice ? HighlightType.Strong : HighlightType.Weak);
            Action.Choice = HoveredChoice; // Updates the cost
        }

        private void UpdateHoveredChoice()
        {
            EntitySpawnProperties placement = null;
            if (World.HoveredNode != null)
            {
                EntitySpawnPositionProperties_CenteredOnPosition position = new EntitySpawnPositionProperties_CenteredOnPosition(World.HoveredNode, World.HoveredWorldPosition);
                placement = Action.Def.Ability.GetPlacement(Action.Character, Action.Target, position);
            }

            if (placement != null) UpdatePlacement(placement);
            else
            {
                HideTooltip();
                HoveredChoice = GetHoveredChoice();
            }
        }

        /// <summary>
        /// Returns the first hovered thing that can be chosen: the entity, the column of the wall or the node.
        /// </summary>
        private IVisionTarget GetHoveredChoice()
        {
            if (World.HoveredEntity != null && Choices.Contains(World.HoveredEntity)) return World.HoveredEntity;

            if (World.HoveredWall != null)
            {
                Wall wall = Choices.OfType<Wall>().FirstOrDefault(w => w.Column == World.HoveredWall.Column);
                if (wall != null) return wall;
            }

            if (World.HoveredNode != null && !World.IsHoveringNodeSide && Choices.Contains(World.HoveredNode)) return World.HoveredNode;

            return null;
        }

        /// <summary>
        /// Highlights an entity or the whole column of a wall. Nodes have overlays instead.
        /// </summary>
        private void Highlight(IVisionTarget choice, HighlightType type)
        {
            if (choice is Entity) World.SetHighlighted(choice, type);
            else if (choice is Wall wall)
            {
                foreach (Wall columnWall in wall.Column.Walls) World.SetHighlighted(columnWall, type);
            }
        }

        /// <summary>
        /// Marks the given node, so that it is clear what a click would choose. Null for none.
        /// </summary>
        private void MarkNode(BlockmapNode node)
        {
            if (node == MarkedNode) return;

            if (MarkedNode != null) MarkedNode.ShowOverlay(false);
            if (node != null) node.ShowOverlay(ResourceManager.FullTileSelector, Color.white);
            MarkedNode = node;
        }

        private void UpdatePlacement(EntitySpawnProperties placement)
        {
            placement.Validate(inWorldGen: false, out _);
            placement.Resolve();
            bool canPlace = EntitySpawner.CanSpawnEntity(placement, inWorldGen: false, out string failReason);

            // Preview
            Preview.Add(placement);
            Preview.DrawPreview(canPlace);

            // Tooltip with the reason why it can't be placed
            if (canPlace)
            {
                HoveredChoice = placement.ResolvedTargetNode;
                HideTooltip();
            }
            else
            {
                Tooltip.Instance.Init(Tooltip.TooltipType.TextOnly, "", failReason);
                IsShowingTooltip = true;
            }
        }

        /// <summary>
        /// Removes everything that is shown while choosing.
        /// </summary>
        public void End()
        {
            Preview.Clear();
            MarkNode(null);
            foreach (IVisionTarget choice in Choices) Highlight(choice, HighlightType.None);
            HideTooltip();
        }

        private void HideTooltip()
        {
            if (!IsShowingTooltip) return; // Don't hide tooltips of other UI elements
            Tooltip.Instance.Hide();
            IsShowingTooltip = false;
        }
    }
}
