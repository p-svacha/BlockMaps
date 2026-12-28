using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag.Network
{
    /// <summary>
    /// Message that describes the state of the match at a tick, so that other clients can check if theirs is the same.
    /// </summary>
    [System.Serializable]
    public class NetworkMessage_MatchSummary : NetworkMessage
    {
        public int SummaryTick;
        public string[] Summary;

        public NetworkMessage_MatchSummary(int summaryTick, List<string> summary) : base("MatchSummary")
        {
            SummaryTick = summaryTick;
            Summary = summary.ToArray();
        }
    }
}
