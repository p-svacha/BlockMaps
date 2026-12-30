using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CaptureTheFlag.UI
{
    /// <summary>
    /// Button that moves the camera to where the local player has last seen a flag. Hidden as long as they don't know where it is.
    /// </summary>
    public class UI_FlagButton : MonoBehaviour
    {
        private const float CAMERA_PAN_DURATION = 0.5f;
        private const float FRAME_ALPHA = 0.5f; // While the own flag is not placed

        private CtfMatch Match;
        private Player Player;
        private Color FrameColor;

        [Header("Elements")]
        public Button Button;
        public Image Frame;
        public Image Icon;
        public TooltipTarget Tooltip;

        private void Awake()
        {
            FrameColor = Frame.color;
            Button.onClick.AddListener(Button_OnClick);
        }

        /// <summary>
        /// Must be called every frame from outside, because the button can't show itself. The player is null while the match is loading.
        /// </summary>
        public void Refresh(CtfMatch match, Player player)
        {
            Match = match;
            Player = player;

            bool isShown = Player != null && Match.KnownFlagPositions.ContainsKey(Player);
            gameObject.SetActive(isShown);
            if (!isShown) return;

            Icon.sprite = EntityDefOf.Flag.UiSprite;
            Icon.color = Player.Actor.Color;
            bool isOwnFlag = Player == Match.LocalPlayer;
            Frame.color = isOwnFlag && !Player.Flag.IsPlaced ? new Color(UiColors.BAD.r, UiColors.BAD.g, UiColors.BAD.b, FRAME_ALPHA) : FrameColor;
            Tooltip.Text = isOwnFlag ? $"Your Flag{GetOwnFlagStatus()}" : "Enemy Flag"; // Must not give away what happens with it
        }

        private string GetOwnFlagStatus()
        {
            CtfFlag flag = Player.Flag;
            if (flag.IsPlaced) return "";
            if (flag.TurnsUntilPlaced == null) return " (taken)";

            string dropped = flag.IsInWorld ? "dropped, " : ""; // Else an own character holds it
            return $" ({dropped}placed automatically {(flag.TurnsUntilPlaced == 1 ? "next turn" : $"in {flag.TurnsUntilPlaced} turns")})";
        }

        private void Button_OnClick()
        {
            if (Match.State == MatchState.NpcTurn) return; // The camera follows the bots
            Match.World.Camera.PanTo(CAMERA_PAN_DURATION, Match.KnownFlagPositions[Player]);
        }
    }
}
