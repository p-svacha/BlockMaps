using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CaptureTheFlag.UI
{
    /// <summary>
    /// The menu that opens with Esc during a match. The match continues in the background.
    /// </summary>
    public class UI_MatchMenu : MonoBehaviour
    {
        private CtfMatch Match;

        [Header("Elements")]
        public Button ResumeButton;
        public Button MainMenuButton;
        public Button QuitButton;

        private void Awake()
        {
            ResumeButton.onClick.AddListener(Hide);
            MainMenuButton.onClick.AddListener(() => Match.Game.GoToMainMenu());
            QuitButton.onClick.AddListener(() => Application.Quit());
        }

        public void Init(CtfMatch match)
        {
            Match = match;
        }

        public void Toggle() => gameObject.SetActive(!gameObject.activeSelf);
        public void Hide() => gameObject.SetActive(false);
    }
}
