using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace CaptureTheFlag
{
    public class UI_CharacterSelectionPanel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private CtfCharacter Character;
        private CtfMatch Match;
        public bool IsHovered { get; private set; }

        [Header("Elements")]
        public GameObject SelectionFrame;
        public Button SelectionButton;
        public TextMeshProUGUI TitleText;
        public TextMeshProUGUI JailTimeText;
        public Image PreviewImage;
        public UI_ProgressBar ActionBar;
        [FormerlySerializedAs("StaminaBar")] public UI_ProgressBar EnergyBar;

        // Double click
        private float DoubleClickTimeThreshold = 0.5f;
        private float LastClickTime = 0f;

        private Color JailTimeColor;
        private Color BackgroundColor;

        // Moving animation
        private const float MOVING_TILT_ANGLE = 5f; // degrees
        private const float MOVING_TILT_SPEED = 8f;

        public void Init(CtfMatch match, CtfCharacter character)
        {
            Match = match;
            Character = character;

            TitleText.text = character.LabelCap;
            TitleText.textWrappingMode = TextWrappingModes.NoWrap; // Long names get smaller instead
            TitleText.fontSizeMin = 10f;
            TitleText.fontSizeMax = TitleText.fontSize;
            TitleText.enableAutoSizing = true;
            JailTimeColor = JailTimeText.color;
            BackgroundColor = SelectionButton.image.color;
            PreviewImage.sprite = character.Avatar;
            SelectionButton.onClick.AddListener(SelectionButton_OnClick);
            Refresh();

            SetSelected(false);
        }

        /// <summary>
        /// The name shows if the character can act right now, and the avatar tilts from side to side while they are moving.
        /// </summary>
        private void Update()
        {
            bool canAct = Match.State == MatchState.PlayerTurn && Character.IsInCurrentPhase && Character.CanAct;
            TitleText.color = canAct ? UiColors.SIGNAL : UiColors.NOT_INTERACTABLE;

            float angle = Character.CurrentAction is Action_Movement ? Mathf.Sin(Time.time * MOVING_TILT_SPEED) * MOVING_TILT_ANGLE : 0f;
            PreviewImage.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void Refresh()
        {
            JailTimeText.gameObject.SetActive(!Character.IsInWorld);
            JailTimeText.text = Character.IsInJail ? Character.JailTime.ToString() : "!"; // The player has to choose where to respawn
            JailTimeText.color = Character.IsInJail ? JailTimeColor : UiColors.SIGNAL;
            ActionBar.SetValue(Character.ActionPoints, Character.MaxActionPoints);
            EnergyBar.SetValue(Character.Energy, Character.MaxEnergy);
        }

        private void SelectionButton_OnClick()
        {
            if (Time.time - LastClickTime < DoubleClickTimeThreshold) // Double click detected
            {
                if (Character.IsInWorld) Match.World.CameraPanToFocusEntity(Character, duration: 0.5f, false);
                else Match.StartAbility(Character, AbilityDefOf.Respawn); // Also moves the camera
            }
            else // Single click
            {
                Match.SelectCharacter(Character);
            }
            
            LastClickTime = Time.time;
        }

        public void OnPointerEnter(PointerEventData eventData) => IsHovered = true;
        public void OnPointerExit(PointerEventData eventData) => IsHovered = false;

        /// <summary>
        /// Makes the background brighter while the character is hovered in the world.
        /// </summary>
        public void SetHighlighted(bool value)
        {
            SelectionButton.image.color = value ? Color.Lerp(BackgroundColor, Color.white, 0.12f) : BackgroundColor;
        }

        public void SetSelected(bool value)
        {
            SelectionFrame.SetActive(value);
        }
    }
}
