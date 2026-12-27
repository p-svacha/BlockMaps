using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CaptureTheFlag
{
    public class CtfItem_Apple : CtfItem
    {
        public override void TriggerConsumeEffect()
        {
            Holder.AddStamina(20);
        }
    }
}
