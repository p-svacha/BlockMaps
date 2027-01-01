using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WorldEditor
{
    public class DestroyTool : EditorTool
    {
        public override EditorToolId Id => EditorToolId.Destroy;
        public override string Name => "Destroy Objects";
        public override Sprite Icon => ResourceManager.LoadSprite(IconBasePath + "Destroy");

        public override void HandleLeftClick()
        {
            List<IVisionTarget> targets = GetHighlightedObjects();
            if (targets.Count > 0) World.DestroyObjects(targets, hitFrom: World.Camera.Camera.transform.position);
        }

        /// <summary>
        /// The hovered entity, or all walls of the hovered column.
        /// </summary>
        public override List<IVisionTarget> GetHighlightedObjects()
        {
            List<IVisionTarget> targets = new List<IVisionTarget>();
            if (World.HoveredEntity != null) targets.Add(World.HoveredEntity);
            else if (World.HoveredWall != null && !World.HoveredWall.IsBlockWall) targets.AddRange(World.HoveredWall.Column.Walls);

            return targets.Where(t => !t.IsRemoved).ToList(); // What is already gone but still remembered can't be destroyed again
        }
    }
}
