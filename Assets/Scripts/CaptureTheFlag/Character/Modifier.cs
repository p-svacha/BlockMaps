using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// A modifier that is currently active on a character.
    /// </summary>
    public class Modifier
    {
        /// <summary>
        /// Value for modifiers that stay until they get removed.
        /// </summary>
        public const int NO_LIMIT = -1;

        public ModifierDef Def { get; private set; }

        /// <summary>
        /// The amount of turns until this modifier ends, including the current one.
        /// </summary>
        public int TurnsLeft { get; private set; }
        public bool HasLimit => TurnsLeft != NO_LIMIT;

        public Modifier(ModifierDef def, int turns)
        {
            Def = def;
            SetTurnsLeft(turns);
        }

        public void SetTurnsLeft(int turns)
        {
            if (turns <= 0 && turns != NO_LIMIT) throw new System.Exception($"Modifier {Def.DefName} needs to last at least 1 turn but got {turns}.");
            TurnsLeft = turns;
        }

        /// <summary>
        /// Counts down the turns and returns if the modifier has ended.
        /// </summary>
        public bool CountDown()
        {
            if (!HasLimit) return false;

            TurnsLeft--;
            return TurnsLeft == 0;
        }
    }
}
