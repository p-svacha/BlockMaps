using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Lets an entity grow items over time, that characters can then pick or consume.
    /// <br/>The entity needs as many attachment points of the type Fruit as it can have items.
    /// </summary>
    public class CompProperties_GrowsItems : CompProperties
    {
        public CompProperties_GrowsItems()
        {
            CompClass = typeof(Comp_GrowsItems);
        }

        /// <summary>
        /// The consumable that grows. If it has several variants, each one grows as a random one.
        /// </summary>
        public EntityDef Item { get; init; } = null;

        /// <summary>
        /// What is shown on the entity for each item, in the color of its variant.
        /// </summary>
        public AttachmentProperties Attachment { get; init; } = null;

        /// <summary>
        /// How many items there can be at most at the same time.
        /// </summary>
        public int MaxItems { get; init; } = 1;

        /// <summary>
        /// How many items there can be at most when the entity is created. The amount is random.
        /// </summary>
        public int MaxItemsAtStart { get; init; } = 0;

        /// <summary>
        /// How many turns it takes until the next item has grown. The amount is random each time.
        /// </summary>
        public int MinTurns { get; init; } = 1;
        public int MaxTurns { get; init; } = 1;

        public override bool Validate(EntityDef parent)
        {
            if (Item == null) parent.ThrowValidationError("Entities that grow items must have an Item.");
            CompProperties_CtfItem itemProps = Item.GetCompProperties<CompProperties_CtfItem>();
            if (itemProps.Category != ItemCategoryDefOf.Consumable || itemProps.UsableBy != null) parent.ThrowValidationError("Items that grow must be consumables that everyone can use.");
            if (Attachment == null) parent.ThrowValidationError("Entities that grow items must have an Attachment for them.");
            if (!parent.RenderProperties.AttachmentPoints.TryGetValue(Attachment.Point, out List<AttachmentPoint> points) || points.Count < MaxItems) parent.ThrowValidationError($"Entities that grow items must have an attachment point {Attachment.Point} for each of the {MaxItems} items.");
            if (MaxItemsAtStart > MaxItems) parent.ThrowValidationError("MaxItemsAtStart can't be higher than MaxItems.");
            if (MinTurns < 1 || MaxTurns < MinTurns) parent.ThrowValidationError("MinTurns must be at least 1 and not higher than MaxTurns.");

            return base.Validate(parent);
        }

        public override CompProperties Clone()
        {
            return new CompProperties_GrowsItems()
            {
                CompClass = this.CompClass,
                Item = this.Item,
                Attachment = this.Attachment,
                MaxItems = this.MaxItems,
                MaxItemsAtStart = this.MaxItemsAtStart,
                MinTurns = this.MinTurns,
                MaxTurns = this.MaxTurns,
            };
        }
    }
}
