using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// How an entity can be seen by other actors. The actor it belongs to always sees it.
    /// </summary>
    public enum VisibilityMode
    {
        /// <summary>
        /// Seen when it is in the vision of an actor.
        /// </summary>
        Normal,

        /// <summary>
        /// Never seen by other actors.
        /// </summary>
        Invisible,

        /// <summary>
        /// Always seen by all actors, no matter where it is.
        /// </summary>
        Revealed
    }
}
