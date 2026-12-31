using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ContextMenuOption
{
    public string Label { get; private set; }
    public System.Action Action { get; private set; }

    /// <summary>
    /// If false, the option is shown but can't be clicked.
    /// </summary>
    public bool IsEnabled { get; private set; }

    /// <summary>
    /// Gets called with true when the mouse enters the option, and with false when it leaves or the menu closes.
    /// </summary>
    public Action<bool> OnHover { get; private set; }

    public ContextMenuOption(string label, Action action, bool isEnabled = true, Action<bool> onHover = null)
    {
        Label = label;
        Action = action;
        IsEnabled = isEnabled;
        OnHover = onHover;
    }
}
