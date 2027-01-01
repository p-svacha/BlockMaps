using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// A single mesh of an ObjectModel with its own materials and where it is in the world.
    /// </summary>
    public class ObjectModelPart
    {
        public Mesh Mesh { get; private set; }

        /// <summary>
        /// The materials that the object normally has, one for each submesh.
        /// </summary>
        public Material[] Materials { get; private set; }

        public Matrix4x4 Transform { get; private set; }

        public ObjectModelPart(Mesh mesh, Material[] materials, Matrix4x4 transform)
        {
            Mesh = mesh;
            Materials = materials;
            Transform = transform;
        }
    }
}
