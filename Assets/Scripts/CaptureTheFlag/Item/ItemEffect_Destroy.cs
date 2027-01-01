using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Destroys an entity or the whole column of a wall next to the character, who swings a tool at it.
    /// </summary>
    public class ItemEffect_Destroy : ItemEffect
    {
        private const int RANGE = 1; // Amount of tiles in all directions, also diagonally

        /// <summary>
        /// The model that the character swings.
        /// </summary>
        public GameObject Tool { get; init; } = null;

        public override string Verb => "Use";

        public override void Validate(EntityDef itemDef)
        {
            if (Tool == null) itemDef.ThrowValidationError("An ItemEffect_Destroy must have a Tool.");
        }

        public override string GetUnavailableReasonForPlayer(CtfCharacter character)
        {
            return GetChoices(character, onlyVisible: true).Count == 0 ? "Nothing to destroy here" : null;
        }

        /// <summary>
        /// Returns everything close by that can be destroyed and is between the feet and the head of the character. One step below the feet also counts, so that it works on slopes too.
        /// </summary>
        public override HashSet<IVisionTarget> GetChoices(CtfCharacter character, bool onlyVisible)
        {
            HashSet<IVisionTarget> choices = new HashSet<IVisionTarget>();
            int minAltitude = character.MinAltitude - 1;
            int maxAltitude = character.MinAltitude + character.Height - 1;

            // Entities
            for (int x = -RANGE; x <= RANGE; x++)
            {
                for (int y = -RANGE; y <= RANGE; y++)
                {
                    choices.UnionWith(character.World.GetEntities(character.WorldCoordinates + new Vector2Int(x, y), minAltitude, maxAltitude).Where(e => CanBeDestroyed(e)));
                }
            }

            // Walls. One tile further, because the same edge belongs to two tiles and a wall can be on either of them
            for (int x = -RANGE - 1; x <= RANGE + 1; x++)
            {
                for (int y = -RANGE - 1; y <= RANGE + 1; y++)
                {
                    IEnumerable<WallColumn> columns = character.World.GetWalls(character.WorldCoordinates + new Vector2Int(x, y)).Where(w => !w.IsBlockWall).Select(w => w.Column).Distinct();
                    choices.UnionWith(columns.Where(c => IsInRange(c, character) && c.MinAltitude <= maxAltitude && c.MaxAltitude >= minAltitude).Select(c => c.Walls[0]));
                }
            }

            if (onlyVisible) choices.RemoveWhere(c => !c.IsVisibleBy(character.Actor));
            return choices;
        }

        private bool CanBeDestroyed(Entity entity) => entity is not MovingEntity && entity is not CtfItem;

        /// <summary>
        /// Returns if a wall is on any edge or corner of the tiles in range.
        /// </summary>
        private bool IsInRange(WallColumn column, CtfCharacter character)
        {
            Vector2 distance = column.WorldCoordinates + (HelperFunctions.GetDirectionVectorFloat(column.Side) * 0.5f) - character.WorldCoordinates;
            return Mathf.Max(Mathf.Abs(distance.x), Mathf.Abs(distance.y)) < RANGE + 0.75f;
        }

        public override void Perform(CtfCharacter character, IVisionTarget choice, System.Action callback)
        {
            Vector3 position = choice is Wall wall ? wall.GetCenterWorldPosition() : ((Entity)choice).GetWorldCenter();
            character.SwingTool(Tool, position, onHit: () => Destroy(character, choice), onEnd: callback);
        }

        private void Destroy(CtfCharacter character, IVisionTarget choice)
        {
            if (choice.IsRemoved) return; // Something else was faster

            List<IVisionTarget> targets = choice is Wall wall ? wall.Column.Walls.ToList<IVisionTarget>() : new List<IVisionTarget>() { choice };
            character.Match.OnObjectDestroyed(choice, character);
            character.World.DestroyObjects(targets, hitFrom: character.WorldPosition);
        }
    }
}
