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
        private float[] TileVisibility;

        protected void OnInit(Chunk chunk)
        {
            Chunk = chunk;
            World = chunk.World;
            transform.SetParent(chunk.ChunkObject.transform);
            transform.localPosition = Vector3.zero;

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

        public void ShowZoneBorders(float[] zoneBorderArray, float[] zoneBorderColors)
        {
            Renderer.GetPropertyBlock(MaterialPropertyBlock);
            MaterialPropertyBlock.SetFloatArray("_ZoneBorders", zoneBorderArray);
            MaterialPropertyBlock.SetFloatArray("_ZoneBorderColors", zoneBorderColors);
            Renderer.SetPropertyBlock(MaterialPropertyBlock);
        }

        /// <summary>
        /// Passes all static data from the chunk to all shaders of this mesh.
        /// </summary>
        public void SetChunkShaderValues()
        {
            Renderer.GetPropertyBlock(MaterialPropertyBlock);

            MaterialPropertyBlock.SetFloat("_ChunkSize", Chunk.Size);
            MaterialPropertyBlock.SetFloat("_ChunkCoordinatesX", Chunk.Coordinates.x);
            MaterialPropertyBlock.SetFloat("_ChunkCoordinatesY", Chunk.Coordinates.y);

            Renderer.SetPropertyBlock(MaterialPropertyBlock);
        }
    }
}
