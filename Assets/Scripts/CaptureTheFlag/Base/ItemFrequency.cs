using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// How many items lie around on the map at the start of a match. The amounts are in CtfMapGenerator.ItemDensities.
    /// </summary>
    public enum ItemFrequency
    {
        [Description("None")]
        None,

        [Description("Low")]
        Low,

        [Description("Medium")]
        Medium,

        [Description("High")]
        High,

        [Description("Very High")]
        VeryHigh
    }
}
