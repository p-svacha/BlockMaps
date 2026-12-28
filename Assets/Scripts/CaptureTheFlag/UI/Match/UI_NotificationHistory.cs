using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CaptureTheFlag.UI
{
    /// <summary>
    /// Shows all notifications of the match with their texts, also the ones that the player removed from the list.
    /// </summary>
    public class UI_NotificationHistory : MonoBehaviour
    {
        private CtfMatch Match;
        public bool IsShown => gameObject.activeSelf;

        [Header("Elements")]
        public ScrollRect ScrollRect;
        public GameObject Container;

        [Header("Prefabs")]
        public UI_Notification NotificationPrefab;

        public void Show(CtfMatch match)
        {
            Match = match;

            HelperFunctions.DestroyAllChildredImmediately(Container);
            gameObject.SetActive(true);
            foreach (Notification notification in Match.Notifications) AddElement(notification);
            ScrollToNewest();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void AddNotification(Notification notification)
        {
            AddElement(notification);
            ScrollToNewest();
        }

        private void AddElement(Notification notification)
        {
            UI_Notification element = Instantiate(NotificationPrefab, Container.transform);
            element.Init(Match, notification, isInHistory: true);
        }

        private void ScrollToNewest()
        {
            Canvas.ForceUpdateCanvases(); // Else the size of the content isn't up to date yet
            ScrollRect.verticalNormalizedPosition = 0f;
        }
    }
}
