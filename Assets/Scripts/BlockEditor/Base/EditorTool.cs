using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WorldEditor
{
    public abstract class EditorTool : MonoBehaviour
    {
        protected BlockEditor Editor;
        protected World World => Editor.World;
        public abstract EditorToolId Id { get; }
        public abstract string Name { get; }
        public abstract Sprite Icon { get; }

        protected const string IconBasePath = "BlockEditor/ToolIcons/";

        /// <summary>
        /// Gets called once when the editor is stared up
        /// </summary>
        public virtual void Init(BlockEditor editor)
        {
            Editor = editor;
        }

        /// <summary>
        /// Gets executed when a new world has been set in the editor.
        /// </summary>
        public virtual void OnNewWorld() { }
        public virtual void UpdateTool() { }
        public virtual void HandleLeftClick() { }
        public virtual void HandleLeftDrag() { }
        /// <summary>
        /// By default, a right click removes the object that is highlighted.
        /// </summary>
        public virtual void HandleRightClick()
        {
            IVisionTarget target = GetRemovableObject();
            if (target is Entity entity) World.RemoveEntity(entity, updateWorld: true);
            else if (target is Wall wall) World.RemoveWall(wall, updateWorld: true);
        }
        public virtual void HandleRightDrag() { }
        public virtual void HandleMiddleClick() { }
        public virtual void HandleKeyboardInputs() { }

        /// <summary>
        /// Returns the hovered entity or wall that a right click with this tool would remove, which gets highlighted. Null if there is none.
        /// </summary>
        public virtual IVisionTarget GetRemovableObject() => null;

        public virtual void OnDeselect() { }
        public virtual void OnSelect() { }

        public virtual void OnHoveredGroundNodeChanged(DynamicNode oldNode, DynamicNode newNode) { }
        public virtual void OnHoveredNodeChanged(BlockmapNode oldNode, BlockmapNode newNode) { }
        public virtual void OnHoveredChunkChanged(Chunk oldChunk, Chunk newChunk) { }
        public virtual void OnHoveredEntityChanged(Entity oldEntity, Entity newEntity) { }

    }
}
