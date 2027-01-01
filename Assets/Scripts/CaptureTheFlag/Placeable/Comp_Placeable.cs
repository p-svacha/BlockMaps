using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// For all entities that get placed by items. Can let them fall apart after some turns.
    /// </summary>
    public class Comp_Placeable : TurnComp
    {
        private CompProperties_Placeable Props => (CompProperties_Placeable)props;

        /// <summary>
        /// For how many turns the entity stays in the world, including the current one. Null if there is no limit.
        /// </summary>
        public int? TurnsLeft { get; private set; }

        public override void Initialize(CompProperties props, Entity entity)
        {
            base.Initialize(props, entity);
            TurnsLeft = Props.Turns;
        }

        public override void OnStartTurn(CtfMatch match)
        {
            if (TurnsLeft == null) return;

            TurnsLeft--;
            if (TurnsLeft <= 0) match.DestroyObject(entity);
        }
    }
}
