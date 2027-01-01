using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// An item that has grown on an entity and wasn't taken yet. Only becomes an entity itself when someone picks it.
    /// </summary>
    public class GrownItem
    {
        public int VariantIndex { get; private set; }

        /// <summary>
        /// How it is shown on the entity. Always at the same attachment point, no matter what happens to the others.
        /// </summary>
        public Attachment Attachment { get; private set; }

        public GrownItem(int variantIndex, Attachment attachment)
        {
            VariantIndex = variantIndex;
            Attachment = attachment;
        }
    }
}
