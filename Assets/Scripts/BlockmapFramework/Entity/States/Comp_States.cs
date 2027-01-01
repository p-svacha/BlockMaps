using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// EntityComponent for entities that can be in several states, like open and closed doors.
    /// <br/>Each state can block other parts of the nodes and look different, so the navmesh and the vision are updated when it changes.
    /// <br/>Doesn't decide when the state changes. For entities that characters can use to change it, there is Comp_Interactable.
    /// </summary>
    public class Comp_States : EntityComp
    {
        private const float VISION_UPDATE_DURATION = 0.15f; // Always wait this long after a change, so that the duration doesn't depend on the computer

        public CompProperties_States Props => (CompProperties_States)props;

        /// <summary>
        /// The index of the state the entity is in. Stays the same until a change is complete.
        /// </summary>
        public int StateIndex => stateIndex;
        private int stateIndex;

        /// <summary>
        /// If the state is changing at the moment. It can't be changed again until this is done, including the vision update afterwards.
        /// </summary>
        public bool IsChanging { get; private set; }
        private int TargetStateIndex;
        private float ElapsedTime;
        private System.Action ChangeCallback;

        #region Actions

        /// <summary>
        /// Starts changing the entity to the given state with an animation. Does nothing if it is still changing.
        /// </summary>
        public void ChangeState(int targetStateIndex, System.Action callback = null)
        {
            if (IsChanging) return;

            TargetStateIndex = targetStateIndex;
            ElapsedTime = 0f;
            ChangeCallback = callback;
            IsChanging = true;
        }

        public override void Tick()
        {
            if (!IsChanging) return;

            ElapsedTime += GameLoop.TickDeltaTime;

            // Animation
            if (ElapsedTime < Props.Duration)
            {
                float progress = ElapsedTime / Props.Duration;
                entity.SetWorldPosition(entity.BaseWorldPosition + entity.BaseWorldRotation * Vector3.Lerp(GetOffset(StateIndex), GetOffset(TargetStateIndex), progress));
                entity.SetWorldRotation(entity.BaseWorldRotation * Quaternion.Slerp(GetRotation(StateIndex), GetRotation(TargetStateIndex), progress));
                entity.UpdateVisibility();
            }

            // New state is reached
            else if (StateIndex != TargetStateIndex)
            {
                SetState(TargetStateIndex);
            }

            // Vision is updated too
            else if (ElapsedTime >= Props.Duration + VISION_UPDATE_DURATION)
            {
                IsChanging = false;
                ChangeCallback?.Invoke();
            }
        }

        /// <summary>
        /// Puts the entity into the given state immediately, without an animation. Also possible while it has no position in the world.
        /// </summary>
        public void SetState(int newStateIndex)
        {
            if (newStateIndex == StateIndex) return;

            bool changesShape = GetShape(newStateIndex) != GetShape(StateIndex);
            stateIndex = newStateIndex;
            if (!entity.IsInWorld) return;

            entity.ResetWorldPositonAndRotation();
            entity.UpdateVisionColliderPosition();
            Physics.SyncTransforms(); // So that everyone sees the new state from now on, not only after the next physics update
            entity.UpdateVisibility();

            if (changesShape) World.UpdateNavmesh(entity);

            Vector3Int dimensions = entity.GetTranslatedDimensions();
            World.UpdateVisionOfNearbyEntitiesDelayed(entity.GetWorldCenter(), dimensions.x, dimensions.z);
        }

        #endregion

        #region Getters

        /// <summary>
        /// Returns what the entity blocks in the given state.
        /// </summary>
        public EntityShape GetShape(int state) => Props.States[state].Shape ?? entity.Def.Shape;

        /// <summary>
        /// Returns how much the entity is turned in the given state, relative to its normal rotation.
        /// </summary>
        public Quaternion GetRotation(int state)
        {
            Vector3 rotation = Props.States[state].Rotation;
            return entity.IsMirrored ? Quaternion.Euler(-rotation.x, -rotation.y, rotation.z) : Quaternion.Euler(-rotation.x, rotation.y, -rotation.z); // Models look south when their rotation is N
        }

        /// <summary>
        /// Returns how far the entity is moved in the given state, relative to its normal position and world rotation. Includes the difference if the state has its own PositionType.
        /// </summary>
        public Vector3 GetOffset(int state) => GetOffset(state, entity.OriginNode, entity.Rotation);
        /// <summary>
        /// Same as GetOffset(), but for when the entity is on the given node with the given rotation.
        /// </summary>
        public Vector3 GetOffset(int state, BlockmapNode originNode, Direction rotation)
        {
            Vector3 offset = Props.States[state].Offset;
            PositionType? positionType = Props.States[state].PositionType;
            if (positionType != null) offset.y += EntityManager.GetWorldPosition(entity.Def, World, originNode, rotation, entity.Height, entity.IsMirrored, positionType.Value).y - entity.GetWorldPosition(originNode, rotation, entity.Height, entity.IsMirrored).y;
            return new Vector3(entity.IsMirrored ? offset.x : -offset.x, offset.y, -offset.z); // Models look south when their rotation is N
        }

        /// <summary>
        /// Returns if the entity would block the way between two adjacent nodes in the given state.
        /// </summary>
        public bool BlocksWay(BlockmapNode from, BlockmapNode to, Direction dir, int state) => BlocksEdge(from, dir, state) || BlocksEdge(to, HelperFunctions.GetOppositeDirection(dir), state);
        private bool BlocksEdge(BlockmapNode node, Direction dir, int state)
        {
            if (!entity.OccupiedNodes.Contains(node)) return false;
            if (entity.Blocks(node, dir, GetShape(state))) return true;
            return HelperFunctions.IsCorner(dir) && HelperFunctions.GetAffectedSides(dir).Any(side => entity.Blocks(node, side, GetShape(state))); // Sides include their corners
        }

        /// <summary>
        /// Returns the index of the first state in which the entity doesn't block the way between two adjacent nodes. -1 if there is none.
        /// </summary>
        public int GetStateWithFreeWay(BlockmapNode from, BlockmapNode to, Direction dir)
        {
            for (int i = 0; i < Props.States.Count; i++)
                if (!BlocksWay(from, to, dir, i)) return i;

            return -1;
        }

        #endregion

        #region Save / Load

        public override void ExposeDataForSaveAndLoad()
        {
            SaveLoadManager.SaveOrLoadPrimitive(ref stateIndex, "state");
        }

        #endregion
    }
}
