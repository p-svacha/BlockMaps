using BlockmapFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    /// <summary>
    /// Where an item comes from that a character takes or consumes. Only needed to show it, see ItemAnimation.
    /// </summary>
    public class ItemOrigin
    {
        /// <summary>
        /// What has to be seen to know that the item was there.
        /// </summary>
        public IVisionTarget Target { get; private set; }

        /// <summary>
        /// The center of the item.
        /// </summary>
        public Vector3 Position { get; private set; }

        /// <summary>
        /// If true, the model of the item couldn't be seen there, so it has to grow at the start.
        /// </summary>
        public bool IsHidden { get; private set; }

        public ItemOrigin(IVisionTarget target, Vector3 position, bool isHidden)
        {
            Target = target;
            Position = position;
            IsHidden = isHidden;
        }

        /// <summary>
        /// For items that lie in the world. Has to be created while the item is still there.
        /// </summary>
        public static ItemOrigin OnGround(Entity item) => new ItemOrigin(item.OriginNode, item.GetWorldCenter(), isHidden: false);

        /// <summary>
        /// For items that the character already has or finds.
        /// </summary>
        public static ItemOrigin Held(CtfCharacter character) => new ItemOrigin(character, character.HeadPosition, isHidden: true);
    }
}
