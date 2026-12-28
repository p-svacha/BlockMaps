using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Run to neutral with the opponent flag, on a short way that is not close to opponents we see.
    /// </summary>
    public class AIRule_BringFlagHome : AIRule
    {
        private const int NUM_CLOSE_NODES = 40;
        private const int NUM_CANDIDATES = 6; // Few, so that the chosen way is not always the best one
        private const float DANGER_DISTANCE = 8; // Tiles
        private const float DANGER_COST = 20; // Path cost that a detour around an opponent is worth

        public override string Label => "Bring flag home";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "we don't carry the flag";
            if (!c.Character.IsCarryingOpponentFlag) return null;

            List<BlockmapNode> closeNodes = c.Player.OpponentBorderNodes.Where(n => n.IsPassable(c.Character)).OrderBy(n => Vector2Int.Distance(n.WorldCoordinates, c.Character.WorldCoordinates)).Take(NUM_CLOSE_NODES).ToList();
            List<NavigationPath> paths = closeNodes.GetShuffledList().Take(NUM_CANDIDATES).Select(n => c.GetPath(n)).Where(p => p != null).ToList();
            NavigationPath path = paths.Count > 0 ? paths.OrderBy(p => p.GetCost(c.Character) + GetDanger(c, p)).First() : c.GetPathToRandomNode(c.Player.OpponentBorderNodes);

            reason = path == null ? "there is no path to neutral" : "we carry the flag";
            return path == null ? null : new AIJob_BringFlagHome(c, path);
        }

        private float GetDanger(AICharacter c, NavigationPath path)
        {
            List<CtfCharacter> opponents = c.Player.VisibleOpponentCharacters.Where(o => o.CanActNextTurn).ToList();
            return DANGER_COST * opponents.Count(o => path.Nodes.Any(n => Vector2Int.Distance(n.WorldCoordinates, o.WorldCoordinates) < DANGER_DISTANCE));
        }
    }
}
