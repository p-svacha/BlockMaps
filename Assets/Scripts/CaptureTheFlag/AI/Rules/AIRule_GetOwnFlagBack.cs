using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Pick up the own flag if an opponent took it and it's lying around now.
    /// </summary>
    public class AIRule_GetOwnFlagBack : AIRule
    {
        private const int MAX_CHARACTERS = 2;

        public override string Label => "Get own flag back";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "it's safe or someone has it";
            if (!c.Player.Flag.IsInWorld || c.Player.FlagZone != null) return null;

            reason = "we can't hold items";
            if (!c.Character.CanHoldItemsIn(ItemSlot.Carry)) return null;

            reason = "we are in opponent territory";
            if (c.Character.IsInOpponentTerritory) return null;

            BlockmapNode node = c.GetItemNode(c.Player.Flag);
            reason = "an opponent is on it";
            if (node == null) return null;

            reason = "enough others get it";
            if (c.Player.GetTeammates(c).Count(t => t.Destination == node) >= MAX_CHARACTERS) return null;

            NavigationPath path = c.GetPath(node);
            reason = path == null ? "there is no path to it" : "it's lying around";
            return path == null ? null : new AIJob_PickUpItem(c, path, c.Player.Flag);
        }
    }
}
