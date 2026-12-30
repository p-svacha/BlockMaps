using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Finds out what an entity sees from its current position, according to its VisionMode.
    /// <br/>Only collects the result, Entity.UpdateVision() applies it to the world.
    /// </summary>
    public class VisionCalculator
    {
        /// <summary>
        /// How far entities lean to look over an edge or around a corner. A bit more than the distance to the edge of their node.
        /// </summary>
        private const float LEAN_DISTANCE = 0.55f;
        /// <summary>
        /// Entities look at each thing from at most this many leaning positions.
        /// </summary>
        private const int MAX_LEANS_PER_TARGET = 2;
        /// <summary>
        /// How far away from the center of a node or wall the additional points are.
        /// </summary>
        private const float OUTER_POINT_DISTANCE = 0.4f;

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

        // Everything in range that is worth a second look if it was missed
        private List<BlockmapNode> TargetNodes = new();
        private HashSet<Entity> TargetEntities = new();
        private List<WallColumn> TargetWallColumns = new();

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
            switch (Entity.VisionMode)
            {
                case VisionMode.SingleRay:
                    LookAround();
                    break;

                case VisionMode.MultiRay:
                    LookAround();
                    LookCloser();
                    SeeWallsNextToEntities();
                    break;

                case VisionMode.XRay:
                    SeeEverythingInRange();
                    break;

                default:
                    throw new System.Exception($"VisionMode {Entity.VisionMode} of {Entity.LabelCap} is not handled.");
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
        /// Looks once at the center of everything within vision range.
        /// </summary>
        private void LookAround()
        {
            foreach (Vector2Int targetWorldCoordinates in GetCoordinatesInRange())
            {
                // Look at all nodes on coordinate
                foreach (BlockmapNode targetNode in World.GetNodes(targetWorldCoordinates))
                {
                    if (!IsInRange(targetNode.MeshCenterWorldPosition)) continue;

                    LookAt(EyePosition, targetNode.MeshCenterWorldPosition);
                    TargetNodes.Add(targetNode);

                    // Look at all entities on node
                    foreach (Entity e in targetNode.Entities)
                    {
                        if (e.Actor == Entity.Actor) continue; // Don't check for entities of the same actor since they see them anyway
                        if (TargetEntities.Contains(e)) continue;

                        Vector3 entityCenter = e.GetWorldCenter();
                        if (!IsInRange(entityCenter)) continue;

                        LookAt(EyePosition, entityCenter);
                        TargetEntities.Add(e);
                    }
                }

                // Look at all wall columns on coordinate, one wall after the other until the column is seen
                foreach (WallColumn wallColumn in World.GetWallColumns(targetWorldCoordinates))
                {
                    TargetWallColumns.Add(wallColumn);
                    if (!wallColumn.IsFacing(EyePosition)) continue; // Column can't be seen from here

                    foreach (Wall wall in wallColumn.Walls)
                    {
                        if (Vision.VisibleWallColumns.Contains(wallColumn)) break; // Column is already seen

                        Vector3 wallCenter = wall.GetCenterWorldPosition();
                        if (IsInRange(wallCenter)) LookAt(EyePosition, wallCenter);
                    }
                }
            }
        }

        /// <summary>
        /// Adds everything whose center is within vision range, without shooting any rays.
        /// </summary>
        private void SeeEverythingInRange()
        {
            foreach (Vector2Int worldCoordinates in GetCoordinatesInRange())
            {
                foreach (BlockmapNode node in World.GetNodes(worldCoordinates))
                {
                    if (IsInRange(node.MeshCenterWorldPosition)) AddVisibleNodeWithEntities(node);
                    foreach (Entity e in node.Entities) if (e != Entity && IsInRange(e.GetWorldCenter())) Vision.AddVisibleEntity(e);
                }

                foreach (WallColumn wallColumn in World.GetWallColumns(worldCoordinates))
                {
                    if (wallColumn.Walls.Any(w => IsInRange(w.GetCenterWorldPosition()))) Vision.AddVisibleWallColumn(wallColumn);
                }
            }
        }

        #region Look closer

        /// <summary>
        /// Looks again at everything that has been missed so far, first by leaning over the edges of the node and then at other points of it.
        /// </summary>
        private void LookCloser()
        {
            List<Vector3> leanPositions = GetLeanPositions();

            foreach (BlockmapNode node in TargetNodes)
            {
                if (Vision.VisibleNodes.Contains(node)) continue;
                if (node.MeshCenterWorldPosition.y > EyePosition.y && node.IsFlat()) continue; // Can't be seen from below
                if (node is DynamicNode dynamicNode && dynamicNode.IsCenterUnderWater) continue; // Only visible together with the water
                LookCloserAt(() => Vision.VisibleNodes.Contains(node), node.MeshCenterWorldPosition, GetOuterPoints(node), leanPositions);
            }

            foreach (Entity e in TargetEntities)
            {
                if (Vision.VisibleEntities.Contains(e)) continue;
                if (e.Def.VisionColliderType == VisionColliderType.NodeBased) continue; // Only visible together with its node
                LookCloserAt(() => Vision.VisibleEntities.Contains(e), e.GetWorldCenter(), GetOuterPoints(e), leanPositions);
            }

            foreach (WallColumn column in TargetWallColumns)
            {
                if (Vision.VisibleWallColumns.Contains(column)) continue;

                List<Vector3> facingLeanPositions = leanPositions.Where(p => column.IsFacing(p)).ToList();
                if (facingLeanPositions.Count == 0 && !column.IsFacing(EyePosition)) continue; // Can't be seen from here

                foreach (Wall wall in column.Walls)
                {
                    Vector3 wallCenter = GetOuterFaceCenter(wall);
                    if (!IsInRange(wallCenter)) continue;

                    List<Vector3> outerPoints = column.IsFacing(EyePosition) ? GetOuterPoints(wall) : new List<Vector3>();
                    LookCloserAt(() => Vision.VisibleWallColumns.Contains(column), wallCenter, outerPoints, facingLeanPositions);
                }
            }
        }

        /// <summary>
        /// Shoots more rays at something until it is seen: first at the center from the best leaning positions, then from the eyes at the outer points.
        /// </summary>
        private void LookCloserAt(System.Func<bool> isSeen, Vector3 center, List<Vector3> outerPoints, List<Vector3> leanPositions)
        {
            if (isSeen()) return;

            Vector3 direction = center - EyePosition;
            foreach (Vector3 leanPosition in leanPositions.Where(p => Vector3.Dot(p - EyePosition, direction) > 0f).OrderByDescending(p => Vector3.Dot(p - EyePosition, direction)).Take(MAX_LEANS_PER_TARGET))
            {
                LookAt(leanPosition, center);
                if (isSeen()) return;
            }

            foreach (Vector3 point in outerPoints)
            {
                LookAt(EyePosition, point);
                if (isSeen()) return;
            }
        }

        /// <summary>
        /// Returns the positions of the eyes when leaning over each side of the node. Sides where something is in the way are left out.
        /// </summary>
        private List<Vector3> GetLeanPositions()
        {
            List<Vector3> positions = new List<Vector3>();
            foreach (Direction side in HelperFunctions.GetSides())
            {
                Vector3 direction = GetDirectionVector(side);
                bool isBlocked = Physics.RaycastAll(EyePosition, direction, LEAN_DISTANCE, LayerMask).Any(hit => !IsOwnCollider(hit));
                if (!isBlocked) positions.Add(EyePosition + direction * LEAN_DISTANCE);
            }
            return positions;
        }

        /// <summary>
        /// Returns a point close to each corner of the node, except for the closest one, which almost never helps.
        /// </summary>
        private List<Vector3> GetOuterPoints(BlockmapNode node)
        {
            List<Vector3> points = new List<Vector3>();
            foreach (Direction corner in HelperFunctions.GetCorners())
            {
                Vector3 point = node.MeshCenterWorldPosition + GetDirectionVector(corner) * OUTER_POINT_DISTANCE;
                if (node is DynamicNode) point.y = node.GetWorldShapeAltitude(new Vector2(point.x - node.WorldCoordinates.x, point.z - node.WorldCoordinates.y));
                points.Add(point);
            }
            return points.OrderByDescending(p => (p - EyePosition).sqrMagnitude).Take(3).ToList();
        }

        /// <summary>
        /// Returns a point close to the top and bottom of the entity, and one on each node if it is on more than one.
        /// </summary>
        private List<Vector3> GetOuterPoints(Entity entity)
        {
            Vector3 center = entity.GetWorldCenter();
            Vector3 toTop = new Vector3(0f, entity.WorldHeight * OUTER_POINT_DISTANCE, 0f);

            List<Vector3> points = new List<Vector3>() { center + toTop, center - toTop };
            if (entity.OccupiedNodes.Count > 1) points.AddRange(entity.OccupiedNodes.Select(n => new Vector3(n.WorldCoordinates.x + 0.5f, center.y, n.WorldCoordinates.y + 0.5f)));
            return points;
        }

        /// <summary>
        /// Returns a point close to the left and right end of the wall.
        /// </summary>
        private List<Vector3> GetOuterPoints(Wall wall)
        {
            if (HelperFunctions.IsCorner(wall.Side)) return new List<Vector3>(); // Too narrow

            Vector3 center = GetOuterFaceCenter(wall);
            Vector3 toEnd = GetDirectionVector(HelperFunctions.GetNextSideDirection(wall.Side)) * OUTER_POINT_DISTANCE;
            return new List<Vector3>() { center + toEnd, center - toEnd };
        }

        /// <summary>
        /// Returns the center of the side of the wall that is exactly on the border of its node. Unlike the center of the wall, a roof on top of the wall doesn't cover it when looking down from the edge.
        /// </summary>
        private Vector3 GetOuterFaceCenter(Wall wall) => wall.GetCenterWorldPosition() + GetDirectionVector(wall.Side) * (wall.Width / 2f);

        /// <summary>
        /// Adds all walls right next to visible entities that block the view on them, like a wall behind a tree.
        /// </summary>
        private void SeeWallsNextToEntities()
        {
            foreach (Entity e in Vision.VisibleEntities)
            {
                if (!e.BlocksVision() || e.Def.IsOnNodeSides || e.IsHiddenFrom(Entity.Actor)) continue;

                foreach (BlockmapNode node in e.OccupiedNodes)
                {
                    foreach (WallColumn column in World.GetWallColumns(node.WorldCoordinates))
                    {
                        if (column.Walls[0].IsBlockWall) continue; // Already visible because of the node in front of them
                        if (column.MaxAltitude >= node.BaseAltitude && column.MinAltitude <= e.MaxAltitude) Vision.AddVisibleWallColumn(column);
                    }
                }
            }
        }

        #endregion

        #region Rays

        /// <summary>
        /// Shoots a ray from one position towards the given position and adds everything it hits to the vision, until something blocks it or the vision range is reached.
        /// </summary>
        private void LookAt(Vector3 sourcePosition, Vector3 targetPosition)
        {
            Ray ray = new Ray(sourcePosition, targetPosition - sourcePosition);
            RaycastHit[] hits = Physics.RaycastAll(ray, VisionRange, LayerMask);

            // Things standing on a node start at the exact same height as the underside of an air node, so make sure that the node always comes first
            if (hits.Length > 1) System.Array.Sort(System.Array.ConvertAll(hits, GetHitDistance), hits);

            foreach (RaycastHit hit in hits)
            {
                if (!SeeHit(hit)) continue;

                if (DebugVisionRays) DrawBlockedDebugRay(sourcePosition, targetPosition, hit.point);
                return;
            }

            if (DebugVisionRays) Debug.DrawRay(sourcePosition, targetPosition - sourcePosition, hits.Length > 0 ? Color.green : Color.blue, DEBUG_RAY_DURATION);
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
            if (IsOwnCollider(hit)) return false; // Look through ourselves

            WorldObjectCollider collider = hit.transform.GetComponent<WorldObjectCollider>();
            Entity hitEntity = (Entity)collider.Object;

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

        #endregion

        #region Getters

        /// <summary>
        /// Returns all world coordinates that could possibly be within vision range.
        /// </summary>
        private List<Vector2Int> GetCoordinatesInRange()
        {
            List<Vector2Int> coordinates = new List<Vector2Int>();
            int start = (int)(-VisionRange - 1);
            for (int x = start; x <= VisionRange; x++)
            {
                for (int y = start; y <= VisionRange; y++)
                {
                    Vector2Int worldCoordinates = Entity.OriginNode.WorldCoordinates + new Vector2Int(x, y);
                    if (World.IsInWorld(worldCoordinates)) coordinates.Add(worldCoordinates);
                }
            }
            return coordinates;
        }

        private bool IsInRange(Vector3 position) => (position - EyePosition).sqrMagnitude <= VisionRange * VisionRange;

        private bool IsOwnCollider(RaycastHit hit) => hit.transform.TryGetComponent(out WorldObjectCollider collider) && collider.Object == Entity;

        private Vector3 GetDirectionVector(Direction dir)
        {
            Vector2Int vector = HelperFunctions.GetDirectionVectorInt(dir);
            return new Vector3(vector.x, 0f, vector.y);
        }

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

        private void DrawBlockedDebugRay(Vector3 sourcePosition, Vector3 targetPosition, Vector3 hitPoint)
        {
            Debug.DrawRay(sourcePosition, hitPoint - sourcePosition, Color.yellow, DEBUG_RAY_DURATION);
            Debug.DrawRay(hitPoint, targetPosition - hitPoint, Color.red, DEBUG_RAY_DURATION);
        }

        #endregion
    }
}
