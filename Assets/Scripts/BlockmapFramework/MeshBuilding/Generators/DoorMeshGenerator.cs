using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Generates the mesh of a door. Its origin is at the hinge, so that it can be turned to open it.
    /// </summary>
    public static class DoorMeshGenerator
    {
        private const float DOOR_WIDTH = 0.05f;
        private const float DOOR_MARGIN = 0.01f; // Distance to the edges of the node, so that no face is at the same place as one of a wall (z-fighting)
        public const float OPEN_OFFSET = WallMeshGenerator.WallWidth + 0.04f; // An open door stands in front of a wall on that side, including the handle

        private const float HANDLE_Y_ABSOLUTE = 1f;
        private const float MIN_HANDLE_MARGIN_TOP = 0.2f;
        private const float HANDLE_MARGIN_X = 0.1f;
        private const float HANDLE_SIZE = 0.1f;

        public static void GenerateDoorMesh(MeshBuilder meshBuilder, int height, bool isMirrored, bool isPreview)
        {
            int doorSubmesh = meshBuilder.GetSubmesh(isPreview ? MaterialManager.BuildPreviewMaterial : MaterialManager.LoadMaterial("Materials/Special/DoorMaterial"));
            int handleSubmesh = meshBuilder.GetSubmesh(MaterialManager.LoadMaterial("Materials/Special/LadderMaterial"));

            // Anchor point (needed for correct door rotation)
            float anchorPointOffsetX = DOOR_WIDTH / 2f;
            float anchorPointOffsetY = DOOR_WIDTH / 2f;
            Vector2 anchorPoint;
            if (isMirrored) anchorPoint = new Vector2(-(1f - anchorPointOffsetX), -anchorPointOffsetY);
            else anchorPoint = new Vector2(-anchorPointOffsetX, -anchorPointOffsetY);

            // Door
            float doorHeight = height * World.NodeHeight;
            Vector3 pos = new Vector3(anchorPoint.x + DOOR_MARGIN, 0f, anchorPoint.y + DOOR_MARGIN);
            Vector3 dim = new Vector3(1f - 2f * DOOR_MARGIN, doorHeight, DOOR_WIDTH);
            meshBuilder.BuildCube(doorSubmesh, pos, dim);

            // Handle
            float handleX = isMirrored ? HANDLE_MARGIN_X : (1f - HANDLE_MARGIN_X - HANDLE_SIZE);
            float handleY = (doorHeight < (HANDLE_Y_ABSOLUTE + MIN_HANDLE_MARGIN_TOP) ? doorHeight - MIN_HANDLE_MARGIN_TOP : HANDLE_Y_ABSOLUTE);
            Vector3 handle_pos = new Vector3(handleX + anchorPoint.x, handleY, (-(HANDLE_SIZE - DOOR_WIDTH) / 2) + anchorPoint.y + DOOR_MARGIN);
            Vector3 handle_dim = new Vector3(HANDLE_SIZE, HANDLE_SIZE, HANDLE_SIZE);
            meshBuilder.BuildCube(handleSubmesh, handle_pos, handle_dim);
        }

        public static Vector3 GetWorldPosition(EntityDef def, World world, BlockmapNode originNode, Direction rotation, int height, bool isMirrored)
        {
            if (def.Dimensions.x != 1 || def.Dimensions.z != 1) throw new System.Exception("GetWorldPosition not yet implemented for doors that are not 1x1.");

            Vector3 basePosition = originNode.MeshCenterWorldPosition;
            float worldY = World.NodeHeight * originNode.GetMinAltitude(rotation);

            Vector3 offsetPosition = basePosition + GetWorldPositionOffset(rotation, isMirrored);
            return new Vector3(offsetPosition.x, worldY, offsetPosition.z);
        }

        public static Vector3 GetWorldPositionOffset(Direction rotation, bool isMirrored)
        {
            float offsetValue = 0.5f - (DOOR_WIDTH / 2f);

            if (isMirrored)
            {
                return rotation switch
                {
                    Direction.S => new Vector3(offsetValue, 0f, -offsetValue),
                    Direction.E => new Vector3(offsetValue, 0f, offsetValue),
                    Direction.N => new Vector3(-offsetValue, 0f, offsetValue),
                    Direction.W => new Vector3(-offsetValue, 0f, -offsetValue),
                    _ => throw new System.Exception("Direction not handled")
                };
            }

            else
            {
                return rotation switch
                {
                    Direction.S => new Vector3(-offsetValue, 0f, -offsetValue),
                    Direction.E => new Vector3(offsetValue, 0f, -offsetValue),
                    Direction.N => new Vector3(offsetValue, 0f, offsetValue),
                    Direction.W => new Vector3(-offsetValue, 0f, offsetValue),
                    _ => throw new System.Exception("Direction not handled")
                };
            }
        }
    }
}
