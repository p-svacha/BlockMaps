using BlockmapFramework;
using CaptureTheFlag.AI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaptureTheFlag.UI
{
    public class CtfMatchUi : MonoBehaviour
    {
        private CtfMatch Match;

        [Header("Prefabs")]
        public UI_CharacterSelectionPanel CharacterSelectionPrefab;
        public UI_CharacterAction CharacterActionButtonPrefab;
        public UI_CharacterLabel CharacterLabelPrefab;
        public UI_Notification NotificationPrefab;

        [Header("Elements")]
        public Button DevModeButton;
        public TextMeshProUGUI TurnText;
        public UI_FlagButton OwnFlagButton;
        public UI_FlagButton OpponentFlagButton;

        public TextMeshProUGUI TileInfoText;
        public UI_ToggleButton ToggleGridButton;
        public UI_ToggleButton VisionPreviewButton;
        public UI_ToggleButton VisionCutoffButton;
        public GameObject VisionCutoffAltitudeButtons;
        public Button VisionCutoffUpButton;
        public Button VisionCutoffDownButton;
        public UI_ToggleButton StopOnSightButton;
        public Button EndTurnButton;

        public GameObject CharacterSelectionContainer;
        public UI_CharacterInfo CharacterInfo;
        public GameObject AbilitiesContainer;

        public GameObject CenterNotificationContainer;
        public TextMeshProUGUI CenterNotificationText;

        public GameObject NotificationsContainer;
        public UI_NotificationHistory NotificationHistory;
        public UI_ToggleButton NotificationHistoryButton;
        public UI_PositionArrow PositionArrow;
        public UI_ScreenGlow ScreenGlow;

        public GameObject CharacterLabelsContainer;
        public UI_GameOverPanel GameOverPanel;
        public UI_MatchMenu MatchMenu;

        private Dictionary<CtfCharacter, UI_CharacterSelectionPanel> CharacterSelection = new();
        public CtfCharacter HoveredPanelCharacter => CharacterSelection.FirstOrDefault(p => p.Value.IsHovered).Key; // Null if none
        public Notification HoveredNotification { get; set; } // Null if none
        float deltaTime; // for fps

        private float CenterNotificationTimeLeft; // Seconds, negative if it is shown without a limit
        public bool IsShowingTimedCenterNotification => CenterNotificationTimeLeft > 0f;

        private const float PHASE_MESSAGE_DURATION = 3f; // Seconds
        private const float WARNING_DURATION = 3f; // Seconds
        private const int PHASE_MESSAGE_SIZE = 150; // % of the normal text

        private bool IsConfirmingEndTurn; // After the warning that someone can still respawn or rest

        private const int MAX_NOTIFICATIONS = 14; // As many as fit on the screen

        private const float ABILITY_GROUP_SPACING = 12f; // px, added between buttons of different groups

        private WorldTooltip WorldTooltip;

        private void Awake()
        {
            DevModeButton.onClick.AddListener(() => Match.ToggleDevMode());
            DevModeButton.gameObject.SetActive(CtfGame.IsDevVersion);
            ToggleGridButton.Button.onClick.AddListener(() => Match.World.ToggleGridOverlay());
            NotificationHistoryButton.Button.onClick.AddListener(() => ShowNotificationHistory(!NotificationHistory.IsShown));
            VisionPreviewButton.Button.onClick.AddListener(() => Match.ToggleVisionPreview());
            VisionCutoffButton.Button.onClick.AddListener(() => Match.ToggleVisionCutoff());
            VisionCutoffUpButton.onClick.AddListener(() => Match.ChangeVisionCutoffAltitude(1));
            VisionCutoffDownButton.onClick.AddListener(() => Match.ChangeVisionCutoffAltitude(-1));
            StopOnSightButton.Button.onClick.AddListener(() => Match.ToggleStopOnSight());
            EndTurnButton.onClick.AddListener(EndTurnButton_OnClick);
        }

        /// <summary>
        /// Gets called every time a new match gets created. Also removes everything that is still displayed from the previous match.
        /// </summary>
        public void Init(CtfMatch match)
        {
            Match = match;

            WorldTooltip?.Hide();
            WorldTooltip = new WorldTooltip(Match);

            CharacterInfo.Init(Match);
            GameOverPanel.Init(match);
            MatchMenu.Init(match);

            HelperFunctions.DestroyAllChildredImmediately(CharacterSelectionContainer);
            HelperFunctions.DestroyAllChildredImmediately(CharacterLabelsContainer);
            HelperFunctions.DestroyAllChildredImmediately(AbilitiesContainer);
            HelperFunctions.DestroyAllChildredImmediately(NotificationsContainer);
            CharacterSelection.Clear();

            CharacterInfo.gameObject.SetActive(false);
            CenterNotificationContainer.SetActive(false);
            GameOverPanel.gameObject.SetActive(false);
            MatchMenu.Hide();
            ShowNotificationHistory(false);
            PositionArrow.Hide();
            HoveredNotification = null;
            ScreenGlow.gameObject.SetActive(false);
            OnSetDevMode(false);
        }

        public void OnMatchReady()
        {
            // Character selection
            foreach (CtfCharacter c in Match.LocalPlayer.Characters)
            {
                UI_CharacterSelectionPanel panel = Instantiate(CharacterSelectionPrefab, CharacterSelectionContainer.transform);
                panel.Init(Match, c);
                CharacterSelection.Add(c, panel);
            }
        }

        private void Update()
        {
            if (Match == null) return;

            CharacterInfo.UpdateCharacterInfo();
            OwnFlagButton.Refresh(Match, Match.LocalPlayer);
            OpponentFlagButton.Refresh(Match, Match.Opponent);
            UpdateOptionButtons();
            UpdateEndTurnButton();
            UpdateHoveredCharacter();
            WorldTooltip.Update();
            UpdateCenterNotification();
        }

        private void UpdateCenterNotification()
        {
            if (!IsShowingTimedCenterNotification) return;
            CenterNotificationTimeLeft -= Time.deltaTime;
            if (CenterNotificationTimeLeft <= 0f) HideCenterNotification();
        }

        private void UpdateOptionButtons()
        {
            // Vision preview (also on while holding Alt)
            VisionPreviewButton.SetToggle(Match.IsPreviewingVision);

            // Vision cutoff
            VisionCutoffButton.SetToggle(Match.IsVisionCutoffEnabled);
            VisionCutoffAltitudeButtons.SetActive(Match.IsVisionCutoffEnabled);

            // Grid
            ToggleGridButton.SetToggle(Match.World != null && Match.World.DisplaySettings.IsShowingGrid);

            // Stop on sight
            StopOnSightButton.SetToggle(Match.IsStopOnSightEnabled);
        }

        /// <summary>
        /// Once the player has ended their turn, the button is green and takes it back. After the warning, it is red until there is nothing left to warn about.
        /// </summary>
        private void UpdateEndTurnButton()
        {
            UI_ToggleButton button = EndTurnButton.GetComponent<UI_ToggleButton>();
            bool canResume = Match.CanResumePlayerTurn;
            if (IsConfirmingEndTurn && GetEndTurnWarnings().Count == 0)
            {
                IsConfirmingEndTurn = false;
                if (IsShowingTimedCenterNotification) HideCenterNotification(); // The warning is no longer true
            }

            EndTurnButton.interactable = canResume || (Match.State == MatchState.PlayerTurn && !Match.LocalPlayer.Characters.Any(c => c.IsInAction));
            button.InnerFrame.color = canResume ? UiColors.GOOD : IsConfirmingEndTurn ? UiColors.BAD : EndTurnButton.interactable ? button.OffColor : UiColors.NOT_INTERACTABLE;
            EndTurnButton.GetComponentInChildren<TextMeshProUGUI>().text = canResume ? "Resume" : IsConfirmingEndTurn ? "End Anyway" : $"End {(Match.CurrentPhase == TurnPhase.All ? "Turn" : Match.CurrentPhase)}";
        }

        private void EndTurnButton_OnClick()
        {
            if (Match.CanResumePlayerTurn) Match.ResumePlayerTurn();
            else if (GetEndTurnWarnings().Count > 0 && !IsConfirmingEndTurn)
            {
                IsConfirmingEndTurn = true;
                ShowCenterNotification(string.Join("\n", GetEndTurnWarnings()), UiColors.BAD, WARNING_DURATION);
            }
            else Match.EndPlayerTurn();
        }

        /// <summary>
        /// Returns what the player probably forgot to do before ending their turn (or phase).
        /// </summary>
        private List<string> GetEndTurnWarnings()
        {
            List<string> warnings = new List<string>();
            AddEndTurnWarning(warnings, AbilityDefOf.Respawn, "can still respawn");
            AddEndTurnWarning(warnings, AbilityDefOf.Rest, "can still rest"); // Needs all action points, so only characters that did nothing
            return warnings;
        }
        private void AddEndTurnWarning(List<string> warnings, AbilityDef ability, string text)
        {
            if (!Match.IsMatchRunning) return;
            List<CtfCharacter> characters = Match.LocalPlayer.Characters.Where(c => c.ShownAbilities.Any(a => a.Def == ability && a.CanPerformNow())).ToList();
            if (characters.Count > 0) warnings.Add($"{string.Join(", ", characters.Select(c => c.LabelCap))} {text}");
        }

        private void UpdateHoveredCharacter()
        {
            CtfCharacter hoveredCharacter = Match.HoveredCharacter;
            foreach (KeyValuePair<CtfCharacter, UI_CharacterSelectionPanel> panel in CharacterSelection) panel.Value.SetHighlighted(panel.Key == hoveredCharacter);

            UpdateHoverInfoText(hoveredCharacter);
        }

        private void UpdateHoverInfoText(CtfCharacter hoveredCharacter)
        {
            string text = "";

            if(Match.DevMode)
            {
                // Add coordinates
                if (Match.World != null && Match.World.HoveredNode != null) text += "\n" + Match.World.HoveredNode;

                // Add FPS and tick
                deltaTime += (Time.deltaTime - deltaTime) * 0.1f;
                float fps = 1.0f / deltaTime;
                text += "\n" + Mathf.Ceil(fps).ToString() + " FPS";

                text += "\nTick " + Match.CurrentTick;
            }
            else
            {
                if (Match.World != null && Match.World.HoveredNode != null)
                {
                    text = $"{Match.World.HoveredNode.SurfaceDef.LabelCap} ({GetSpeedText(Match.World.HoveredNode)})";
                }
            }

            // Add when the selected character can be there
            if (Match.HoveredPath != null && !Match.IsHoveredPathBlocked)
            {
                int numTurns = Match.SelectedCharacter.GetNumTurns(Match.HoveredPath);
                if (numTurns == 1) text += "\nReachable next turn";
                if (numTurns > 1) text += $"\nReachable in {numTurns} turns";
            }

            // Add character
            if (hoveredCharacter != null) text += "\n" + UiColors.Highlight((hoveredCharacter.Owner == Match.LocalPlayer ? "" : "Enemy ") + hoveredCharacter.LabelCap) + GetLastSeenText(hoveredCharacter);

            // Add item, placeable or plant
            Entity hoveredEntity = Match.World?.HoveredEntity;
            if (hoveredEntity is CtfItem item) text += "\n" + UiColors.SetColor(item.LabelCapWord, item.Rarity.Color) + GetStateText(item) + "  " + UiColors.Detail(item.Category.LabelCap) + GetLastSeenText(item);
            else if (hoveredEntity != null && hoveredEntity.HasComponent<Comp_Placeable>()) text += "\n" + hoveredEntity.LabelCapWord + GetTurnsLeftText(hoveredEntity) + GetLastSeenText(hoveredEntity);
            else if (hoveredEntity != null && hoveredEntity.HasComponent<Comp_GrowsItems>()) text += "\n" + hoveredEntity.LabelCapWord + GetGrownItemsText(hoveredEntity) + GetLastSeenText(hoveredEntity);

            // Add whose vision is shown
            if (Match.IsPreviewingVision && Match.VisionPreviewEntity != null) text += "\n" + GetVisionPreviewText();

            TileInfoText.text = text;
        }

        /// <summary>
        /// Returns how fast the selected character can move on a node, in green if they are better at it than others. If nobody is selected, it is the normal speed.
        /// </summary>
        private string GetSpeedText(BlockmapNode node)
        {
            float normalSpeed = node.GetMovementSpeedModifier(entity: null, knownBy: Match.LocalPlayer.Actor);
            float speed = node.GetMovementSpeedModifier(Match.SelectedCharacter, knownBy: Match.LocalPlayer.Actor);
            string text = $"{speed.ToString("P0")} speed";
            return speed > normalSpeed ? UiColors.SetColor(text, UiColors.GOOD) : text;
        }

        /// <summary>
        /// Returns whose vision is shown right now.
        /// </summary>
        private string GetVisionPreviewText()
        {
            bool isFromOtherNode = Match.VisionPreviewNode != Match.VisionPreviewEntity.OriginNode;
            return UiColors.Highlight($"Vision of {Match.VisionPreviewEntity.LabelCap}{(isFromOtherNode ? " from here" : "")}");
        }

        /// <summary>
        /// Returns the state in which the local player sees or has last seen the given entity. Empty if it has no states or is in the first one, which is the normal one.
        /// </summary>
        private string GetStateText(Entity entity)
        {
            if (entity.States == null) return "";

            LastSeenInfo lastSeenInfo = entity.GetLastSeenInfo(Match.LocalPlayer.Actor);
            if (lastSeenInfo == null || lastSeenInfo.StateIndex == 0) return "";

            return $" ({entity.States.Props.States[lastSeenInfo.StateIndex].Label})";
        }

        /// <summary>
        /// Returns for how many turns the given placeable stays. Empty if there is no limit or if the local player doesn't see it right now.
        /// </summary>
        private string GetTurnsLeftText(Entity entity)
        {
            if (!entity.IsVisible) return "";

            int? turnsLeft = entity.GetComponent<Comp_Placeable>().TurnsLeft;
            if (turnsLeft == null) return "";
            return "  " + UiColors.Detail(turnsLeft == 1 ? "1 turn left" : $"{turnsLeft} turns left");
        }

        /// <summary>
        /// Returns how many items have grown on the given entity, as far as the local player knows.
        /// </summary>
        private string GetGrownItemsText(Entity entity)
        {
            Comp_GrowsItems plant = entity.GetComponent<Comp_GrowsItems>();
            return "  " + UiColors.Detail($"{plant.GetKnownAmount(Match.LocalPlayer.Actor)} of {plant.MaxItems} grown");
        }

        /// <summary>
        /// Returns when the local player has last seen the given entity. Empty if they see it right now.
        /// </summary>
        private string GetLastSeenText(Entity entity)
        {
            if (entity.IsVisible) return "";

            LastSeenInfo lastSeenInfo = entity.GetLastSeenInfo(Match.LocalPlayer.Actor);
            if (lastSeenInfo == null) return "";

            int numTurns = Match.GetTurnsSince(lastSeenInfo.Tick);
            string time = numTurns == 0 ? "this turn" : numTurns == 1 ? "1 turn ago" : $"{numTurns} turns ago";
            return "  " + UiColors.Detail($"<i>last seen {time}</i>");
        }

        /// <summary>
        /// Updates the selection panel for a single character.
        /// </summary>
        public void UpdateSelectionPanel(CtfCharacter c)
        {
            CharacterSelection[c].Refresh();
        }
        /// <summary>
        /// Updates the selection panel for all characters.
        /// </summary>
        public void UpdateSelectionPanels()
        {
            foreach (UI_CharacterSelectionPanel panel in CharacterSelection.Values) panel.Refresh();
        }

        public void SelectCharacter(CtfCharacter c)
        {
            // Character Selection
            if (CharacterSelection.TryGetValue(c, out UI_CharacterSelectionPanel panel)) panel.SetSelected(true);

            // Character Label
            c.UI_Label.SetSelected(true);

            // Abilities, sorted by group. The ones that would look the same share a button
            ContextMenu.Instance.Hide(); // Its abilities can be outdated
            AbilitiesContainer.SetActive(true);
            HelperFunctions.DestroyAllChildredImmediately(AbilitiesContainer);
            AbilityGroup? previousGroup = null;
            foreach (IGrouping<(AbilityDef, Sprite), Action_UseAbility> abilities in c.ShownAbilities.OrderBy(a => a.Def.Group).GroupBy(a => (a.Def, a.Icon)))
            {
                AbilityGroup group = abilities.Key.Item1.Group;
                if (previousGroup != null && group != previousGroup) AddAbilityGroupSpacing();
                previousGroup = group;

                UI_CharacterAction actionBtn = Instantiate(CharacterActionButtonPrefab, AbilitiesContainer.transform);
                actionBtn.Init(abilities.ToList());
            }
        }
        private void AddAbilityGroupSpacing()
        {
            RectTransform spacing = new GameObject("spacing", typeof(RectTransform)).GetComponent<RectTransform>();
            spacing.SetParent(AbilitiesContainer.transform, worldPositionStays: false);
            spacing.sizeDelta = new Vector2(ABILITY_GROUP_SPACING, 0f);
        }
        public void DeselectCharacter(CtfCharacter c)
        {
            if (CharacterSelection.TryGetValue(c, out UI_CharacterSelectionPanel panel)) panel.SetSelected(false);
            CharacterInfo.gameObject.SetActive(false);
            AbilitiesContainer.SetActive(false);
            ContextMenu.Instance.Hide();
            c.UI_Label.SetSelected(false);
        }

        /// <summary>
        /// Gets called every time a new turn or phase starts.
        /// </summary>
        public void UpdateTurn()
        {
            IsConfirmingEndTurn = false;
            TurnText.text = Match.TurnLabel;
        }

        /// <summary>
        /// Adds a notification at the bottom of the list. If the list is full, the oldest one gets removed. Bad ones also let the screen glow.
        /// </summary>
        public void AddNotification(Notification notification)
        {
            List<UI_Notification> shownNotifications = NotificationsContainer.GetComponentsInChildren<UI_Notification>(includeInactive: true).ToList();

            UI_Notification replaced = notification.Def.ReplaceGroup != null ? shownNotifications.FirstOrDefault(n => n.Notification.Def.ReplaceGroup == notification.Def.ReplaceGroup && n.Notification.Entity == notification.Entity) : null;
            if (replaced == null && shownNotifications.Count >= MAX_NOTIFICATIONS) replaced = shownNotifications[0];
            if (replaced != null) DestroyImmediate(replaced.gameObject);

            UI_Notification element = Instantiate(NotificationPrefab, NotificationsContainer.transform);
            element.Init(Match, notification);

            if (NotificationHistory.IsShown) NotificationHistory.AddNotification(notification);
            if (notification.Def.Sentiment == Sentiment.Bad) ScreenGlow.Play(UiColors.BAD);
        }

        /// <summary>
        /// Removes notifications from the list. They are still in the history.
        /// </summary>
        public void RemoveNotifications(List<Notification> notifications)
        {
            foreach (UI_Notification element in NotificationsContainer.GetComponentsInChildren<UI_Notification>(includeInactive: true))
            {
                if (notifications.Contains(element.Notification)) DestroyImmediate(element.gameObject);
            }
        }

        /// <summary>
        /// Shows either the history with all notifications, or the normal list in the same place.
        /// </summary>
        private void ShowNotificationHistory(bool show)
        {
            if (show) NotificationHistory.Show(Match);
            else NotificationHistory.Hide();

            NotificationsContainer.SetActive(!show);
            NotificationHistoryButton.SetToggle(show);
        }

        /// <summary>
        /// Shows a text until it gets hidden or replaced, or only for the given amount of seconds.
        /// </summary>
        public void ShowCenterNotification(string text, Color color, float duration = -1f)
        {
            CenterNotificationTimeLeft = duration;
            CenterNotificationContainer.SetActive(true);
            CenterNotificationText.text = text;
            CenterNotificationText.color = color;
        }
        public void HideCenterNotification()
        {
            CenterNotificationTimeLeft = -1f;
            CenterNotificationContainer.SetActive(false);
        }

        /// <summary>
        /// Shows the name of the phase that just started. Has to be noticed also by a player that is waiting for the other one.
        /// </summary>
        public void ShowPhaseStart()
        {
            ShowCenterNotification($"<size={PHASE_MESSAGE_SIZE}%>{Match.TurnLabel}</size>", Color.cyan, PHASE_MESSAGE_DURATION);
            ScreenGlow.Play(UiColors.IMPORTANT);
        }

        public void ShowEndGameScreen(string text)
        {
            MatchMenu.Hide();
            ContextMenu.Instance.Hide();
            GameOverPanel.gameObject.SetActive(true);
            GameOverPanel.Text.text = text;
        }

        public void OnSetDevMode(bool active)
        {
            CharacterInfo.Redraw(); // Has more options in dev mode
            if(active)
            {
                DevModeButton.GetComponent<Image>().color = Color.white;
                DevModeButton.GetComponentInChildren<TextMeshProUGUI>().color = Color.black;
            }
            else
            {
                DevModeButton.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.2f);
                DevModeButton.GetComponentInChildren<TextMeshProUGUI>().color = new Color(1f, 1f, 1f, 0.2f);
            }
        }
    }
}
