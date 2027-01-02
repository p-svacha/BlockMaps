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
        /// Shows the node or area that would be changed. Each tool draws it every frame in UpdateTool().
        /// </summary>
        protected NodeOverlay Overlay { get; private set; }

        /// <summary>
        /// Gets called once when the editor is stared up
        /// </summary>
        public virtual void Init(BlockEditor editor)
        {
            Editor = editor;
            Overlay = new NodeOverlay();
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
            if (target != null) World.RemoveObject(target, updateWorld: true);
        }
        public virtual void HandleRightDrag() { }
        public virtual void HandleMiddleClick() { }
        public virtual void HandleKeyboardInputs() { }

        /// <summary>
        /// Returns the hovered entity or wall that a right click with this tool would remove. Null if there is none.
        /// </summary>
        public virtual IVisionTarget GetRemovableObject() => null;

        /// <summary>
        /// Returns all entities and walls that get highlighted. By default, what a right click would remove.
        /// </summary>
        public virtual List<IVisionTarget> GetHighlightedObjects()
        {
            IVisionTarget target = GetRemovableObject();
            return target == null ? new List<IVisionTarget>() : new List<IVisionTarget>() { target };
        }

        public virtual void OnDeselect() { }
        public virtual void OnSelect() { }

        public virtual void OnHoveredGroundNodeChanged(DynamicNode oldNode, DynamicNode newNode) { }
        public virtual void OnHoveredNodeChanged(BlockmapNode oldNode, BlockmapNode newNode) { }
        public virtual void OnHoveredChunkChanged(Chunk oldChunk, Chunk newChunk) { }
        public virtual void OnHoveredEntityChanged(Entity oldEntity, Entity newEntity) { }

    }
}
