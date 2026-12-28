using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag.UI
{
    /// <summary>
    /// An arrow that points at a position in the world. If the position is not on the screen, the arrow is at the edge of the screen and points in its direction.
    /// <br/>The texture of the arrow must point upwards.
    /// </summary>
    public class UI_PositionArrow : MonoBehaviour
    {
        private const float SCREEN_EDGE_OFFSET = 80f; // px
        private const float TARGET_OFFSET = 45f; // px, distance to the target if it is on the screen
        private const float BOB_SPEED = 6f;
        private const float BOB_DISTANCE = 8f; // px

        private Camera Camera;
        private Vector3 TargetPosition;

        public void Show(Camera camera, Vector3 targetPosition)
        {
            Camera = camera;
            TargetPosition = targetPosition;

            UpdateArrow();
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            UpdateArrow();
        }

        private void UpdateArrow()
        {
            float scale = transform.lossyScale.x; // Of the canvas, so that all distances fit to the size of the arrow
            float bob = Mathf.Sin(Time.time * BOB_SPEED) * BOB_DISTANCE * scale;

            Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
            Vector2 maxOffset = screenCenter - Vector2.one * SCREEN_EDGE_OFFSET * scale;

            Vector3 screenPosition = Camera.WorldToScreenPoint(TargetPosition);
            Vector2 offset = (Vector2)screenPosition - screenCenter;
            bool isBehindCamera = screenPosition.z < 0f;
            if (isBehindCamera) offset *= -1f; // Is mirrored behind the camera

            // On screen: point down at the target
            bool isOnScreen = !isBehindCamera && Mathf.Abs(offset.x) < screenCenter.x && Mathf.Abs(offset.y) < screenCenter.y;
            Vector2 direction = isOnScreen ? Vector2.down : offset.normalized;
            Vector2 arrowOffset;
            if (isOnScreen) arrowOffset = offset - direction * TARGET_OFFSET * scale;

            // Not on screen: point in its direction from the edge of the screen
            else arrowOffset = offset * Mathf.Min(maxOffset.x / Mathf.Abs(offset.x), maxOffset.y / Mathf.Abs(offset.y));

            transform.position = screenCenter + arrowOffset + direction * bob;
            transform.rotation = Quaternion.FromToRotation(Vector3.up, direction);
        }
    }
}
