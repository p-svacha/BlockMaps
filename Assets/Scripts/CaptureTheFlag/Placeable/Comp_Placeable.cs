using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// For all entities that get placed by items. Can remove them after some turns.
    /// </summary>
    public class Comp_Placeable : EntityComp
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

        /// <summary>
        /// Gets called at the start of each turn of the owner.
        /// </summary>
        public void CountDown()
        {
            if (TurnsLeft == null) return;

            TurnsLeft--;
            if (TurnsLeft > 0) return;

            HashSet<BlockmapNode> occupiedNodes = entity.OccupiedNodes; // Afterwards, it has none
            World.RemoveEntity(entity, updateWorld: false);
            if (entity.Impassable) World.UpdateNavmesh(entity, occupiedNodes);
        }
    }
}
