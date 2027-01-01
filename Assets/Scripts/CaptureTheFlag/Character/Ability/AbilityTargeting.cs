using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Lets the player choose a node with the mouse for an ability that needs one. Only exists while the player is choosing.
    /// <br/>If the ability places an entity, a preview of it is shown, else the hovered node is marked.
    /// </summary>
    public class AbilityTargeting
    {
        public Action_UseAbility Action { get; private set; }
        public HashSet<BlockmapNode> ChoosableNodes { get; private set; }

        /// <summary>
        /// The node that would be chosen at the current mouse position, or null if the ability can't be used there.
        /// </summary>
        public BlockmapNode HoveredChoice { get; private set; }

        private World World => Action.Character.World;
        private ObjectModel Preview = new();
        private BlockmapNode MarkedNode;
        private bool IsShowingTooltip;

        public AbilityTargeting(Action_UseAbility action)
        {
            Action = action;
            ChoosableNodes = action.Def.Ability.GetChoosableNodes(action.Character, action.Target, onlyVisible: true);
        }

        /// <summary>
        /// Gets called every frame while choosing.
        /// </summary>
        public void Update(bool isMouseOverUi)
        {
            HoveredChoice = null;
            Preview.Clear();

            if (isMouseOverUi || World.HoveredNode == null) HideTooltip();
            else UpdateHoveredChoice();

            MarkNode(Preview.Parts.Count == 0 ? HoveredChoice : null);
            Action.ChosenNode = HoveredChoice; // Updates the cost
        }

        private void UpdateHoveredChoice()
        {
            EntitySpawnPositionProperties_CenteredOnPosition position = new EntitySpawnPositionProperties_CenteredOnPosition(World.HoveredNode, World.HoveredWorldPosition);
            EntitySpawnProperties placement = Action.Def.Ability.GetPlacement(Action.Character, Action.Target, position);

            if (placement != null) UpdatePlacement(placement);
            else if (!World.IsHoveringNodeSide && ChoosableNodes.Contains(World.HoveredNode)) HoveredChoice = World.HoveredNode;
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
