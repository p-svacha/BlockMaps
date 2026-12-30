using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// How entities find out what they see. Set for the whole world, single entities can override it.
    /// </summary>
    public enum VisionMode
    {
        /// <summary>
        /// Vision is not calculated at all and everything is always visible for everyone. Only possible for the whole world.
        /// </summary>
        Off,

        /// <summary>
        /// One ray from the eyes to the center of each thing within vision range.
        /// </summary>
        SingleRay,

        /// <summary>
        /// Same as SingleRay, but entities look again at everything they missed: by leaning over the edges of their node and by looking at other points of it.
        /// </summary>
        MultiRay,

        /// <summary>
        /// Everything within vision range is visible, no matter what is in the way.
        /// </summary>
        XRay
    }
}
