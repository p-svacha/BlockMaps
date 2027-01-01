using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Close a door behind us in opponent territory if it stops everyone who is after us.
    /// </summary>
    public class AIRule_CloseDoor : AIRule
    {
        public override string Label => "Close door";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "we are not in opponent territory";
            if (!c.Character.IsInOpponentTerritory) return null;

            reason = "there is no door here that we can use";
            List<Action_UseAbility> actions = c.Character.ShownAbilities.Where(a => a.Def == AbilityDefOf.Interact && a.CanPerformNow()).ToList();
            if (actions.Count == 0) return null;

            reason = "we don't want to close doors this turn";
            if (!c.WantsToCloseDoors) return null;

            List<CtfCharacter> threats = c.GetThreats();
            reason = "no opponent is close";
            if (threats.Count == 0) return null;

            reason = "an opponent could open it again";
            actions = actions.Where(a => !threats.Any(t => a.Target.Interactable.CanBeUsedBy(t))).ToList();
            if (actions.Count == 0) return null;

            List<NavigationPath> paths = threats.Select(t => Pathfinder.GetPath(t, t.OriginNode, c.Character.OriginNode, knownBy: c.Player.Actor)).Where(p => p != null).ToList();
            Action_UseAbility action = actions.FirstOrDefault(a => paths.Count > 0 && paths.All(p => WouldBlock(a.Target.Interactable, p)));
            reason = action == null ? "not everyone who is after us comes through the same door" : $"{string.Join(", ", threats.Select(t => t.LabelCap))} can't open it";
            return action == null ? null : new AIJob_SingleAction(c, action, action.Label);
        }

        /// <summary>
        /// Returns if using the given entity would block the given path.
        /// </summary>
        private bool WouldBlock(Comp_Interactable interactable, NavigationPath path) => path.Transitions.Any(t => interactable.States.BlocksWay(t.From, t.To, t.Direction, interactable.NextStateIndex));
    }
}
