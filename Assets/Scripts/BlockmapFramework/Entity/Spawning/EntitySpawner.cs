using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Collection of static functions used to spawn entities in the world.
    /// </summary>
    public static class EntitySpawner
    {
        /// <summary>
        /// Checks if an entity can be spawned given on a node given the provided spawn properties.
        /// </summary>
        public static bool CanSpawnEntity(EntitySpawnProperties spawnProps, bool inWorldGen, out string failReason)
        {
            failReason = "";

            // Validate spawn properties
            if (spawnProps == null)
            {
                failReason = "Spawn properties are null.";
                return false;
            }
            if (!spawnProps.IsValidated)
            {
                failReason = "Spawn properties are not validated.";
                return false;
            }
            if (!spawnProps.IsResolved)
            {
                failReason = "Spawn properties are not resolved.";
                return false;
            }

            EntityDef def = spawnProps.ResolvedDef;

            // Get which nodes would be occupied when spawning the entity
            HashSet<BlockmapNode> occupiedNodes = spawnProps.ResolvedTargetNode == null ? null : EntityManager.GetOccupiedNodes(spawnProps);

            // Terrain below entity is not fully connected and therefore occupiedNodes is null
            if (occupiedNodes == null)
            {
                failReason = "Ground is not connected";
                return false;
            }

            // Entities that ignore collisions can overlap with everything, just not with an exact copy of themselves
            if (def.IgnoresCollisions && spawnProps.ResolvedTargetNode.Entities.Any(e => e.Def == def && e.OriginNode == spawnProps.ResolvedTargetNode && e.Rotation == spawnProps.ResolvedRotation))
            {
                failReason = "The same is already here";
                return false;
            }

            // Check if the ground is flat enough
            if (def.MaxGroundAltitudeDifference != null && occupiedNodes.Max(n => n.MaxAltitude) - occupiedNodes.Min(n => n.BaseAltitude) > def.MaxGroundAltitudeDifference)
            {
                failReason = def.MaxGroundAltitudeDifference == 0 ? "Not flat" : "Too steep";
                return false;
            }

            // Check if there is space for the nodes of the entity itself
            if (EntityManager.GetEntityNodes(def, spawnProps.World, spawnProps.ResolvedTargetNode, spawnProps.ResolvedRotation, spawnProps.ResolvedMirrored).Any(n => !spawnProps.World.IsSpaceFreeForNode(n.Coordinates, n.Altitude)))
            {
                failReason = "Something is in the way";
                return false;
            }

            // Perform some checks for all nodes that would be occupied when placing the entity on the given node
            foreach (BlockmapNode occupiedNode in occupiedNodes)
            {
                // Recalculate passability (only if called during world generation, else this has been done)
                if (inWorldGen) occupiedNode.RecalculatePassability();

                // Check if the place position is under water
                if (occupiedNode is DynamicNode groundNode && groundNode.IsCenterUnderWater)
                {
                    failReason = "Under water";
                    return false;
                }

                // Check if the place position is on water
                if (occupiedNode is WaterNode && def.WaterBehaviour == WaterBehaviour.Forbidden)
                {
                    failReason = "Can't be placed on water";
                    return false;
                }

                // Check if entity can stand here
                if (occupiedNode.MaxPassableHeight[Direction.None] < spawnProps.ResolvedHeight)
                {
                    failReason = "Not enough headspace";
                    return false;
                }

                // Check if all parts of the node that the entity takes up are free
                foreach (Direction part in HelperFunctions.GetAllDirections9())
                {
                    if (!EntityManager.TakesUp(def, spawnProps.ResolvedTargetNode, spawnProps.ResolvedRotation, spawnProps.ResolvedMirrored, occupiedNodes, occupiedNode, part)) continue;

                    if (!spawnProps.World.IsNodePartFree(occupiedNode, part, spawnProps.ResolvedHeight, spawnProps.ResolvedActor))
                    {
                        failReason = "Something is in the way";
                        return false;
                    }

                    // Entities on node sides need flat ground there
                    if (def.IsOnNodeSides && !def.FollowsGround && !occupiedNode.IsFlat(part))
                    {
                        failReason = "Not flat";
                        return false;
                    }
                }

                // Node is in a zone that doesn't allow entities of this actor
                if (occupiedNode.IsForbiddenFor(spawnProps.ResolvedActor))
                {
                    failReason = "Not allowed in this zone";
                    return false;
                }

                // Node is not one of the allowed nodes
                if (spawnProps.AllowedNodes != null && !spawnProps.AllowedNodes.Contains(occupiedNode))
                {
                    failReason = "Outside of the allowed area";
                    return false;
                }

                // Node has forbidden tag
                if (spawnProps.ForbiddenNodeTags != null)
                {
                    foreach (string tag in occupiedNode.Tags)
                    {
                        if (spawnProps.ForbiddenNodeTags.Contains(tag))
                        {
                            failReason = "Not allowed here";
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Tries spawning an entity give the provided spawn properties.
        /// </summary>
        /// <returns>The spawned entity if successful. Null of not successful.</returns>
        public static Entity TrySpawnEntity(EntitySpawnProperties spawnProps, bool inWorldGen = true, int maxAttempts = 1, bool updateWorld = false, bool debug = false)
        {
            // Validate spawn properties
            if (!spawnProps.Validate(inWorldGen, out string propValidationFailReason))
            {
                if (debug) Log($"Invalid entity spawn properties: {propValidationFailReason}");
                return null;
            }

            // Try to spawn with different resolved attributes until max attempts are reached.
            int numAttempts = 0;
            while (numAttempts++ < maxAttempts)
            {
                spawnProps.Resolve();

                // Check if resolve found a target node
                if(spawnProps.ResolvedTargetNode == null)
                {
                    if (debug) Log($"Failed to spawn entity {spawnProps.ResolvedDef.DefName} in attempt #{numAttempts}: SpawnPositionProperties didn't find a valid ResolvedTargetNode in Resolve().");
                    continue;
                }

                // >>> Post-spawn-checks: If failed, just keep trying with new attributes
                if (!CanSpawnEntity(spawnProps, inWorldGen, out string canSpawnFailReason))
                {
                    if (debug) Log($"Failed to spawn entity {spawnProps.ResolvedDef.DefName} on {spawnProps.ResolvedTargetNode} in attempt #{numAttempts}: {canSpawnFailReason}");
                    continue;
                }

                // CanSpawn successful => spawn entity
                Entity spawnedEntity = spawnProps.World.SpawnEntity(spawnProps);

                // >>> Post-spawn-checks: If failed, remove the entity again and keep trying with new attributes

                // Check if required roaming area is fulfilled
                if (spawnProps.RequiredRoamingArea > 0 && !Pathfinder.HasRoamingArea(spawnProps.ResolvedTargetNode, spawnProps.RequiredRoamingArea, (MovingEntity)spawnedEntity))
                {
                    if (debug) Log($"Failed to spawn entity {spawnProps.ResolvedDef.DefName} on {spawnProps.ResolvedTargetNode} in attempt #{numAttempts}: Required roaming area not fulfilled");
                    spawnProps.World.RemoveEntity(spawnedEntity, updateWorld: false);
                    continue;
                }

                // >>> All checks successful. Entity is successfully placed
                if (spawnedEntity == null) throw new System.Exception("All checks successfully passed through but entity still did not get spawned in world.SpawnEntity. This should never happen.");

                // Update world
                if (updateWorld) spawnProps.World.UpdateWorldSystems(spawnedEntity);

                // Return
                return spawnedEntity;
            }

            // Reached max attempts
            if (debug) Log($"Could not spawn {spawnProps.ResolvedDef.DefName} after {maxAttempts} attempts.");
            return null;
        }

        #region Private
        private static void Log(string message)
        {
            Debug.Log($"[EntitySpawner] {message}");
        }

        #endregion
    }
}
