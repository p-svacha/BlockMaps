using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// All rules that decide what AI characters do, ordered from most to least important.
    /// <br/>They get checked before every action and the first one that fits decides the job. Jobs only get interrupted by rules that are more important than their own.
    /// </summary>
    public static class AIRules
    {
        public static readonly List<AIRule> Rules = new List<AIRule>()
        {
            // Flag
            new AIRule_PlaceOwnFlag(),
            new AIRule_BringFlagHome(),

            // Instant opportunities
            new AIRule_CaptureFlagNow(),
            new AIRule_PickUpItemNow(),
            new AIRule_TagNow(),
            new AIRule_UseItem(),
            new AIRule_GetOwnFlagBack(),

            // Danger
            new AIRule_CloseDoor(),
            new AIRule_MakeARun(),
            new AIRule_Flee(),
            new AIRule_GuardFlagZone(),
            new AIRule_CutOffOpponent(),
            new AIRule_ChaseOpponent(),
            new AIRule_SearchOpponent(),

            // Not urgent
            new AIRule_PickUpItem(),
            new AIRule_TakeGrownItem(),
            new AIRule_Rest(),
            new AIRule_Scavenge(),
            new AIRule_LingerInNeutral(),

            // Normal work
            new AIRule_EscortFlag(),
            new AIRule_CaptureFlag(),
            new AIRule_SearchFlag(),
            new AIRule_GuardTerritory(),
        };
    }
}
