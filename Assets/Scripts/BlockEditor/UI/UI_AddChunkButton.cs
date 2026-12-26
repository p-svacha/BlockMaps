using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WorldEditor
{
    /// <summary>
    /// Button that is displayed at the position of a not yet existing chunk, used to extend the world with that chunk.
    /// </summary>
    public class UI_AddChunkButton : MonoBehaviour
    {
        private World World;
        private Vector3 TargetWorldPosition;

        [Header("Elements")]
        public Button Button;
        public Image Image;

        public void Init(World world, Vector2Int chunkCoordinates, System.Action<Vector2Int> onClick)
        {
            World = world;

            // Center of the chunk
            float worldX = (chunkCoordinates.x + 0.5f) * World.ChunkSize;
            float worldZ = (chunkCoordinates.y + 0.5f) * World.ChunkSize;
            TargetWorldPosition = new Vector3(worldX, World.FLAT_GROUND_ALTITUDE * World.NodeHeight, worldZ);

            Button.onClick.AddListener(() => onClick(chunkCoordinates));
            UpdatePosition();
        }

        private void Update()
        {
            UpdatePosition();
        }

        private void UpdatePosition()
        {
            Vector3 screenPosition = World.Camera.Camera.WorldToScreenPoint(TargetWorldPosition);
            Image.enabled = screenPosition.z > 0f; // Hide when behind camera
            transform.position = new Vector3(screenPosition.x, screenPosition.y, 0f);
        }
    }
}
