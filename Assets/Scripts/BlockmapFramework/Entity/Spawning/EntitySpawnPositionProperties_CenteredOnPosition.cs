using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Tries spawning the entity so that the center of its footprint is as close as possible to a world position on the provided node.
    /// <br/>The footprint always includes the provided node. Used when placing entities with the mouse.
    /// </summary>
    public class EntitySpawnPositionProperties_CenteredOnPosition : EntitySpawnPositionProperties
    {
        private BlockmapNode Node;
        private Vector3 Position;

        public EntitySpawnPositionProperties_CenteredOnPosition(BlockmapNode node, Vector3 position)
        {
            Node = node;
            Position = position;
        }

        /// <summary>
        /// Returns null if the origin node can't be reached from the provided node without height gaps.
        /// </summary>
        public override BlockmapNode GetNewTargetNode(EntitySpawnProperties spawnProps)
        {
            Vector2Int originCoordinates = GetOriginCoordinates(spawnProps);
            BlockmapNode originNode = Node;

            // Go south first and then west, because these are the connections that also get checked when getting the occupied nodes
            while (originNode != null && originNode.WorldCoordinates.y > originCoordinates.y) originNode = GetConnectedNode(spawnProps.World, originNode, Direction.S);
            while (originNode != null && originNode.WorldCoordinates.x > originCoordinates.x) originNode = GetConnectedNode(spawnProps.World, originNode, Direction.W);

            return originNode;
        }

        /// <summary>
        /// Returns the center of the footprint on the altitude of the provided node, which also exists if there is no valid target node.
        /// </summary>
        public Vector3 GetFootprintCenter(EntitySpawnProperties spawnProps)
        {
            Vector2Int originCoordinates = GetOriginCoordinates(spawnProps);
            Vector3Int dimensions = EntityManager.GetTranslatedDimensions(spawnProps.ResolvedDef, spawnProps.ResolvedRotation, spawnProps.CustomHeight);
            return new Vector3(originCoordinates.x + dimensions.x * 0.5f, Node.BaseWorldAltitude, originCoordinates.y + dimensions.z * 0.5f);
        }

        private Vector2Int GetOriginCoordinates(EntitySpawnProperties spawnProps)
        {
            Vector3Int dimensions = EntityManager.GetTranslatedDimensions(spawnProps.ResolvedDef, spawnProps.ResolvedRotation, spawnProps.CustomHeight);
            int x = GetOriginCoordinate(Position.x, dimensions.x, Node.WorldCoordinates.x);
            int y = GetOriginCoordinate(Position.z, dimensions.z, Node.WorldCoordinates.y);
            return new Vector2Int(x, y);
        }

        private int GetOriginCoordinate(float centerPosition, int size, int nodeCoordinate)
        {
            int originCoordinate = Mathf.FloorToInt(centerPosition - size * 0.5f + 0.5f);
            return Mathf.Clamp(originCoordinate, nodeCoordinate - size + 1, nodeCoordinate); // The position can be exactly on the border of the node
        }

        private BlockmapNode GetConnectedNode(World world, BlockmapNode node, Direction dir)
        {
            Vector2Int coordinates = HelperFunctions.GetCoordinatesInDirection(node.WorldCoordinates, dir);
            return world.GetNodes(coordinates).Find(n => world.DoAdjacentHeightsMatch(node, n, dir));
        }
    }
}
