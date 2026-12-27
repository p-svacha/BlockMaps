using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// Job to do nothing for the rest of the turn to regain stamina.
    /// </summary>
    public class AIJob_Rest : AICharacterJob
    {
        public override string DevmodeDisplayText => "Resting";

        public AIJob_Rest(AICharacter c) : base(c) { }

        public override bool IsFinished(out string reason)
        {
            reason = "we don't want to rest this turn";
            return !AICharacter.WantsToRest;
        }

        public override CharacterAction GetNextAction() => null;
    }
}
