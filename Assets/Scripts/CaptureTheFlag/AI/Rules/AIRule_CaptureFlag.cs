using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Go to the opponent flag if we know where it is.
    /// </summary>
    public class AIRule_CaptureFlag : AIRule
    {
        public override string Label => "Capture flag";
        public override AICharacterRole? Role => AICharacterRole.Attacker;

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "we can't hold items";
            if (!c.Character.CanHoldItemsIn(ItemSlot.Carry)) return null;

            BlockmapNode flagNode = c.OpponentFlagNode;
            reason = "we don't know where the flag is";
            if (flagNode == null) return null;

            NavigationPath path = c.GetPath(flagNode);
            reason = path == null ? "there is no path to the flag" : "we know where the flag is";
            return path == null ? null : new AIJob_CaptureOpponentFlag(c, path);
        }
    }
}
