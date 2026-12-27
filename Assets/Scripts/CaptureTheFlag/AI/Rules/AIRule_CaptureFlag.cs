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
            reason = "the flag is not explored";
            if (!c.Opponent.Flag.IsExploredBy(c.Player.Actor)) return null;

            NavigationPath path = c.GetPath(c.Opponent.Flag.OriginNode);
            reason = path == null ? "there is no path to the flag" : "the flag is explored";
            return path == null ? null : new AIJob_CaptureOpponentFlag(c, path);
        }
    }
}
