using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Job to go to an item. As soon as we are there, AIRule_PickUpItemNow picks it up.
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
            reason = "we already hold an item like that";
            if (Character.GetItem(Item.Slot) != null && Item is not CtfFlag) return true; // Other items get swapped for a flag

            reason = "the item is not there anymore";
            if (AICharacter.GetItemNode(Item) != TargetNode) return true;

            reason = "the path is blocked";
            return !Path.CanPass(Character);
        }
    }
}
