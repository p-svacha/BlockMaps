using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CaptureTheFlag.UI
{
    /// <summary>
    /// Lets the edges of the screen light up in a color for a moment.
    /// </summary>
    public class UI_ScreenGlow : MonoBehaviour
    {
        private const float DURATION = 1.2f; // seconds
        private const float MAX_ALPHA = 0.5f;

        private Color Color;
        private float Delay;

        [Header("Elements")]
        public RawImage Image;

        public void Play(Color color)
        {
            Color = color;
            Delay = 0f;
            UpdateColor();
            gameObject.SetActive(true);
        }

        private void Update()
        {
            Delay += Time.deltaTime;
            UpdateColor();
            if (Delay >= DURATION) gameObject.SetActive(false);
        }

        private void UpdateColor()
        {
            float alpha = MAX_ALPHA * Mathf.Sin(Mathf.Clamp01(Delay / DURATION) * Mathf.PI); // Fades in and out
            Image.color = new Color(Color.r, Color.g, Color.b, alpha);
        }
    }
}
