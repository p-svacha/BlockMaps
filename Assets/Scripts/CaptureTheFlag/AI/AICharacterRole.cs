using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag.AI
{
    /// <summary>
    /// A role is a macro-level, long-term (mostly for a full game) assignment that dictates which rules apply to a character.
    /// </summary>
    public enum AICharacterRole
    {
        Defender,
        Attacker
    }
}
