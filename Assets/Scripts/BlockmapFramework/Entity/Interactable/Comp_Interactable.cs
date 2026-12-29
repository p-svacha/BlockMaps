using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// EntityComponent for entities with several states that moving entities can switch between, like doors.
    /// <br/>Each state can block other parts of the nodes and look different, so the navmesh and the vision are updated at the end of each change.
    /// </summary>
    public class Comp_Interactable : EntityComp
    {
        private const float VISION_UPDATE_DURATION = 0.15f; // Always wait this long after a change, so that the duration doesn't depend on the computer

        public Entity Entity => entity;
        public CompProperties_Interactable Props => (CompProperties_Interactable)props;

        /// <summary>
        /// The index of the state the entity is in. Stays the same until a change is complete.
        /// </summary>
        public int StateIndex => stateIndex;
        private int stateIndex;

        /// <summary>
        /// The index of the state that follows when interacting with the entity.
        /// </summary>
        public int NextStateIndex => (StateIndex + 1) % Props.States.Count;

        /// <summary>
        /// If the state is changing at the moment. Nobody else can use it until this is done, including the vision update afterwards.
        /// </summary>
        public bool IsChanging { get; private set; }
        private int TargetStateIndex;
        private float ElapsedTime;
        private System.Action ChangeCallback;

        #region Actions

        /// <summary>
        /// Starts changing the entity to the given state. Does nothing if it is still changing.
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
                stateIndex = TargetStateIndex;
                entity.ResetWorldPositonAndRotation();
                entity.UpdateVisibility();

                Vector3Int dimensions = entity.GetTranslatedDimensions();
                World.UpdateNavmesh(new Parcel(entity.OriginNode.WorldCoordinates, new Vector2Int(dimensions.x, dimensions.z)));
                World.UpdateVisionOfNearbyEntitiesDelayed(entity.GetWorldCenter(), dimensions.x, dimensions.z);
            }

            // Vision is updated too
            else if (ElapsedTime >= Props.Duration + VISION_UPDATE_DURATION)
            {
                IsChanging = false;
                ChangeCallback?.Invoke();
            }
        }

        #endregion

        #region Getters

        /// <summary>
        /// Returns if the given entity is skilled enough to change the state.
        /// </summary>
        public bool CanBeUsedBy(MovingEntity user) => user.InteractionSkill >= Props.RequiredSkill;

        /// <summary>
        /// Returns what the entity blocks in the given state.
        /// </summary>
        public EntityShape GetShape(int state) => Props.States[state].Shape ?? entity.Def.Shape;

        /// <summary>
        /// Returns how much the entity is turned in the given state, relative to its normal rotation.
        /// </summary>
        public Quaternion GetRotation(int state) => Quaternion.Euler(0f, entity.IsMirrored ? -Props.States[state].Rotation : Props.States[state].Rotation, 0f);

        /// <summary>
        /// Returns how far the entity is moved in the given state, relative to its normal position and world rotation.
        /// </summary>
        public Vector3 GetOffset(int state)
        {
            Vector3 offset = Props.States[state].Offset;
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
            SaveLoadManager.SaveOrLoadPrimitive(ref stateIndex, "interactableState");
        }

        #endregion
    }
}
