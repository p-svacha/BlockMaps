using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Finds out what an entity sees from its current position, by shooting rays from its eyes at everything within its vision range.
    /// <br/>Only collects the result, Entity.UpdateVision() applies it to the world.
    /// </summary>
    public class VisionCalculator
    {
        private const float DEBUG_RAY_DURATION = 60f; // seconds

        private Entity Entity;
        private World World;
        private bool DebugVisionRays;

        private Vector3 EyePosition;
        private float VisionRange;
        private int LayerMask;

        /// <summary>
        /// Everything that has been seen so far.
        /// </summary>
        private VisionData Vision = new();

        /// <param name="debugVisionRays">If true, all rays are drawn in the scene view.</param>
        public VisionCalculator(Entity entity, bool debugVisionRays = false)
        {
            Entity = entity;
            World = entity.World;
            DebugVisionRays = debugVisionRays;

            EyePosition = GetEyePosition();
            VisionRange = entity.VisionRange;
            LayerMask = (1 << World.Layer_NodeMesh) |
                    (1 << World.Layer_WaterMesh) | (1 << World.Layer_EntityVisionCollider) |
                    (1 << World.Layer_FenceMesh) | (1 << World.Layer_WallVisionCollider);
        }

        /// <summary>
        /// Returns everything that is currently visible for the entity or should be marked as explored.
        /// </summary>
        public VisionData GetVision()
        {
            HashSet<Entity> checkedEntities = new HashSet<Entity>();

            // Iterate through all world coordinates that could possibly be within vision range
            int start = (int)(-VisionRange - 1);
            for (int x = start; x <= VisionRange; x++)
            {
                for (int y = start; y <= VisionRange; y++)
                {
                    Vector2Int targetWorldCoordinates = Entity.OriginNode.WorldCoordinates + new Vector2Int(x, y);
                    if (!World.IsInWorld(targetWorldCoordinates)) continue;

                    // Look at all nodes on coordinate
                    foreach (BlockmapNode targetNode in World.GetNodes(targetWorldCoordinates))
                    {
                        if (!IsInRange(targetNode.MeshCenterWorldPosition)) continue;
                        LookAt(targetNode.MeshCenterWorldPosition);

                        // Look at all entities on node
                        foreach (Entity e in targetNode.Entities)
                        {
                            if (e.Actor == Entity.Actor) continue; // Don't check for entities of the same actor since they see them anyway
                            if (checkedEntities.Contains(e)) continue;

                            Vector3 entityCenter = e.GetWorldCenter();
                            if (!IsInRange(entityCenter)) continue;

                            LookAt(entityCenter);
                            checkedEntities.Add(e);
                        }
                    }

                    // Look at all wall columns on coordinate, one wall after the other until the column is seen
                    foreach (WallColumn wallColumn in World.GetWallColumns(targetWorldCoordinates))
                    {
                        if (!wallColumn.IsFacing(EyePosition)) continue; // Column can't be seen from here

                        foreach (Wall wall in wallColumn.Walls)
                        {
                            if (Vision.VisibleWallColumns.Contains(wallColumn)) break; // Column is already seen

                            Vector3 wallCenter = wall.GetCenterWorldPosition();
                            if (IsInRange(wallCenter)) LookAt(wallCenter);
                        }
                    }
                }
            }

            // Add all nodes that are reachable from the entity's current position
            foreach (Transition t in Entity.OriginNode.Transitions) Vision.AddVisibleNode(t.To);

            // Add all entities on the same node. The rays never hit them because they start inside of them.
            foreach (Entity e in Entity.OriginNode.Entities)
            {
                if (e != Entity && e.OccupiedNodes.Contains(Entity.OriginNode)) Vision.AddVisibleEntity(e); // Entities moving towards this node are already in the list too
            }

            return Vision;
        }

        /// <summary>
        /// Shoots a ray from the eyes towards the given position and adds everything it hits to the vision, until something blocks it or the vision range is reached.
        /// </summary>
        private void LookAt(Vector3 targetPosition)
        {
            Ray ray = new Ray(EyePosition, targetPosition - EyePosition);
            RaycastHit[] hits = Physics.RaycastAll(ray, VisionRange, LayerMask);

            // Things standing on a node start at the exact same height as the underside of an air node, so make sure that the node always comes first
            System.Array.Sort(hits, (a, b) => GetHitDistance(a).CompareTo(GetHitDistance(b)));

            foreach (RaycastHit hit in hits)
            {
                if (!SeeHit(hit)) continue;

                if (DebugVisionRays) DrawBlockedDebugRay(targetPosition, hit.point);
                return;
            }

            if (DebugVisionRays) Debug.DrawRay(EyePosition, targetPosition - EyePosition, hits.Length > 0 ? Color.green : Color.blue, DEBUG_RAY_DURATION);
        }

        /// <summary>
        /// Adds everything to the vision that gets revealed by a ray hitting something. Returns if the ray ends there.
        /// </summary>
        private bool SeeHit(RaycastHit hit)
        {
            int layer = hit.transform.gameObject.layer;
            if (layer == World.Layer_NodeMesh) return SeeNode(hit);
            if (layer == World.Layer_WaterMesh) return SeeWaterNode(hit);
            if (layer == World.Layer_EntityVisionCollider) return SeeEntity(hit);
            if (layer == World.Layer_FenceMesh) return SeeFence(hit);
            if (layer == World.Layer_WallVisionCollider) return SeeWallColumn(hit);
            throw new System.Exception($"Vision ray hit an object on layer {layer}, which is not handled.");
        }

        private bool SeeNode(RaycastHit hit)
        {
            DynamicNode node = World.GetDynamicNodeFromRaycastHit(hit);
            if (node == null) return true; // Somehow we couldn't detect what node we hit => just stop search

            // Seeing a node from below (its underside or its side from a lower position) only marks it as explored
            if (hit.normal.y < -0.01f || (hit.normal.y < 0.01f && EyePosition.y < node.BaseWorldAltitude)) Vision.AddExploredNode(node);
            else AddVisibleNodeWithEntities(node);

            return true;
        }

        private bool SeeWaterNode(RaycastHit hit)
        {
            WaterNode waterNode = World.GetWaterNode(World.GetWorldCoordinates(hit.point));
            if (waterNode == null) return true; // Somehow we couldn't detect what water node we hit => just stop search

            AddVisibleNodeWithEntities(waterNode);
            Vision.AddVisibleNode(waterNode.GroundNode);

            return true;
        }

        private bool SeeEntity(RaycastHit hit)
        {
            WorldObjectCollider collider = hit.transform.GetComponent<WorldObjectCollider>();
            Entity hitEntity = (Entity)collider.Object;
            if (hitEntity == Entity) return false; // Look through ourselves

            Vision.AddVisibleEntity(hitEntity);
            foreach (BlockmapNode n in hitEntity.OccupiedNodes) Vision.AddExploredNode(n);

            return hitEntity.BlocksVision(collider);
        }

        private bool SeeFence(RaycastHit hit)
        {
            Fence fence = World.GetFenceFromRaycastHit(hit);
            if (fence == null) return true; // Somehow we couldn't detect what fence we hit => just stop search

            Vision.AddExploredNode(fence.Node);

            return fence.BlocksVision;
        }

        private bool SeeWallColumn(RaycastHit hit)
        {
            WallColumn wallColumn = World.GetWallColumnFromRaycastHit(hit);

            Vision.AddVisibleWallColumn(wallColumn);
            foreach (BlockmapNode n in wallColumn.RevealingNodes) Vision.AddExploredNode(n);

            return wallColumn.BlocksVision;
        }

        /// <summary>
        /// Adds a node to the vision, together with all entities on it that are always visible when their node is.
        /// </summary>
        private void AddVisibleNodeWithEntities(BlockmapNode node)
        {
            Vision.AddVisibleNode(node);
            foreach (Entity e in node.Entities.Where(e => e.Def.VisionColliderType == VisionColliderType.NodeBased)) Vision.AddVisibleEntity(e);
        }

        #region Getters

        private bool IsInRange(Vector3 position) => (position - EyePosition).sqrMagnitude <= VisionRange * VisionRange;

        /// <summary>
        /// Returns the distance used to order the hits of a vision ray. Nodes count as slightly closer, so they come before everything that starts at the same position.
        /// </summary>
        private float GetHitDistance(RaycastHit hit) => hit.transform.gameObject.layer == World.Layer_NodeMesh ? hit.distance - 0.001f : hit.distance;

        /// <summary>
        /// Returns the world position at which the "eyes" of the entity are currently located.
        /// </summary>
        private Vector3 GetEyePosition()
        {
            if (Entity.Dimensions.x != 1 || Entity.Dimensions.z != 1) throw new System.Exception("Eye position not yet implemented for entities bigger than 1x1");

            return Entity.GetWorldPosition(Entity.OriginNode, Entity.Rotation, Entity.Height, Entity.IsMirrored) + new Vector3(0f, (Entity.Dimensions.y * World.NodeHeight) - (World.NodeHeight * 0.4f), 0f);
        }

        #endregion

        #region Debug

        private void DrawBlockedDebugRay(Vector3 targetPosition, Vector3 hitPoint)
        {
            Debug.DrawRay(EyePosition, hitPoint - EyePosition, Color.yellow, DEBUG_RAY_DURATION);
            Debug.DrawRay(hitPoint, targetPosition - hitPoint, Color.red, DEBUG_RAY_DURATION);
        }

        #endregion
    }
}
