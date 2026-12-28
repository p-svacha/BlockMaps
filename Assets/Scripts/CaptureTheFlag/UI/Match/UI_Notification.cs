using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace CaptureTheFlag.UI
{
    /// <summary>
    /// A notification in the list on the right side of the screen. Shows its text when hovered.
    /// <br/>Left click moves the camera to where it happened, right click removes it from the list.
    /// </summary>
    public class UI_Notification : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private const float CAMERA_PAN_DURATION = 0.5f;

        private CtfMatch Match;
        public Notification Notification { get; private set; }
        private int NextPositionIndex;

        [Header("Elements")]
        public Image Frame;
        public Image Icon;
        public GameObject TextContainer;
        public Image TextFrame;
        public TextMeshProUGUI Text;

        public void Init(CtfMatch match, Notification notification)
        {
            Match = match;
            Notification = notification;

            Color color = UiColors.GetSentimentColor(notification.Def.Sentiment);
            Frame.color = color;
            Icon.color = color;
            TextFrame.color = color;

            Icon.sprite = notification.Def.UiSprite;
            Text.text = $"{notification.Text} {UiColors.SetColor($"(turn {notification.Turn})", UiColors.NOT_INTERACTABLE)}";
            TextContainer.SetActive(false);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            TextContainer.SetActive(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            TextContainer.SetActive(false);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) MoveCameraToNextPosition();
            if (eventData.button == PointerEventData.InputButton.Right) Destroy(gameObject);
        }

        /// <summary>
        /// Goes through all positions of the notification, one with each click.
        /// </summary>
        private void MoveCameraToNextPosition()
        {
            if (Match.State == MatchState.NpcTurn) return; // The camera follows the bots
            if (Notification.Positions.Count == 0) return;

            Match.World.Camera.PanTo(CAMERA_PAN_DURATION, Notification.Positions[NextPositionIndex]);
            NextPositionIndex = (NextPositionIndex + 1) % Notification.Positions.Count;
        }
    }
}
