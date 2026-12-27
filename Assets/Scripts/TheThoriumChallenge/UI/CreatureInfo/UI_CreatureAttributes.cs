using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace TheThoriumChallenge
{
    public class UI_CreatureAttributes : MonoBehaviour
    {
        [Header("Elements")]
        [FormerlySerializedAs("SkillListContainer")]
        public GameObject Container;

        [Header("Prefabs")]
        [FormerlySerializedAs("SkillRowPrefab")]
        public UI_ValueRow RowPrefab;

        public void Init(Creature creature)
        {
            HelperFunctions.DestroyAllChildredImmediately(Container);

            foreach (EntityInfoEntry entry in creature.GetInfoEntries())
            {
                UI_ValueRow row = Instantiate(RowPrefab, Container.transform);
                row.Init(entry);
            }
        }
    }
}
