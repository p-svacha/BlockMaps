using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Represents one mesh within a chunk that is used to render multiple instances of the same object type in one object. (i.e. nodes, walls, procedural entities)
    /// </summary>
    public abstract class ChunkMesh : MonoBehaviour
    {
        protected World World { get; private set; }
        protected Chunk Chunk { get; private set; }

        /// <summary>
        /// Used for drawing multiple objects with the same material but different properties in a performant way.
        /// </summary>
        private MaterialPropertyBlock MaterialPropertyBlock;

        public MeshRenderer Renderer { get; private set; }
        private float[] MultiOverlayColorIndices;
        private float[] TileVisibility;

        protected void OnInit(Chunk chunk)
        {
            Chunk = chunk;
            World = chunk.World;
            transform.SetParent(chunk.ChunkObject.transform);
            transform.localPosition = Vector3.zero;

            MultiOverlayColorIndices = new float[256];
            for (int i = 0; i < MultiOverlayColorIndices.Length; i++) MultiOverlayColorIndices[i] = -1;
            TileVisibility = new float[(chunk.Size + 2) * (chunk.Size + 2)];
        }

        public virtual void OnMeshApplied()
        {
            Renderer = GetComponent<MeshRenderer>();
            if (MaterialPropertyBlock == null) MaterialPropertyBlock = new MaterialPropertyBlock();
            Renderer.GetPropertyBlock(MaterialPropertyBlock);
            SetChunkShaderValues();
            Renderer.SetPropertyBlock(MaterialPropertyBlock);
        }

        /// <summary>
        /// Shows, hides or darkens (fog of war) everything in this mesh according to the vision of the given actor.
        /// </summary>
        public abstract void SetVisibility(Actor activeVisionActor);

        /// <summary>
        /// Passes the visibility of all coordinates on the chunk and right next to it to the shader. The function returns the visibility of a world coordinate.
        /// </summary>
        protected void SetTileVisibility(System.Func<Vector2Int, VisibilityType> getVisibility)
        {
            int index = 0;
            for (int x = -1; x <= Chunk.Size; x++)
            {
                for (int y = -1; y <= Chunk.Size; y++)
                {
                    TileVisibility[index] = (int)getVisibility(Chunk.GetWorldCoordinates(new Vector2Int(x, y))); // The shader uses the values of the enum
                    index++;
                }
            }

            Renderer.GetPropertyBlock(MaterialPropertyBlock);

            MaterialPropertyBlock.SetVectorArray("_PlayerColors", World.GetAllActors().Select(x => HelperFunctions.ColorToVec4(x.Color)).ToArray());
            MaterialPropertyBlock.SetFloat("_FullVisibility", 0);
            MaterialPropertyBlock.SetFloatArray("_TileVisibility", TileVisibility);

            Renderer.SetPropertyBlock(MaterialPropertyBlock);
        }

        /// <summary>
        /// Returns the best visibility of all nodes on the given coordinate and altitude.
        /// </summary>
        protected VisibilityType GetVisibilityOnAltitude(Vector2Int worldCoordinates, int altitude, Actor activeVisionActor)
        {
            VisibilityType visibility = VisibilityType.Unrevealed;
            foreach (BlockmapNode node in World.GetNodes(worldCoordinates))
            {
                if (node.BaseAltitude != altitude) continue;

                VisibilityType nodeVisibility = node.GetVisibility(activeVisionActor);
                if (nodeVisibility > visibility) visibility = nodeVisibility;
            }
            return visibility;
        }

        public void ShowTextures(bool show)
        {
            Renderer.GetPropertyBlock(MaterialPropertyBlock);
            MaterialPropertyBlock.SetFloat("_UseTextures", show ? 1 : 0);
            Renderer.SetPropertyBlock(MaterialPropertyBlock);
        }
        public void ShowGrid(bool show)
        {
            Renderer.GetPropertyBlock(MaterialPropertyBlock);
            MaterialPropertyBlock.SetFloat("_ShowGrid", show ? 1 : 0);
            Renderer.SetPropertyBlock(MaterialPropertyBlock);
        }
        public void ShowTileBlending(bool show)
        {
            Renderer.GetPropertyBlock(MaterialPropertyBlock);
            MaterialPropertyBlock.SetFloat("_BlendThreshhold", show ? 0.4f : 0);
            Renderer.SetPropertyBlock(MaterialPropertyBlock);
        }

        public void ShowOverlay(bool show)
        {
            Renderer.GetPropertyBlock(MaterialPropertyBlock);
            MaterialPropertyBlock.SetFloat("_ShowTileOverlay", show ? 1 : 0);
            Renderer.SetPropertyBlock(MaterialPropertyBlock);
        }
        public void ShowZoneBorders(float[] zoneBorderArray, float[] zoneBorderColors)
        {
            Renderer.GetPropertyBlock(MaterialPropertyBlock);
            MaterialPropertyBlock.SetFloatArray("_ZoneBorders", zoneBorderArray);
            MaterialPropertyBlock.SetFloatArray("_ZoneBorderColors", zoneBorderColors);
            Renderer.SetPropertyBlock(MaterialPropertyBlock);
        }

        public void ShowOverlay(Vector2Int localCoordinates, Texture2D texture, Color color, int size)
        {
            ShowOverlay(true);

            Renderer.GetPropertyBlock(MaterialPropertyBlock);

            MaterialPropertyBlock.SetTexture("_TileOverlayTex", texture);
            MaterialPropertyBlock.SetFloat("_TileOverlayX", localCoordinates.x);
            MaterialPropertyBlock.SetFloat("_TileOverlayY", localCoordinates.y);
            MaterialPropertyBlock.SetFloat("_TileOverlaySize", size);
            MaterialPropertyBlock.SetColor("_TileOverlayColor", color);

            Renderer.SetPropertyBlock(MaterialPropertyBlock);
        }

        public void SetMultiOverlayTexture(Texture2D texture)
        {
            Renderer.GetPropertyBlock(MaterialPropertyBlock);
            MaterialPropertyBlock.SetTexture("_MultiOverlayTex", texture);
            Renderer.SetPropertyBlock(MaterialPropertyBlock);
        }

        public void ShowMultiOverlayOnNode(Vector2Int localCoordinates, MultiOverlayColor color)
        {
            int index = localCoordinates.x * 16 + localCoordinates.y;
            MultiOverlayColorIndices[index] = (int)color;

            Renderer.GetPropertyBlock(MaterialPropertyBlock);
            MaterialPropertyBlock.SetFloatArray("_MultiOverlayColorIndices", MultiOverlayColorIndices);
            Renderer.SetPropertyBlock(MaterialPropertyBlock);
        }
        public void HideMultiOverlayOnNode(Vector2Int localCoordinates)
        {
            MultiOverlayColorIndices[localCoordinates.x * 16 + localCoordinates.y] = -1;

            Renderer.GetPropertyBlock(MaterialPropertyBlock);
            MaterialPropertyBlock.SetFloatArray("_MultiOverlayColorIndices", MultiOverlayColorIndices);
            Renderer.SetPropertyBlock(MaterialPropertyBlock);
        }

        /// <summary>
        /// Passes all static (and initial) data from the chunk to all shaders of this mesh.
        /// </summary>
        public void SetChunkShaderValues()
        {
            List<Color> multiOverlayColors = new List<Color>() { Color.white, Color.green, Color.yellow }; // Needs to match enum MultiOverlayColor

            Renderer.GetPropertyBlock(MaterialPropertyBlock);

            // Static values
            MaterialPropertyBlock.SetFloat("_ChunkSize", Chunk.Size);
            MaterialPropertyBlock.SetFloat("_ChunkCoordinatesX", Chunk.Coordinates.x);
            MaterialPropertyBlock.SetFloat("_ChunkCoordinatesY", Chunk.Coordinates.y);
            MaterialPropertyBlock.SetVectorArray("_MultiOverlayColors", multiOverlayColors.Select(x => HelperFunctions.ColorToVec4(x)).ToArray()); 

            // Initial values
            MaterialPropertyBlock.SetFloatArray("_MultiOverlayColorIndices", MultiOverlayColorIndices);

            Renderer.SetPropertyBlock(MaterialPropertyBlock);
        }
    }

    public enum MultiOverlayColor
    {
        White = 0,
        Green = 1,
        Yellow = 2
    }
}
