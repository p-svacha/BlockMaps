using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Job to move to a node in the neutral area, but only as long as there are opponents close.
    /// </summary>
    public class AIJob_LingerInNeutral : AIJob_MoveToNode
    {
        private const float MAX_COURAGE_GAIN_EACH_TURN = 0.25f;

        private bool IsSafe;

        public AIJob_LingerInNeutral(AICharacter c, NavigationPath path) : base(c, path, "Lingering in neutral") { }

        public override void OnCharacterStartsTurn()
        {
            // Losing patience
            AICharacter.GainCourage(Random.Range(0f, MAX_COURAGE_GAIN_EACH_TURN));

            // We decide only at the start of the turn if we should stop, else characters would go back and forth
            IsSafe = AICharacter.GetThreats().Count == 0;
        }

        public override bool IsFinished(out string reason)
        {
            if (base.IsFinished(out reason)) return true;

            reason = "no opponent is close anymore";
            return IsSafe || AICharacter.IsInvisible;
        }
    }
}
