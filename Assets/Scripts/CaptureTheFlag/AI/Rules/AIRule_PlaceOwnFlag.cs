using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Bring the own flag to a new place after getting it back, away from neutral and from opponents we see.
    /// </summary>
    public class AIRule_PlaceOwnFlag : AIRule
    {
        private const float MAX_DISTANCE = 15; // Path cost. More than one turn, because there is enough time.
        private const int NUM_CANDIDATES = 12; // Few, so that the opponent can't guess the place
        private const float MAX_OPPONENT_DISTANCE = 25; // Tiles. Opponents further away don't matter

        public override string Label => "Place own flag";

        public override AICharacterJob GetJob(AICharacter c, out string reason)
        {
            reason = "we don't hold it";
            if (!c.Character.IsHoldingOwnFlag) return null;

            List<BlockmapNode> nodes = c.Character.OriginNode.GetNodesInRange(MAX_DISTANCE, c.Character).Where(n => c.Match.CanPlaceFlagOn(c.Player, n)).ToList();
            NavigationPath path = nodes.GetShuffledList().Take(NUM_CANDIDATES).OrderByDescending(n => GetSafety(c, n)).Select(n => c.GetPath(n)).FirstOrDefault(p => p != null);

            reason = path == null ? "there is no path to a good place" : "we hold it";
            return path == null ? null : new AIJob_PlaceOwnFlag(c, path);
        }

        private float GetSafety(AICharacter c, BlockmapNode node)
        {
            Zone neutral = c.Match.NeutralZone;
            float neutralDistance = Mathf.Min(Mathf.Abs(node.WorldCoordinates.x - neutral.MinX), Mathf.Abs(node.WorldCoordinates.x - neutral.MaxX));
            float opponentDistance = c.Player.VisibleOpponentCharacters.Select(o => Vector2Int.Distance(o.WorldCoordinates, node.WorldCoordinates)).Append(MAX_OPPONENT_DISTANCE).Min();
            return neutralDistance + opponentDistance;
        }
    }
}
