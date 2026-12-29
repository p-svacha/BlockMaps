using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// The circle on the ground around a selected entity.
    /// <br/>It is drawn on a copy of the surfaces of all nodes that the entity stands on or can directly walk to, so it follows their shape and never appears on anything else.
    /// </summary>
    public class SelectionIndicator : MonoBehaviour
    {
        private Entity Entity;
        private MeshRenderer Renderer;
        private MaterialPropertyBlock MaterialPropertyBlock;

        // What the current mesh was made from
        private List<BlockmapNode> DrawnNodes = new List<BlockmapNode>();
        private List<Transition> DrawnTransitions = new List<Transition>();

        public void Init(Entity entity)
        {
            Entity = entity;
            Renderer = gameObject.AddComponent<MeshRenderer>();
            MaterialPropertyBlock = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            Renderer.enabled = Entity.IsInWorld && Entity.MeshRenderer.enabled;
            if (!Renderer.enabled) return;

            UpdateMesh();

            // Move the circle to the entity
            MaterialPropertyBlock.SetVector("_Center", Entity.MeshObject.transform.position);
            Renderer.SetPropertyBlock(MaterialPropertyBlock);
        }

        /// <summary>
        /// Redraws the mesh if the nodes below the entity are not the same anymore. Transitions are created again when the terrain changes, so they are compared too.
        /// </summary>
        private void UpdateMesh()
        {
            List<Transition> transitions = Entity.OccupiedNodes.SelectMany(n => n.WalkTransitions.Values).ToList();
            List<BlockmapNode> nodes = Entity.OccupiedNodes.Concat(transitions.Select(t => t.To)).Distinct().Where(n => n.GetVisibility(Entity.World.ActiveVisionActor) != VisibilityType.Unrevealed).ToList();
            if (nodes.SequenceEqual(DrawnNodes) && transitions.SequenceEqual(DrawnTransitions)) return;

            DrawnNodes = nodes;
            DrawnTransitions = transitions;

            MeshBuilder meshBuilder = new MeshBuilder(gameObject);
            foreach (BlockmapNode node in nodes)
            {
                int firstVertex = meshBuilder.Vertices.Count;
                if (node is WaterNode waterNode) WaterMeshGenerator.BuildWaterMeshForSingleNode(meshBuilder, waterNode);
                else node.DrawSurface(meshBuilder);

                // Nodes are drawn at their position within the chunk
                Vector2Int chunkOffset = node.WorldCoordinates - node.LocalCoordinates;
                for (int i = firstVertex; i < meshBuilder.Vertices.Count; i++) meshBuilder.Vertices[i].Position += new Vector3(chunkOffset.x, 0f, chunkOffset.y);
            }
            meshBuilder.ApplyMesh(addCollider: false, applyMaterials: false, castShadows: false);

            // Only the circle is drawn, no matter what surface it is
            Material material = MaterialManager.LoadMaterial("Materials/Special/SelectionIndicatorMat");
            Renderer.sharedMaterials = Enumerable.Repeat(material, GetComponent<MeshFilter>().sharedMesh.subMeshCount).ToArray();
        }
    }
}
