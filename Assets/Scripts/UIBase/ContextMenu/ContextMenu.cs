using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A list of options next to the mouse. Any click closes it. While it is open, nothing behind it reacts to the mouse.
/// </summary>
public class ContextMenu : MonoBehaviour
{
    private const int MOUSE_OFFSET = 5; // px
    private const int SCREEN_EDGE_OFFSET = 5; // px
    private bool GotInitializedThisTurn;
    private GameObject Blocker; // Invisible and as big as the screen, so that the mouse is always over the UI while the menu is open

    public bool IsShown => gameObject.activeSelf;

    [Header("Elements")]
    public GameObject Container;

    [Header("Prefabs")]
    public UI_ContextMenuOption OptionPrefab;

    [Header("Dynamic Values")]
    public float Width;
    public float Height;

    // Singleton
    public static ContextMenu Instance;
    private void Awake()
    {
        Instance = this;
        CreateBlocker();
        Hide();
    }

    private void CreateBlocker()
    {
        Blocker = new GameObject("ContextMenuBlocker", typeof(RectTransform), typeof(Image));
        Blocker.GetComponent<Image>().color = Color.clear;

        RectTransform rect = Blocker.GetComponent<RectTransform>();
        rect.SetParent(transform.parent, worldPositionStays: false);
        rect.SetSiblingIndex(transform.GetSiblingIndex()); // Right behind the menu
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
    }

    public void Show(List<ContextMenuOption> options)
    {
        GotInitializedThisTurn = true;

        // Remove all previous option entries
        HelperFunctions.DestroyAllChildredImmediately(Container);

        // Add new option entries
        foreach(ContextMenuOption option in options)
        {
            UI_ContextMenuOption optionButton = Instantiate(OptionPrefab, Container.transform);
            optionButton.Init(this, option);
        }

        // Show
        Blocker.SetActive(true);
        gameObject.SetActive(true);

        // Reposition
        LayoutRebuilder.ForceRebuildLayoutImmediate(GetComponent<RectTransform>()); // Else it still has its previous size
        Reposition();
    }

    public void Hide()
    {
        Blocker.SetActive(false);
        gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if ((Input.GetMouseButtonUp(0) || Input.GetMouseButtonUp(1)) && !GotInitializedThisTurn)
        {
            Hide();
        }

        GotInitializedThisTurn = false;
    }

    private void Reposition()
    {
        RectTransform rect = GetComponent<RectTransform>();
        Vector3 position = Input.mousePosition + new Vector3(MOUSE_OFFSET, MOUSE_OFFSET, 0);

        // Fit on screen
        Width = rect.rect.width * rect.lossyScale.x;
        Height = rect.rect.height * rect.lossyScale.y;

        // If it would go off the right edge, nudge left
        if (position.x + Width > Screen.width - SCREEN_EDGE_OFFSET)
            position.x = Screen.width - Width - SCREEN_EDGE_OFFSET;

        // If it would go off the bottom, nudge up
        if (position.y - Height < SCREEN_EDGE_OFFSET)
            position.y = Height + SCREEN_EDGE_OFFSET;

        transform.position = position;
    }
}
