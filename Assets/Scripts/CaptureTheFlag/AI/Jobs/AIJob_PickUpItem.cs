using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Job to go to an item and pick it up.
    /// </summary>
    public class AIJob_PickUpItem : AIJob_MoveToNode
    {
        private CtfItem Item;

        public AIJob_PickUpItem(AICharacter c, NavigationPath path, CtfItem item) : base(c, path, $"Getting {item.Label}")
        {
            Item = item;
        }

        public override bool IsFinished(out string reason)
        {
            reason = "we hold an item";
            if (Character.HeldItem != null) return true;

            reason = "the item is not there anymore";
            if (AICharacter.GetItemNode(Item) != TargetNode) return true;

            reason = "the path is blocked";
            return !Path.CanPass(Character);
        }

        public override CharacterAction GetNextAction()
        {
            if (Character.OriginNode != TargetNode) return base.GetNextAction();

            Action_UseAbility pickUp = Character.ShownAbilities.First(a => a.Def == AbilityDefOf.PickUpItem && a.Target == Item);
            return pickUp.CanPerformNow() ? pickUp : null;
        }
    }
}
