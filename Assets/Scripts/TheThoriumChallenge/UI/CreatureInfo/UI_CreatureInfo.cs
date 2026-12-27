using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockmapFramework;
using BlockmapFramework.UI;
using UnityEngine.Serialization;

namespace TheThoriumChallenge
{
    public class UI_CreatureInfo : MonoBehaviour
    {
        private Creature Creature;

        [Header("Elements")]
        public TextMeshProUGUI NameText;
        public TextMeshProUGUI LevelText;

        public GameObject ClassesContainer;

        public TextMeshProUGUI DescriptionText;
        public UI_ProgressBar HealthBar;
        [FormerlySerializedAs("SkillList")]
        public UI_CreatureAttributes Attributes;
        public Button InfoButton;

        [Header("Prefabs")]
        public UI_CreatureClassFlag ClassFlagPrefab;

        private void Awake()
        {
            gameObject.SetActive(false);
            InfoButton.onClick.AddListener(() => GameUI.Instance.EntityInfoWindow.Show(Creature, Creature.GetInfoEntries()));
        }

        public void Show(Creature creature)
        {
            Creature = creature;
            Color textColor = creature.IsPlayerControlled ? GameUI.Instance.FriendlyTextColor : GameUI.Instance.HostileTextColor;
            Color barColor = creature.IsPlayerControlled ? GameUI.Instance.FriendlyBackgroundColor : GameUI.Instance.HostileTextColor;

            NameText.text = creature.Def.LabelCap;
            NameText.color = textColor;
            LevelText.text = $"Level {creature.Level}";

            HelperFunctions.DestroyAllChildredImmediately(ClassesContainer);
            foreach(CreatureClassDef classDef in creature.Classes)
            {
                UI_CreatureClassFlag classFlag = Instantiate(ClassFlagPrefab, ClassesContainer.transform);
                classFlag.Init(classDef);
            }

            DescriptionText.text = creature.Def.Description;
            HealthBar.SetValue(creature.HP, creature.MaxHP, showText: creature.IsPlayerControlled);
            HealthBar.SetBarColor(barColor);

            Attributes.Init(creature);
        }

        public void UpdateHealthBar()
        {
            HealthBar.SetValue(Creature.HP, Creature.MaxHP, showText: Creature.IsPlayerControlled);
        }
    }
}
