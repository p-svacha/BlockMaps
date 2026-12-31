using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag.UI
{
    /// <summary>
    /// Dashed lines in the world that show which character sees which. They go from the eyes to the body of the character that is seen, and the dashes move in that direction.
    /// <br/>They are drawn on top of everything, because characters also see around corners.
    /// </summary>
    public class SightLines
    {
        private const float WIDTH = 0.07f;
        private const float ALPHA = 0.75f;
        private const float DASH_LENGTH = 0.5f; // World units, together with the gap after it
        private const float DASH_SPEED = 1.2f; // Dashes per second
        private const int TEXTURE_SIZE = 32; // px

        private GameObject Container;
        private Material Material;
        private List<LineRenderer> Lines = new();

        /// <param name="parent">The lines disappear together with it.</param>
        public SightLines(Transform parent)
        {
            Container = new GameObject("SightLines");
            Container.transform.SetParent(parent);

            Material = new Material(Shader.Find("UI/Default")) { mainTexture = CreateDashTexture() };
            Material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Overlay; // After the characters, which can be transparent
            Material.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
        }

        /// <summary>
        /// Shows exactly the given lines. Has to be called every frame, so that they follow the characters.
        /// </summary>
        public void Show(List<(CtfCharacter Viewer, CtfCharacter Target)> sights)
        {
            while (Lines.Count < sights.Count) Lines.Add(CreateLine());
            for (int i = 0; i < Lines.Count; i++)
            {
                Lines[i].gameObject.SetActive(i < sights.Count);
                if (i < sights.Count) UpdateLine(Lines[i], sights[i].Viewer, sights[i].Target);
            }

            Material.mainTextureOffset = new Vector2(-Mathf.Repeat(Time.time * DASH_SPEED, 1f), 0f);
        }

        public void Hide() => Show(new List<(CtfCharacter, CtfCharacter)>());

        private void UpdateLine(LineRenderer line, CtfCharacter viewer, CtfCharacter target)
        {
            // Where they are drawn right now, which is smoother than their position in the simulation
            Vector3 start = viewer.MeshObject.transform.position + new Vector3(0f, viewer.EyeHeight, 0f);
            Vector3 end = target.MeshObject.transform.position + new Vector3(0f, target.WorldHeight / 2f, 0f);
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            line.textureScale = new Vector2(Vector3.Distance(start, end) / DASH_LENGTH, 1f);

            Color color = UiColors.GetPlayerColor(viewer.Actor);
            color.a = ALPHA;
            line.startColor = color;
            line.endColor = color;
        }

        private LineRenderer CreateLine()
        {
            GameObject lineObject = new GameObject("SightLine");
            lineObject.transform.SetParent(Container.transform);

            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.sharedMaterial = Material;
            line.startWidth = WIDTH;
            line.endWidth = WIDTH;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }

        /// <summary>
        /// Creates a texture where the first half is the dash and the second one the gap.
        /// </summary>
        private Texture2D CreateDashTexture()
        {
            Texture2D texture = new Texture2D(TEXTURE_SIZE, 1) { wrapMode = TextureWrapMode.Repeat };
            for (int x = 0; x < TEXTURE_SIZE; x++) texture.SetPixel(x, 0, x < TEXTURE_SIZE / 2 ? Color.white : new Color(1f, 1f, 1f, 0f));
            texture.Apply();
            return texture;
        }
    }
}
