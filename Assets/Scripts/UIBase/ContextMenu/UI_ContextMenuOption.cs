using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class UI_ContextMenuOption : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public ContextMenu ContextMenu { get; private set; }
    public ContextMenuOption Option;
    private bool IsHovered;

    [Header("Elements")]
    public Button Button;
    public TextMeshProUGUI Text;

    public void Init(ContextMenu contextMenu, ContextMenuOption option)
    {
        ContextMenu = contextMenu;
        Option = option;

        Text.text = option.Label;
        Button.interactable = option.IsEnabled;
        Button.onClick.AddListener(OnClick);
    }

    private void OnClick()
    {
        ContextMenu.Hide();
        Option.Action.Invoke();
    }

    public void OnPointerEnter(PointerEventData eventData) => SetHovered(true);
    public void OnPointerExit(PointerEventData eventData) => SetHovered(false);
    private void OnDisable() => SetHovered(false); // The menu can also close while hovering it

    private void SetHovered(bool value)
    {
        if (value == IsHovered) return;

        IsHovered = value;
        Option.OnHover?.Invoke(value);
    }
}
