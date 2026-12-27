using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace BlockmapFramework
{
    public class UI_EntityInfoWindow : MonoBehaviour
    {
        // Singleton
        public static UI_EntityInfoWindow Instance;
        private void Awake()
        {
            Instance = this;
            gameObject.SetActive(false);
            StatDetailsText.color = UiColors.STANDARD;
            CloseButton.onClick.AddListener(() => gameObject.SetActive(false));
        }

        [Header("Elements")]
        public TextMeshProUGUI TitleText;
        public TextMeshProUGUI DescriptionText;
        public Button CloseButton;

        public GameObject StatListContainer;
        public TextMeshProUGUI StatDetailsText;

        [Header("Prefabs")]
        public UI_EntityInfoWindow_StatRow StatRowPrefab;

        public void Show(Entity e, List<EntityInfoEntry> entries)
        {
            gameObject.SetActive(true);
            TitleText.text = e.LabelCap;
            DescriptionText.text = e.Description;

            HelperFunctions.DestroyAllChildredImmediately(StatListContainer);
            foreach (EntityInfoEntry entry in entries)
            {
                UI_EntityInfoWindow_StatRow statRow = Instantiate(StatRowPrefab, StatListContainer.transform);
                statRow.Init(this, entry);
            }

            StatDetailsText.text = "";
        }

        public void ShowDetails(EntityInfoEntry entry)
        {
            StatDetailsText.text = $"{UiColors.Highlight(entry.Label)}\n\n{entry.Details}";
        }
    }
}
