using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockmapFramework
{
    /// <summary>
    /// A single value of an entity that is displayed in the UI, for example a skill or an attribute.
    /// </summary>
    public class EntityInfoEntry
    {
        public string Label { get; private set; }
        public string Value { get; private set; }
        public string Details { get; private set; }

        public EntityInfoEntry(string label, string value, string details)
        {
            Label = label;
            Value = value;
            Details = details;
        }
    }
}
