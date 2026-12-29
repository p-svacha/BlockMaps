using BlockmapFramework;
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
        /// Where it happened, or all places that it can lead to. Empty if that's nowhere on the map.
        /// </summary>
        private List<Vector3> Positions;

        /// <summary>
        /// The entity that this notification leads to, or null if it leads to where it happened.
        /// </summary>
        public Entity Entity { get; private set; }

        /// <summary>
        /// The turn in which it happened.
        /// </summary>
        public int Turn { get; private set; }

        public Notification(NotificationDef def, string text, List<Vector3> positions, int turn, Entity entity = null)
        {
            Def = def;
            Text = text;
            Positions = positions;
            Turn = turn;
            Entity = entity;
        }

        /// <summary>
        /// Returns all positions that this notification leads to right now.
        /// <br/>For an entity, that's always where the given actor has last seen it, so that nothing is given away. If they don't know it anymore, it's where it happened.
        /// </summary>
        public List<Vector3> GetPositions(Actor actor)
        {
            LastSeenInfo lastSeenInfo = Entity?.GetLastSeenInfo(actor);
            return lastSeenInfo != null ? new List<Vector3>() { lastSeenInfo.Position } : Positions;
        }
    }
}
