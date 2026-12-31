using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CaptureTheFlag
{
    public class UI_CharacterLabel : MonoBehaviour
    {
        private CtfCharacter Character;
        private Vector3 WorldOffset;
        private bool IsSelected;
        private string LabelText;

        private const float NOT_VISIBLE_ALPHA = 0.3f;

        // Double click
        private float DoubleClickTimeThreshold = 0.5f;
        private float LastClickTime = 0f;

        [Header("Elements")]
        public Button Button;
        public TextMeshProUGUI NameText;
        public Image SelectedFrame;
        public Image EyeIcon;

        public void Init(CtfCharacter c)
        {
            Character = c;
            SetLabelText(c.LabelCap);
            NameText.color = c.Actor.Color;
            SelectedFrame.color = c.Actor.Color;
            EyeIcon.color = UiColors.SIGNAL;
            WorldOffset = new Vector3(0f, (c.Height / 2f) + 0.1f, 0f);

            Button.onClick.AddListener(OnClick);
            SetSelected(false);
        }

        private void OnClick()
        {
            if (Time.time - LastClickTime < DoubleClickTimeThreshold) // Double click detected
            {
                Character.World.CameraPanToFocusEntity(Character, duration: 0.5f, false);
            }
            else // Single click
            {
                Character.Match.SelectCharacter(Character);
            }

            LastClickTime = Time.time;
        }

        public void SetLabelText(string text)
        {
            LabelText = text;
        }

        public void SetSelected(bool value)
        {
            IsSelected = value;
        }

        /// <summary>
        /// If this is an opponent that sees the selected character right now.
        /// </summary>
        private bool SeesSelectedCharacter
        {
            get
            {
                CtfCharacter selectedCharacter = Character.Match.SelectedCharacter;
                return selectedCharacter != null && selectedCharacter.Owner != Character.Owner && selectedCharacter.IsVisibleBy(Character);
            }
        }

        private void Update()
        {
            if (Character == null) return;

            Actor activeVisionActor = Character.World.ActiveVisionActor; // Not always the local player, can be changed in dev mode (null = full vision)
            bool showLabel = Character.IsExploredBy(activeVisionActor);

            NameText.gameObject.SetActive(showLabel);
            SelectedFrame.gameObject.SetActive(showLabel && IsSelected);
            EyeIcon.gameObject.SetActive(Character.IsVisible && SeesSelectedCharacter);

            if (showLabel)
            {
                // Show label at real position if currently visible, else at last known position
                Vector3 characterPosition = Character.IsVisible ? Character.WorldPosition : Character.GetLastSeenInfo(activeVisionActor).Position;
                Vector3 targetWorldPosition = characterPosition + WorldOffset;
                Vector3 screenPosition = Character.Match.World.Camera.Camera.WorldToScreenPoint(targetWorldPosition);
                transform.position = screenPosition;

                // Transparent and with a * when not currently visible
                NameText.text = Character.IsVisible ? LabelText : LabelText + "*";
                NameText.alpha = Character.IsVisible ? 1f : NOT_VISIBLE_ALPHA;
            }
        }
    }
}
