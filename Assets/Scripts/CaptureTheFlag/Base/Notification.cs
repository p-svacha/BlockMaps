using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Something that happened during a match and that the local player gets told about.
    /// </summary>
    public class Notification
    {
        public NotificationDef Def { get; private set; }
        public string Text { get; private set; }

        /// <summary>
        /// Where it happened. Stays the same when entities move afterwards, so that nothing about them is given away.
        /// </summary>
        public List<Vector3> Positions { get; private set; }

        /// <summary>
        /// The turn in which it happened.
        /// </summary>
        public int Turn { get; private set; }

        public Notification(NotificationDef def, string text, List<Vector3> positions, int turn)
        {
            Def = def;
            Text = text;
            Positions = positions;
            Turn = turn;
        }
    }
}
