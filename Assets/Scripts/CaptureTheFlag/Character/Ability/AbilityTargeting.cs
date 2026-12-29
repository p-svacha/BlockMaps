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
        private EntityPlacementPreview Preview;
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

            if (isMouseOverUi || World.HoveredNode == null)
            {
                if (Preview != null) Preview.Hide();
                HideTooltip();
            }
            else UpdateHoveredChoice();

            MarkNode(Preview == null ? HoveredChoice : null);
            Action.ChosenNode = HoveredChoice; // Updates the cost
        }

        private void UpdateHoveredChoice()
        {
            EntitySpawnPositionProperties_CenteredOnPosition position = new EntitySpawnPositionProperties_CenteredOnPosition(World.HoveredNode, World.HoveredWorldPosition);
            EntitySpawnProperties placement = Action.Def.Ability.GetPlacement(Action.Character, Action.Target, position);

            if (placement != null) UpdatePlacement(placement, position);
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

        private void UpdatePlacement(EntitySpawnProperties placement, EntitySpawnPositionProperties_CenteredOnPosition position)
        {
            placement.Validate(inWorldGen: false, out _);
            placement.Resolve();
            bool canPlace = EntitySpawner.CanSpawnEntity(placement, inWorldGen: false, out string failReason);

            // Preview
            if (Preview == null) Preview = new EntityPlacementPreview(placement.ResolvedDef);
            Preview.Show(placement, position, canPlace);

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
            if (Preview != null) Preview.Destroy();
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
