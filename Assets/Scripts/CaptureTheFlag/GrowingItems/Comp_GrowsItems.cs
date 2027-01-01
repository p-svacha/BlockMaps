using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaptureTheFlag
{
    public class Comp_GrowsItems : TurnComp
    {
        private CompProperties_GrowsItems Props => (CompProperties_GrowsItems)props;

        public EntityDef Item => Props.Item;
        public int MaxItems => Props.MaxItems;

        /// <summary>
        /// All items that can be taken right now. The one that has grown first is always the next one to be taken.
        /// </summary>
        public List<GrownItem> GrownItems { get; private set; } = new();
        public GrownItem NextItem => GrownItems.FirstOrDefault();

        /// <summary>
        /// Stays the same as long as there is no space for another item.
        /// </summary>
        public int TurnsUntilNextItem { get; private set; }

        public override void OnEntityInitialized()
        {
            TurnsUntilNextItem = GetRandomTurns();
            int numItems = Random.Range(0, Props.MaxItemsAtStart + 1);
            for (int i = 0; i < numItems; i++) AddItem(GetRandomVariantIndex());
        }

        public override void OnStartTurn(CtfMatch match)
        {
            if (GrownItems.Count == MaxItems) return;

            TurnsUntilNextItem--;
            if (TurnsUntilNextItem > 0) return;

            AddItem(match.ChooseRandomly(GetRandomVariantIndex));
            TurnsUntilNextItem = match.ChooseRandomly(GetRandomTurns);
        }

        private void AddItem(int variantIndex)
        {
            int pointIndex = Enumerable.Range(0, MaxItems).First(i => GrownItems.All(item => item.Attachment.PointIndex != i));
            Color color = Item.RenderProperties.Variants.Count > 0 ? Item.RenderProperties.Variants[variantIndex].Color : Color.white;
            GrownItems.Add(new GrownItem(variantIndex, new Attachment(Props.Attachment, color, pointIndex)));
            UpdateAttachments();
        }

        /// <summary>
        /// Removes the next item from this entity and returns it.
        /// </summary>
        public GrownItem TakeNextItem()
        {
            GrownItem item = NextItem;
            GrownItems.Remove(item);
            UpdateAttachments();
            return item;
        }

        private void UpdateAttachments()
        {
            entity.SetAttachments(GrownItems.Select(i => i.Attachment).ToList());
        }

        private int GetRandomVariantIndex() => Random.Range(0, Item.RenderProperties.Variants.Count);
        private int GetRandomTurns() => Random.Range(Props.MinTurns, Props.MaxTurns + 1);

        /// <summary>
        /// Returns how many items there are as far as the given actor knows, which is the amount when they have last seen the entity.
        /// </summary>
        public int GetKnownAmount(Actor actor) => entity.GetLastSeenInfo(actor)?.Attachments.Count(a => a.Properties == Props.Attachment) ?? 0;
    }
}
