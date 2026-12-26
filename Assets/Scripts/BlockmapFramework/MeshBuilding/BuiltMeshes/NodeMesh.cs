using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Represents the mesh of a node layer of a single chunk. Layer 0 contains all ground nodes, layer 1 the first node above ground on each coordinate, and so on.
    /// <br/> Contains a maximum of 1 node per coordinate.
    /// </summary>
    public class NodeMesh : ChunkMesh
    {
        public int Layer { get; private set; }

        /// <summary>
        /// Adjacent nodes within a layer can be on completely different altitudes, so they must not affect each other. Ground is excluded because cliffs belong to the nodes on both sides.
        /// </summary>
        protected override bool UseExactTileVisibility => Layer > 0;

        private Dictionary<SurfaceDef, int> SurfaceArrayIndices = new Dictionary<SurfaceDef, int>();

        // Performance Profilers
        static readonly ProfilerMarker pm_DrawNodes = new ProfilerMarker("DrawNodesMeshes");
        static readonly ProfilerMarker pm_ApplyMesh = new ProfilerMarker("ApplyMesh");
        static readonly ProfilerMarker pm_NodeIteration = new ProfilerMarker("NodeIteration");
        static readonly ProfilerMarker pm_GetBlendNode = new ProfilerMarker("GetBlendNode");
        static readonly ProfilerMarker pm_PassSurfaceDataArraysToShader = new ProfilerMarker("PassSurfaceDataArraysToShader");

        public void Init(Chunk chunk, int layer)
        {
            OnInit(chunk);

            Layer = layer;
            gameObject.layer = chunk.World.Layer_NodeMesh;
        }

        public void Draw()
        {
            MeshBuilder meshBuilder = new MeshBuilder(gameObject);

            // Draw each node on the mesh builder
            pm_DrawNodes.Begin();
            for (int x = 0; x < Chunk.Size; x++)
            {
                for (int y = 0; y < Chunk.Size; y++)
                {
                    DynamicNode node = GetNode(new Vector2Int(x, y));
                    if (node == null) continue;

                    node.DrawSurface(meshBuilder);
                    if (node.IsGround) node.DrawSides(meshBuilder);
                    node.SetMesh(this);
                }
            }
            pm_DrawNodes.End();

            pm_ApplyMesh.Begin();
            meshBuilder.ApplyMesh();
            OnMeshApplied();
            pm_ApplyMesh.End();
        }

        public override void OnMeshApplied()
        {
            base.OnMeshApplied();
            PassShaderValues();
        }

        private void PassShaderValues()
        {
            // Check if any node in this mesh uses the blending-capable SurfaceMaterial
            Material surfaceMaterial = GetComponent<MeshRenderer>().materials.FirstOrDefault(x => x.shader.name == "Custom/SurfaceShader");
            if (surfaceMaterial == null) return;

            // Clear dictionary that stores which surfaces correspond to which array indices in the surface shader arrays
            SurfaceArrayIndices.Clear();

            // Set surface values for surface materials (textures per node and blending)
            List<float> surfaceArray = new List<float>();
            Dictionary<Direction, List<float>> surfaceBlendArrays = new Dictionary<Direction, List<float>>();
            foreach (Direction dir in HelperFunctions.GetAllDirections8()) surfaceBlendArrays.Add(dir, new List<float>());

            pm_NodeIteration.Begin();
            for (int x = 0; x < Chunk.Size; x++)
            {
                for (int y = 0; y < Chunk.Size; y++)
                {
                    // Get node
                    BlockmapNode node = GetNode(new Vector2Int(x, y));

                    // Base surface
                    int surfaceArrayIndex = node == null ? -1 : MaterialManager.GetBlendableSurfaceShaderIndexFor(node.SurfaceDef);
                    surfaceArray.Add(surfaceArrayIndex);

                    // Blend for each direction
                    foreach (Direction dir in HelperFunctions.GetAllDirections8())
                    {
                        pm_GetBlendNode.Begin();
                        if (node == null) surfaceBlendArrays[dir].Add(-1);
                        else
                        {
                            SurfaceDef blendSurface = GetBlendSurface(node, dir);
                            surfaceBlendArrays[dir].Add(MaterialManager.GetBlendableSurfaceShaderIndexFor(blendSurface));
                        }
                        pm_GetBlendNode.End();
                    }
                }
            }
            pm_NodeIteration.End();

            // Set blend values for surface material only
            pm_PassSurfaceDataArraysToShader.Begin();
            surfaceMaterial.SetFloatArray("_TileSurfaces", surfaceArray);
            surfaceMaterial.SetFloatArray("_TileBlend_W", surfaceBlendArrays[Direction.W]);
            surfaceMaterial.SetFloatArray("_TileBlend_E", surfaceBlendArrays[Direction.E]);
            surfaceMaterial.SetFloatArray("_TileBlend_N", surfaceBlendArrays[Direction.N]);
            surfaceMaterial.SetFloatArray("_TileBlend_S", surfaceBlendArrays[Direction.S]);
            surfaceMaterial.SetFloatArray("_TileBlend_NW", surfaceBlendArrays[Direction.NW]);
            surfaceMaterial.SetFloatArray("_TileBlend_NE", surfaceBlendArrays[Direction.NE]);
            surfaceMaterial.SetFloatArray("_TileBlend_SE", surfaceBlendArrays[Direction.SE]);
            surfaceMaterial.SetFloatArray("_TileBlend_SW", surfaceBlendArrays[Direction.SW]);
            pm_PassSurfaceDataArraysToShader.End();
        }

        /// <summary>
        /// Returns the surface that should be blended into the given source node from the adjacent node in the given direction.
        /// <br/>Returns the source nodes own surface if no blending should be done.
        /// </summary>
        private SurfaceDef GetBlendSurface(BlockmapNode sourceNode, Direction dir)
        {
            if (sourceNode == null) return sourceNode.SurfaceDef;
            if (sourceNode.SurfaceDef.RenderProperties.Type != SurfaceRenderType.Default_Blend) return sourceNode.SurfaceDef; // No blend on this node

            List<BlockmapNode> adjacentNodes = World.GetAdjacentNodes(sourceNode.WorldCoordinates, dir);
            foreach (BlockmapNode adjNode in adjacentNodes)
            {
                if (!World.DoAdjacentHeightsMatch(sourceNode, adjNode, dir)) continue; // Nodes are not seamlessly adjacent
                if (adjNode.SurfaceDef.RenderProperties.Type != SurfaceRenderType.Default_Blend) continue; // No blend on adjacent node

                return adjNode.SurfaceDef;
            }
            return sourceNode.SurfaceDef;
        }

        public override void SetVisibility(Actor activeVisionActor)
        {
            // Define visibility array, for each world coordinate (including all world coordinates of chunk):
            // 0 = not rendered
            // 1 = fog of war (tinted / sometimes transparent)
            // 2 = visible
            List<float> visibilityArray = new List<float>();
            for (int x = -1; x <= Chunk.Size; x++)
            {
                for (int y = -1; y <= Chunk.Size; y++)
                {
                    DynamicNode node = World.GetDynamicNode(Chunk.GetWorldCoordinates(new Vector2Int(x, y)), Layer);
                    VisibilityType nodeVisibility = node == null ? VisibilityType.Unrevealed : node.GetVisibility(activeVisionActor);

                    int visibility = 0;
                    if (nodeVisibility == VisibilityType.Visible) visibility = 2;
                    else if (nodeVisibility == VisibilityType.FogOfWar) visibility = 1;

                    visibilityArray.Add(visibility);
                }
            }

            // Pass to shader
            SetShaderVisibilityData(visibilityArray);
        }

        private DynamicNode GetNode(Vector2Int localCoordinates) => Chunk.GetDynamicNode(localCoordinates, Layer);
    }
}
