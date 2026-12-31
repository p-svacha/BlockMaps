using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace CaptureTheFlag.UI
{
    /// <summary>
    /// A notification in the list on the right side of the screen. Slides in and flashes when it is new. Shows its text and an arrow to its position when hovered.
    /// <br/>Left click moves the camera to its position and selects the own character it is about, right click removes it from the list.
    /// <br/>In the history, the text is always shown together with the turn, and it doesn't move and can't be removed.
    /// </summary>
    public class UI_Notification : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private const float CAMERA_PAN_DURATION = 0.5f;

        private const float SLIDE_DURATION = 0.35f; // seconds
        private const float SLIDE_DISTANCE = 300f; // px
        private const float FLASH_DURATION = 1.8f; // seconds
        private const int NUM_FLASHES = 3;
        private const float FLASH_STRENGTH = 0.6f;

        private CtfMatch Match;
        public Notification Notification { get; private set; }
        private bool IsHovered;
        private bool IsInHistory;

        // Animation
        private float Age; // seconds
        private Color Color;
        private Color BackgroundColor;

        [Header("Elements")]
        public RectTransform Content; // Everything visible, so that it can be moved independently from the position in the list
        public Image Frame;
        public Image Background;
        public Image Icon;
        public GameObject TextContainer;
        public Image TextFrame;
        public TextMeshProUGUI Text;

        public void Init(CtfMatch match, Notification notification, bool isInHistory = false)
        {
            Match = match;
            Notification = notification;
            IsInHistory = isInHistory;

            Color = UiColors.GetSentimentColor(notification.Def.Sentiment);
            BackgroundColor = Background.color;
            Frame.color = Color;
            Icon.color = Color;
            TextFrame.color = Color;

            Icon.sprite = notification.Def.UiSprite;
            Text.text = notification.Text;
            if (IsInHistory) Text.text += UiColors.SetColor($" (turn {notification.Turn})", UiColors.NOT_INTERACTABLE);
            TextContainer.SetActive(IsInHistory);
            if (!IsInHistory) UpdateAnimation();
        }

        private void Update()
        {
            if (IsHovered) ShowArrow(); // The position can change

            if (IsInHistory) return;
            if (Notification.Def.IsOutdated != null && Notification.Def.IsOutdated(Notification.Entity))
            {
                Destroy(gameObject);
                return;
            }

            if (Age >= SLIDE_DURATION + FLASH_DURATION) return;

            Age += Time.deltaTime;
            UpdateAnimation();
        }

        /// <summary>
        /// Slides in from the right first, then flashes in its color.
        /// </summary>
        private void UpdateAnimation()
        {
            Content.anchoredPosition = new Vector2(HelperFunctions.SmoothLerp(SLIDE_DISTANCE, 0f, Age / SLIDE_DURATION), 0f);

            float flashProgress = Mathf.Clamp01((Age - SLIDE_DURATION) / FLASH_DURATION);
            float flash = Mathf.Abs(Mathf.Sin(flashProgress * NUM_FLASHES * Mathf.PI));
            Background.color = Color.Lerp(BackgroundColor, Color, flash * FLASH_STRENGTH);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            IsHovered = true;
            Match.UI.HoveredNotification = Notification;
            TextContainer.SetActive(true);
            ShowArrow();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            IsHovered = false;
            Match.UI.HoveredNotification = null;
            TextContainer.SetActive(IsInHistory);
            Match.UI.PositionArrow.Hide();
        }

        private void OnDisable()
        {
            // Else the arrow and the sight lines would stay when this gets removed while hovered
            if (!IsHovered || Match.UI == null) return;
            Match.UI.HoveredNotification = null;
            if (Match.UI.PositionArrow != null) Match.UI.PositionArrow.Hide();
        }

        /// <summary>
        /// Shows an arrow to the position that the camera would move to with a click, or none if there is no position right now.
        /// </summary>
        private void ShowArrow()
        {
            if (!Notification.Def.ShowsArrow || Positions.Count == 0)
            {
                Match.UI.PositionArrow.Hide();
                return;
            }

            Vector3 position = GetClosestPosition();
            if (Notification.Entity != null) position += new Vector3(0f, Notification.Entity.WorldHeight, 0f); // Point at the top of it
            Match.UI.PositionArrow.Show(Match.World.Camera.Camera, position);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                MoveCameraToPosition();
                if (Notification.Entity is CtfCharacter character)
                {
                    Match.SelectCharacter(character); // Only selects own ones
                    if (Notification.Def.StartedAbility != null) Match.StartAbility(character, Notification.Def.StartedAbility);
                }
            }
            if (eventData.button == PointerEventData.InputButton.Right && !IsInHistory)
            {
                Match.OnNotificationDismissed(Notification);
                Destroy(gameObject);
            }
        }

        private void MoveCameraToPosition()
        {
            if (Match.State == MatchState.NpcTurn) return; // The camera follows the bots
            if (Positions.Count == 0) return;

            Match.World.Camera.PanTo(CAMERA_PAN_DURATION, GetClosestPosition());
        }

        private List<Vector3> Positions => Notification.GetPositions(Match.LocalPlayer.Actor);

        /// <summary>
        /// If the notification leads to several positions, it's always the closest one to where the camera is.
        /// </summary>
        private Vector3 GetClosestPosition() => Positions.OrderBy(p => Vector3.Distance(p, Match.World.Camera.CurrentPosition)).First();
    }
}
