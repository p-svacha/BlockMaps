using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// A single piece of a ShatterEffect. Flies through the air, lands on the ground and then shrinks until it's gone.
    /// <br/>Has its own simple movement instead of Unity physics, so it can never touch or block anything.
    /// </summary>
    public class ShatterPiece
    {
        private const float GRAVITY = 9.81f;
        private const float BOUNCE = 0.3f; // How much speed is left after hitting the ground
        private const float MIN_BOUNCE_SPEED = 0.8f; // Slower pieces stay on the ground
        private const float MIN_LIFETIME = 1.3f;
        private const float MAX_LIFETIME = 1.7f;
        private const float SHRINK_TIME = 0.5f; // Last part of the lifetime

        private World World;
        private Mesh Mesh; // The center of the piece is at (0,0,0)
        private Material[] Materials;

        private Vector3 Position;
        private Quaternion Rotation = Quaternion.identity;
        private Vector3 Velocity;
        private Vector3 RotationAxis;
        private float RotationSpeed; // Degrees per second
        private bool IsOnGround;
        private float TimeLeft;

        public bool IsDone => TimeLeft <= 0f;

        public ShatterPiece(World world, Mesh mesh, Material[] materials, Vector3 position, Vector3 velocity)
        {
            World = world;
            Mesh = mesh;
            Materials = materials;
            Position = position;
            Velocity = velocity;
            RotationAxis = Random.onUnitSphere;
            RotationSpeed = Random.Range(90f, 540f);
            TimeLeft = Random.Range(MIN_LIFETIME, MAX_LIFETIME);
        }

        public void Update(float deltaTime)
        {
            TimeLeft -= deltaTime;
            if (IsOnGround) return;

            Velocity += GRAVITY * deltaTime * Vector3.down;
            Rotation = Quaternion.AngleAxis(RotationSpeed * deltaTime, RotationAxis) * Rotation;

            // Check if it hits the ground
            Vector3 movement = Velocity * deltaTime;
            if (Physics.Raycast(Position, movement, out RaycastHit hit, movement.magnitude, 1 << World.Layer_NodeMesh))
            {
                Position = hit.point + (hit.normal * 0.02f);
                Velocity = Vector3.Reflect(Velocity, hit.normal) * BOUNCE;
                RotationSpeed *= BOUNCE;
                IsOnGround = Velocity.magnitude < MIN_BOUNCE_SPEED;
            }
            else Position += movement;
        }

        /// <summary>
        /// Draws the piece for this frame.
        /// </summary>
        public void Draw()
        {
            Vector3 scale = Mathf.Clamp01(TimeLeft / SHRINK_TIME) * Vector3.one;
            Matrix4x4 transform = Matrix4x4.TRS(Position, Rotation, scale);
            for (int i = 0; i < Materials.Length; i++) Graphics.DrawMesh(Mesh, transform, Materials[i], layer: 0, camera: null, submeshIndex: i);
        }

        /// <summary>
        /// Needs to be called when the piece is no longer used, because its mesh doesn't get destroyed by Unity on its own.
        /// </summary>
        public void Destroy() => Object.Destroy(Mesh);
    }
}
