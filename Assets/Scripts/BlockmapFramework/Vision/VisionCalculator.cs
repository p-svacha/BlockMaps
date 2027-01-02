using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Finds out what an entity sees from its current position, or would see from another node, according to its VisionMode.
    /// <br/>Each ray is aimed at one target and only decides if that one is seen. Whatever else it hits can only be in the way.
    /// <br/>Only collects the result, Entity.UpdateVision() applies it to the world.
    /// </summary>
    public class VisionCalculator
    {
        /// <summary>
        /// How far entities lean to look over an edge or around a corner. A bit more than the distance to the edge of their node.
        /// </summary>
        private const float LEAN_DISTANCE = 0.55f;
        /// <summary>
        /// How far away from the center of a target the additional points are, relative to its size.
        /// </summary>
        private const float OUTER_POINT_DISTANCE = 0.4f;

        /// <summary>
        /// How many hits per ray are collected when shooting many at once. If a ray hits more, it is shot again alone.
        /// </summary>
        private const int MAX_BATCH_HITS = 16;

        /// <summary>
        /// Rays end this far behind the point they are aimed at, so that they surely reach the surface there.
        /// </summary>
        private const float RAY_TOLERANCE = 0.05f;

        /// <summary>
        /// How far behind an ignored thing a ray continues.
        /// </summary>
        private const float RAY_CONTINUE_OFFSET = 0.001f;

        private const float DEBUG_RAY_DURATION = 60f; // seconds

        private Entity Entity;
        private World World;
        private bool DebugVisionRays;

        /// <summary>
        /// The node the entity looks from.
        /// </summary>
        private BlockmapNode OriginNode;
        /// <summary>
        /// If true, everything that the actor of the entity hasn't explored yet is ignored, because the result would give it away.
        /// </summary>
        private bool IsPreview;
        /// <summary>
        /// Where and in what state the actor last saw each entity that is not like that anymore. Previews use this instead of how it really is, else it's empty.
        /// </summary>
        private Dictionary<Entity, LastSeenInfo> OutdatedInfos;
        /// <summary>
        /// All nodes that don't exist anymore without the actor knowing it. Only has some in previews.
        /// </summary>
        private List<EntityNode> RemovedNodes;

        private Vector3 EyePosition;
        private float VisionRange;
        private int LayerMask;

        /// <summary>
        /// Everything that has been seen so far.
        /// </summary>
        private VisionData Vision;

        /// <summary>
        /// Everything in range that can be seen by rays (nodes, entities and wall columns), together with what blocked the first look at it.
        /// </summary>
        private Dictionary<object, Collider> Targets = new();

        /// <param name="previewNode">If set, the entity looks from there and only uses what its actor knows about the world.</param>
        /// <param name="debugVisionRays">If true, all rays are drawn in the scene view.</param>
        public VisionCalculator(Entity entity, BlockmapNode previewNode = null, bool debugVisionRays = false)
        {
            Entity = entity;
            World = entity.World;
            DebugVisionRays = debugVisionRays;
            IsPreview = previewNode != null;
            OutdatedInfos = IsPreview ? entity.Actor.Memory.GetOutdatedInfos() : new Dictionary<Entity, LastSeenInfo>();
            RemovedNodes = IsPreview ? entity.Actor.Memory.GetRemovedNodes() : new List<EntityNode>();
            OriginNode = previewNode ?? entity.OriginNode;

            EyePosition = GetEyePosition();
            VisionRange = entity.VisionRange;
            Vision = new VisionData(entity.SeesInvisible);
            LayerMask = (1 << World.Layer_NodeMesh) |
                    (1 << World.Layer_WaterMesh) | (1 << World.Layer_EntityVisionCollider) |
                    (1 << World.Layer_WallVisionCollider);
            if (IsPreview) LayerMask |= 1 << World.Layer_RemovedWallCollider; // The actor maybe doesn't know that they are gone
        }

        /// <summary>
        /// Returns everything that is currently visible for the entity or should be marked as explored.
        /// </summary>
        public VisionData GetVision()
        {
            Physics.SyncTransforms(); // So that rays hit everything where it is right now

            if (OutdatedInfos.Count == 0) return CalculateVision();

            // Put everything where the actor last saw it, but only while calculating
            foreach ((Entity e, LastSeenInfo info) in OutdatedInfos) e.MoveVisionCollidersTo(info);
            Physics.SyncTransforms();
            try
            {
                return CalculateVision();
            }
            finally
            {
                foreach (Entity e in OutdatedInfos.Keys) e.ResetVisionColliders();
                Physics.SyncTransforms();
            }
        }

        private VisionData CalculateVision()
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

            // Add the node it stands on and all nodes that are reachable from there
            See(OriginNode);
            foreach (Transition t in OriginNode.GetTransitions(knownBy: IsPreview ? Entity.Actor : null)) See(t.To);

            // Add all entities on the same node. The rays never hit them because they start inside of them.
            foreach (Entity e in GetEntitiesOn(OriginNode))
            {
                if (e != Entity && GetOccupiedNodes(e).Contains(OriginNode)) SeeEntity(e); // Entities moving towards this node are already in the list too
            }

            return Vision;
        }

        /// <summary>
        /// Looks once at the center of everything within vision range.
        /// </summary>
        private void LookAround()
        {
            // Collect everything to look at
            List<(object Target, Vector3 Point)> looks = new List<(object, Vector3)>();
            foreach (Vector2Int worldCoordinates in GetCoordinatesInRange())
            {
                foreach (BlockmapNode node in GetNodes(worldCoordinates))
                {
                    if (!IsInRange(node.MeshCenterWorldPosition)) continue;

                    if (node is not EntityNode) // Only visible together with its entity
                    {
                        looks.Add((node, node.MeshCenterWorldPosition));
                        Targets.Add(node, null);
                    }

                    // Entities are in range if one of their nodes is
                    foreach (Entity e in GetEntitiesOn(node))
                    {
                        if (e.Actor == Entity.Actor && e.EntityNodes.Count == 0) continue; // Don't check for entities of the same actor since they see them anyway. But what is on top of them can depend on it
                        if (e.Def.VisionColliderType == VisionColliderType.NodeBased) continue; // Only visible together with its node
                        if (Targets.ContainsKey(e)) continue;

                        looks.Add((e, GetCentralCollider(e).bounds.center));
                        Targets.Add(e, null);
                    }
                }

                foreach (WallColumn wallColumn in GetWallColumns(worldCoordinates))
                {
                    Targets.Add(wallColumn, null);
                    if (!wallColumn.IsFacing(EyePosition)) continue; // Column can't be seen from here

                    foreach (Wall wall in wallColumn.Walls)
                    {
                        Vector3 wallCenter = wall.GetCenterWorldPosition();
                        if (IsInRange(wallCenter)) looks.Add((wallColumn, wallCenter));
                    }
                }
            }

            // Look at it
            List<RaycastHit[]> hits = ShootRays(looks.Select(l => l.Point).ToList());
            for (int i = 0; i < looks.Count; i++)
            {
                object target = looks[i].Target;
                if (!IsSeen(target)) Targets[target] = HandleHits(target, EyePosition, looks[i].Point, hits[i]);
            }
        }

        /// <summary>
        /// Adds everything within vision range, without shooting any rays.
        /// </summary>
        private void SeeEverythingInRange()
        {
            foreach (Vector2Int worldCoordinates in GetCoordinatesInRange())
            {
                foreach (BlockmapNode node in GetNodes(worldCoordinates))
                {
                    if (!IsInRange(node.MeshCenterWorldPosition)) continue;

                    See(node);
                    foreach (Entity e in GetEntitiesOn(node)) if (e != Entity) See(e);
                }

                foreach (WallColumn wallColumn in GetWallColumns(worldCoordinates))
                {
                    if (wallColumn.Walls.Any(w => IsInRange(w.GetCenterWorldPosition()))) See(wallColumn);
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

            foreach ((object target, Collider blocker) in Targets)
            {
                if (IsSeen(target)) continue;

                if (target is BlockmapNode node)
                {
                    if (node.MeshCenterWorldPosition.y > EyePosition.y && node.IsFlat()) continue; // Can't be seen from below
                    if (node is DynamicNode dynamicNode && dynamicNode.IsCenterUnderWater) continue; // Only visible together with the water
                    LookCloserAt(node, node.MeshCenterWorldPosition, GetOuterPoints(node), leanPositions, blocker);
                }

                else if (target is Entity e) LookCloserAt(e, GetCentralCollider(e).bounds.center, GetOuterPoints(e), leanPositions, blocker);

                else if (target is WallColumn column)
                {
                    List<Vector3> facingLeanPositions = leanPositions.Where(p => column.IsFacing(p)).ToList();
                    if (facingLeanPositions.Count == 0 && !column.IsFacing(EyePosition)) continue; // Can't be seen from here

                    foreach (Wall wall in column.Walls)
                    {
                        Vector3 wallCenter = GetOuterFaceCenter(wall);
                        if (!IsInRange(wallCenter)) continue;

                        List<Vector3> outerPoints = column.IsFacing(EyePosition) ? GetOuterPoints(wall) : new List<Vector3>();
                        LookCloserAt(column, wallCenter, outerPoints, facingLeanPositions, blocker);
                        if (IsSeen(column)) break;
                    }
                }
            }
        }

        /// <summary>
        /// Shoots more rays at something until it is seen: first at the center from the leaning positions towards it, then from the eyes at the outer points.
        /// </summary>
        /// <param name="blocker">What blocked the last look at it.</param>
        private void LookCloserAt(object target, Vector3 center, List<Vector3> outerPoints, List<Vector3> leanPositions, Collider blocker)
        {
            Vector3 direction = center - EyePosition;
            foreach (Vector3 leanPosition in leanPositions.Where(p => Vector3.Dot(p - EyePosition, direction) > 0f).OrderByDescending(p => Vector3.Dot(p - EyePosition, direction)))
            {
                blocker = LookPast(blocker, target, leanPosition, center);
                if (IsSeen(target)) return;
            }

            foreach (Vector3 point in outerPoints)
            {
                blocker = LookPast(blocker, target, EyePosition, point);
                if (IsSeen(target)) return;
            }
        }

        /// <summary>
        /// Same as LookAt(), but saves the ray if the thing that blocked the last look is in the way again, which is much faster to check.
        /// </summary>
        private Collider LookPast(Collider blocker, object target, Vector3 sourcePosition, Vector3 point)
        {
            if (blocker != null)
            {
                Vector3 toPoint = point - sourcePosition;
                if (blocker.Raycast(new Ray(sourcePosition, toPoint), out RaycastHit hit, toPoint.magnitude - RAY_TOLERANCE) && !IsIgnored(hit)) return blocker;
            }
            return LookAt(target, sourcePosition, point);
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
                bool isBlocked = Physics.RaycastAll(EyePosition, direction, LEAN_DISTANCE, LayerMask).Any(hit => !IsOwnCollider(hit) && !IsIgnored(hit));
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
        /// Returns a point close to the top and bottom of the entity, and one for each of its colliders if it has more than one.
        /// <br/>Entities that can't move also get one close to each side except the farthest one, because they often stand in rows that cover their center. Moving entities are narrower than their collider.
        /// </summary>
        private List<Vector3> GetOuterPoints(Entity entity)
        {
            Bounds bounds = GetCentralCollider(entity).bounds;
            Vector3 toTop = new Vector3(0f, bounds.size.y * OUTER_POINT_DISTANCE, 0f);

            List<Vector3> points = new List<Vector3>() { bounds.center + toTop, bounds.center - toTop };
            if (entity.VisionColliders.Count > 1) points.AddRange(entity.VisionColliders.Select(c => c.bounds.center));
            if (entity is not MovingEntity) points.AddRange(HelperFunctions.GetSides().Select(s => bounds.center + Vector3.Scale(GetDirectionVector(s), bounds.size) * OUTER_POINT_DISTANCE).OrderBy(p => (p - EyePosition).sqrMagnitude).Take(3));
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
                if (!e.BlocksVision() || e.Def.IsOnNodeSides || (e.IsInvisibleFor(Entity.Actor) && !Vision.SeesInvisible)) continue;

                foreach (BlockmapNode node in GetOccupiedNodes(e))
                {
                    foreach (WallColumn column in GetWallColumnsNextTo(node.WorldCoordinates))
                    {
                        if (column.IsBlockWall) continue; // Already visible because of the node in front of them
                        if (column.MaxAltitude >= node.BaseAltitude && column.MinAltitude <= GetMaxAltitude(e)) See(column);
                    }
                }
            }
        }

        /// <summary>
        /// Returns all wall columns on the given coordinate and the ones of adjacent coordinates that stand on the shared border.
        /// </summary>
        private List<WallColumn> GetWallColumnsNextTo(Vector2Int worldCoordinates)
        {
            List<WallColumn> columns = GetWallColumns(worldCoordinates);
            foreach (Direction side in HelperFunctions.GetSides())
            {
                Direction oppositeSide = HelperFunctions.GetOppositeDirection(side);
                columns.AddRange(GetWallColumns(HelperFunctions.GetCoordinatesInDirection(worldCoordinates, side)).Where(c => c.Side == oppositeSide));
            }
            return columns;
        }

        #endregion

        #region Rays

        /// <summary>
        /// Shoots a ray from one position towards a point of the target and adds the target to the vision if nothing is in the way.
        /// <br/>Returns what the ray ended at, or null if it reached the point.
        /// </summary>
        private Collider LookAt(object target, Vector3 sourcePosition, Vector3 point) => HandleHits(target, sourcePosition, point, ShootRay(sourcePosition, point));

        private RaycastHit[] ShootRay(Vector3 sourcePosition, Vector3 point) => Physics.RaycastAll(sourcePosition, point - sourcePosition, Vector3.Distance(sourcePosition, point) + RAY_TOLERANCE, LayerMask);

        /// <summary>
        /// Same as ShootRay() from the eyes to many points at once, which is much faster because the work is spread over all CPU cores.
        /// </summary>
        private List<RaycastHit[]> ShootRays(List<Vector3> points)
        {
            // Shoot all rays
            QueryParameters parameters = new QueryParameters(LayerMask);
            NativeArray<RaycastCommand> commands = new NativeArray<RaycastCommand>(points.Count, Allocator.TempJob);
            NativeArray<RaycastHit> results = new NativeArray<RaycastHit>(points.Count * MAX_BATCH_HITS, Allocator.TempJob);
            for (int i = 0; i < points.Count; i++) commands[i] = new RaycastCommand(EyePosition, (points[i] - EyePosition).normalized, parameters, Vector3.Distance(EyePosition, points[i]) + RAY_TOLERANCE);
            RaycastCommand.ScheduleBatch(commands, results, minCommandsPerJob: 16, maxHits: MAX_BATCH_HITS).Complete();

            // Collect the hits of each ray
            List<RaycastHit[]> hits = new List<RaycastHit[]>();
            for (int i = 0; i < points.Count; i++)
            {
                int numHits = 0;
                while (numHits < MAX_BATCH_HITS && results[i * MAX_BATCH_HITS + numHits].colliderEntityId != EntityId.None) numHits++;

                if (numHits == MAX_BATCH_HITS) hits.Add(ShootRay(EyePosition, points[i]));
                else hits.Add(results.GetSubArray(i * MAX_BATCH_HITS, numHits).ToArray());
            }

            commands.Dispose();
            results.Dispose();
            return hits;
        }

        /// <summary>
        /// Goes through everything that was hit by a ray and adds the target to the vision, unless something else blocks the view first.
        /// <br/>Returns what the ray ended at, or null if it reached the point.
        /// </summary>
        private Collider HandleHits(object target, Vector3 sourcePosition, Vector3 point, RaycastHit[] hits)
        {
            if (hits.Length > 1) System.Array.Sort(System.Array.ConvertAll(hits, hit => GetHitDistance(hit, target)), hits);

            foreach (RaycastHit hit in hits)
            {
                bool isTarget = IsTarget(hit, target);
                if (!isTarget && !BlocksVision(hit)) continue;
                if (!isTarget && IsIgnored(hit))
                {
                    if (HasOwnCollider(hit)) continue;
                    return LookBehind(hit, target, sourcePosition, point);
                }

                if (isTarget && target is DynamicNode node && IsHitFromBelow(hit, node)) Vision.AddExploredNode(node);
                else if (isTarget) See(target);

                if (DebugVisionRays) DrawDebugRay(sourcePosition, point, hit.point, isTarget);
                return hit.collider;
            }

            // Nothing in the way, but the ray didn't hit the target either. Entities can have a hole in the middle
            if (target is not BlockmapNode) See(target);

            if (DebugVisionRays) DrawDebugRay(sourcePosition, point, point, isTarget: true);
            return null;
        }

        /// <summary>
        /// Continues a ray behind something that gets ignored. Needed for meshes containing many things, because a ray hits each mesh only once, even if there is something else of it further behind.
        /// </summary>
        private Collider LookBehind(RaycastHit hit, object target, Vector3 sourcePosition, Vector3 point)
        {
            Vector3 direction = (point - sourcePosition).normalized;
            Vector3 newSourcePosition = hit.point + direction * RAY_CONTINUE_OFFSET;
            if (Vector3.Dot(point - newSourcePosition, direction) > 0f) return LookAt(target, newSourcePosition, point);

            // Already reached the point
            if (target is not BlockmapNode) See(target);
            return null;
        }

        /// <summary>
        /// Returns if the thing that was hit can't be in the way because the actor doesn't know about it yet. Only happens in previews.
        /// </summary>
        private bool IsIgnored(RaycastHit hit)
        {
            if (!IsPreview) return false;

            int layer = hit.transform.gameObject.layer;
            if (layer == World.Layer_NodeMesh) return IsUnexplored(World.GetDynamicNodeFromRaycastHit(hit));
            if (layer == World.Layer_WaterMesh) return IsUnexplored(World.GetGroundNode(World.GetWorldCoordinates(hit.point)));
            if (IsWallLayer(layer)) return !World.GetWallColumnFromRaycastHit(hit).Walls.Any(w => w.IsExploredBy(Entity.Actor));
            if (layer == World.Layer_EntityVisionCollider) return !((Entity)hit.transform.GetComponent<WorldObjectCollider>().Object).IsExploredBy(Entity.Actor);
            throw new System.Exception($"Vision ray hit an object on layer {layer}, which is not handled.");
        }
        private bool IsUnexplored(BlockmapNode node) => node != null && !node.IsExploredBy(Entity.Actor);

        private bool IsTarget(RaycastHit hit, object target)
        {
            int layer = hit.transform.gameObject.layer;
            if (target is WaterNode) return layer == World.Layer_WaterMesh && World.GetWaterNode(World.GetWorldCoordinates(hit.point)) == target;
            if (target is DynamicNode node)
            {
                if (layer != World.Layer_NodeMesh) return false;
                Vector3 toCenter = node.MeshCenterWorldPosition - hit.point;
                if (Mathf.Abs(toCenter.x) > 0.51f || Mathf.Abs(toCenter.z) > 0.51f) return false; // On another coordinate
                return World.GetDynamicNodeFromRaycastHit(hit) == node;
            }
            if (target is Entity) return layer == World.Layer_EntityVisionCollider && hit.transform.GetComponent<WorldObjectCollider>().Object == target;
            if (target is WallColumn) return IsWallLayer(layer) && World.GetWallColumnFromRaycastHit(hit) == target;
            throw new System.Exception($"Vision target of type {target.GetType()} is not handled.");
        }

        private bool BlocksVision(RaycastHit hit)
        {
            int layer = hit.transform.gameObject.layer;
            if (layer == World.Layer_NodeMesh || layer == World.Layer_WaterMesh) return true;
            if (IsWallLayer(layer)) return World.GetWallColumnFromRaycastHit(hit).BlocksVision;
            if (layer == World.Layer_EntityVisionCollider)
            {
                Entity entity = (Entity)hit.transform.GetComponent<WorldObjectCollider>().Object;
                return entity != Entity && entity.BlocksVision(); // Look through ourselves
            }
            throw new System.Exception($"Vision ray hit an object on layer {layer}, which is not handled.");
        }

        /// <summary>
        /// Returns if the collider that was hit only belongs to one thing, unlike the meshes that contain all nodes of a chunk.
        /// </summary>
        private bool HasOwnCollider(RaycastHit hit) => hit.transform.TryGetComponent(out WorldObjectCollider _);

        private bool IsWallLayer(int layer) => layer == World.Layer_WallVisionCollider || layer == World.Layer_RemovedWallCollider;

        /// <summary>
        /// Returns if the underside of the node was hit, or its side from a lower position. Then it only gets explored.
        /// </summary>
        private bool IsHitFromBelow(RaycastHit hit, DynamicNode node) => hit.normal.y < -0.01f || (hit.normal.y < 0.01f && EyePosition.y < node.BaseWorldAltitude);

        private bool IsSeen(object target)
        {
            if (target is BlockmapNode node) return Vision.VisibleNodes.Contains(node);
            if (target is Entity e) return Vision.VisibleEntities.Contains(e);
            if (target is WallColumn column) return Vision.VisibleWallColumns.Contains(column);
            throw new System.Exception($"Vision target of type {target.GetType()} is not handled.");
        }

        /// <summary>
        /// Adds the target to the vision, together with everything that belongs to it.
        /// </summary>
        private void See(object target)
        {
            if (target is EntityNode entityNode) See(entityNode.Entity);
            else if (target is BlockmapNode node)
            {
                Vision.AddVisibleNode(node);
                if (node is WaterNode waterNode) Vision.AddVisibleNode(waterNode.GroundNode);
                foreach (Entity nodeEntity in GetEntitiesOn(node).Where(x => x.Def.VisionColliderType == VisionColliderType.NodeBased)) SeeEntity(nodeEntity);
            }
            else if (target is Entity e)
            {
                SeeEntity(e);
                foreach (BlockmapNode n in GetOccupiedNodes(e)) Vision.AddExploredNode(n);
            }
            else if (target is WallColumn column)
            {
                Vision.AddVisibleWallColumn(column);
                foreach (BlockmapNode n in column.ExploredNodes) Vision.AddExploredNode(n);

                // Removed walls are seen together with the column they were part of. In a preview also the other way around, because there they still connect it
                foreach (WallColumn other in GetWallColumns(column.WorldCoordinates))
                {
                    bool canBeSeenTogether = other.IsRemoved || (IsPreview && column.IsRemoved);
                    if (canBeSeenTogether && !IsSeen(other) && column.IsConnectedTo(other)) See(other);
                }
            }
        }

        /// <summary>
        /// Adds the entity to the vision, together with its own nodes and everything on them that is only visible together with its node.
        /// </summary>
        private void SeeEntity(Entity entity)
        {
            Vision.AddVisibleEntity(entity, GetOccupiedNodes(entity));
            foreach (EntityNode node in GetEntityNodes(entity))
            {
                Vision.AddVisibleNode(node);
                foreach (Entity e in GetEntitiesOn(node).Where(x => x.Def.VisionColliderType == VisionColliderType.NodeBased)) SeeEntity(e);
            }
        }

        #endregion

        #region Getters

        // How entities are, or in a preview, how the actor last saw them
        private HashSet<Entity> GetEntitiesOn(BlockmapNode node)
        {
            if (!IsPreview) return node.Entities;

            HashSet<Entity> entities = node.Entities.Where(e => e.IsExploredBy(Entity.Actor) && !OutdatedInfos.ContainsKey(e)).ToHashSet();
            foreach ((Entity e, LastSeenInfo info) in OutdatedInfos) if (info.OccupiedNodes.Contains(node)) entities.Add(e);
            return entities;
        }
        private IEnumerable<BlockmapNode> GetNodes(Vector2Int worldCoordinates)
        {
            List<BlockmapNode> nodes = World.GetNodes(worldCoordinates);
            return RemovedNodes.Count == 0 ? nodes : nodes.Concat(RemovedNodes.Where(n => n.WorldCoordinates == worldCoordinates));
        }
        private List<EntityNode> GetEntityNodes(Entity entity) => OutdatedInfos.TryGetValue(entity, out LastSeenInfo info) ? info.EntityNodes : entity.EntityNodes;
        private HashSet<BlockmapNode> GetOccupiedNodes(Entity entity) => OutdatedInfos.TryGetValue(entity, out LastSeenInfo info) ? info.OccupiedNodes : entity.OccupiedNodes;
        private int GetMaxAltitude(Entity entity) => entity.GetMaxAltitude(OutdatedInfos.TryGetValue(entity, out LastSeenInfo info) ? info.OriginNode : entity.OriginNode);

        /// <summary>
        /// Returns all wall columns on the given coordinate, including removed walls that the actor still knows. If the real vision reaches the place of one, the actor forgets it.
        /// </summary>
        private List<WallColumn> GetWallColumns(Vector2Int worldCoordinates) => World.GetWallColumns(worldCoordinates).Where(c => !c.IsRemoved || c.Walls[0].IsExploredBy(Entity.Actor)).ToList();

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
                    Vector2Int worldCoordinates = OriginNode.WorldCoordinates + new Vector2Int(x, y);
                    if (World.IsInWorld(worldCoordinates)) coordinates.Add(worldCoordinates);
                }
            }
            return coordinates;
        }

        /// <summary>
        /// Returns the vision collider closest to the middle of the entity, whose center is where others look at first.
        /// </summary>
        private Collider GetCentralCollider(Entity entity)
        {
            if (entity.VisionColliders.Count == 1) return entity.VisionColliders[0];

            Bounds bounds = entity.VisionColliders[0].bounds;
            foreach (Collider collider in entity.VisionColliders) bounds.Encapsulate(collider.bounds);
            return entity.VisionColliders.OrderBy(c => (c.bounds.center - bounds.center).sqrMagnitude).First();
        }

        private bool IsInRange(Vector3 position) => (position - EyePosition).sqrMagnitude <= VisionRange * VisionRange;

        private bool IsOwnCollider(RaycastHit hit) => hit.transform.TryGetComponent(out WorldObjectCollider collider) && collider.Object == Entity;

        private Vector3 GetDirectionVector(Direction dir)
        {
            Vector2Int vector = HelperFunctions.GetDirectionVectorInt(dir);
            return new Vector3(vector.x, 0f, vector.y);
        }

        /// <summary>
        /// Returns the distance used to order the hits of a vision ray, so that it's never random what comes first if several things start at the same position.
        /// <br/>Nodes come first (things standing on a node start at the exact same height as the underside of an air node), then the target.
        /// </summary>
        private float GetHitDistance(RaycastHit hit, object target)
        {
            if (hit.transform.gameObject.layer == World.Layer_NodeMesh) return hit.distance - 0.001f;
            if (target is not BlockmapNode && IsTarget(hit, target)) return hit.distance - 0.0005f;
            return hit.distance;
        }

        /// <summary>
        /// Returns the world position at which the "eyes" of the entity are when it stands on the origin node.
        /// </summary>
        private Vector3 GetEyePosition()
        {
            if (Entity.Dimensions.x != 1 || Entity.Dimensions.z != 1) throw new System.Exception("Eye position not yet implemented for entities bigger than 1x1");

            return Entity.GetWorldPosition(OriginNode, Entity.Rotation, Entity.Height, Entity.IsMirrored) + new Vector3(0f, Entity.EyeHeight, 0f);
        }

        #endregion

        #region Debug

        /// <summary>
        /// Draws a ray green if it reached its target, else yellow until it got blocked and red behind it.
        /// </summary>
        private void DrawDebugRay(Vector3 sourcePosition, Vector3 point, Vector3 hitPoint, bool isTarget)
        {
            Debug.DrawRay(sourcePosition, hitPoint - sourcePosition, isTarget ? Color.green : Color.yellow, DEBUG_RAY_DURATION);
            if (!isTarget) Debug.DrawRay(hitPoint, point - hitPoint, Color.red, DEBUG_RAY_DURATION);
        }

        #endregion
    }
}
