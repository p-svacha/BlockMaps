using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Decides how hard entities try to see something.
    /// </summary>
    public enum VisionRayMode
    {
        /// <summary>
        /// One ray from the eyes to the center of each thing.
        /// </summary>
        Single,

        /// <summary>
        /// Same as Single, but entities look again at everything they missed: by leaning over the edges of their node and by looking at other points of it.
        /// </summary>
        Lenient
    }
}
