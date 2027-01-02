using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// Draws a texture on the surfaces of nodes, for example to highlight them.
    /// <br/>It is drawn on a copy of the surfaces, so it follows their shape and never appears on anything else.
    /// <br/>Everything that shows an overlay has its own instance and draws it once per frame for as long as it should be visible.
    /// </summary>
    public class NodeOverlay
    {
        private Material Material;
        private Mesh Mesh;

        // What the current mesh was made from
        private List<BlockmapNode> DrawnNodes = new();
        private int DrawnNodeVersion;

        /// <param name="isOnTop">If true, it is drawn over other overlays on the same nodes.</param>
        public NodeOverlay(bool isOnTop = false)
        {
            Material = isOnTop ? MaterialManager.TopNodeOverlayMaterial : MaterialManager.NodeOverlayMaterial;
        }

        #region Draw

        /// <summary>
        /// Draws the texture on all given nodes for this frame. Nodes that are not shown right now are skipped.
        /// </summary>
        /// <param name="area">If set, the texture is drawn once over this area (in world coordinates) instead of once per node. Only the parts that are on the given nodes are visible.</param>
        public void Draw(IEnumerable<BlockmapNode> nodes, Texture2D texture, Color color, Rect? area = null)
        {
            UpdateMesh(nodes);
            if (Mesh == null) return;

            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            properties.SetTexture("_MainTex", texture);
            properties.SetColor("_Color", color);
            properties.SetFloat("_IsRepeated", area == null ? 1 : 0);
            if (area != null) properties.SetVector("_Area", new Vector4(area.Value.x, area.Value.y, area.Value.width, area.Value.height));

            for (int i = 0; i < Mesh.subMeshCount; i++)
                Graphics.DrawMesh(Mesh, Matrix4x4.identity, Material, layer: 0, camera: null, submeshIndex: i, properties, castShadows: false, receiveShadows: false);
        }

        /// <summary>
        /// Draws the texture on a single node for this frame.
        /// </summary>
        public void Draw(BlockmapNode node, Texture2D texture, Color color) => Draw(new List<BlockmapNode>() { node }, texture, color);

        /// <summary>
        /// Creates the mesh again if the shown nodes or their surfaces are not the same anymore.
        /// </summary>
        private void UpdateMesh(IEnumerable<BlockmapNode> nodes)
        {
            List<BlockmapNode> shownNodes = nodes.Concat(nodes.OfType<DynamicNode>().Where(n => n.WaterNode != null).Select(n => n.WaterNode)) // Also draw on the water that covers a node
                .Distinct().Where(n => n.GetVisibility(n.World.ActiveVisionActor) != VisibilityType.Unrevealed).ToList();
            int nodeVersion = shownNodes.Count == 0 ? 0 : shownNodes[0].World.NodeVersion;
            if (nodeVersion == DrawnNodeVersion && shownNodes.SequenceEqual(DrawnNodes)) return;

            Clear();
            if (shownNodes.Count == 0) return;

            DrawnNodes = shownNodes;
            DrawnNodeVersion = nodeVersion;

            MeshBuilder meshBuilder = new MeshBuilder();
            foreach (BlockmapNode node in shownNodes)
            {
                int firstVertex = meshBuilder.Vertices.Count;
                if (node is WaterNode waterNode) WaterMeshGenerator.BuildWaterMeshForSingleNode(meshBuilder, waterNode);
                else if (node.SurfaceDef.RenderProperties.Type == SurfaceRenderType.NoRender) NodeMeshGenerator.DrawDefaultNodeSurface(node, meshBuilder, Material, height: 0f);
                else node.DrawSurface(meshBuilder);

                // Nodes are drawn at their position within the chunk
                for (int i = firstVertex; i < meshBuilder.Vertices.Count; i++) meshBuilder.Vertices[i].Position += node.Chunk.WorldPosition;
            }
            Mesh = meshBuilder.BuildMesh();
        }

        /// <summary>
        /// Removes the mesh, which doesn't get destroyed by Unity on its own. Needs to be called when the overlay is no longer used.
        /// </summary>
        public void Clear()
        {
            Object.Destroy(Mesh);
            Mesh = null;
            DrawnNodes = new List<BlockmapNode>();
            DrawnNodeVersion = 0;
        }

        #endregion
    }
}
