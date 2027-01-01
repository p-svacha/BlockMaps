using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;


public class Tooltip : MonoBehaviour
{
    // Singleton
    public static Tooltip Instance;
    private void Awake()
    {
        Instance = this;
        gameObject.SetActive(false);
    }

    [Header("Elements")]
    public TextMeshProUGUI Title;
    public TextMeshProUGUI Text;

    public float Width;
    public float Height;

    private const int MAX_WIDTH = 220; // px
    private const int MOUSE_OFFSET = 5; // px
    private const int SCREEN_EDGE_OFFSET = 5; // px

    public void Init(TooltipType type, string title, string text, int maxWidth = MAX_WIDTH)
    {
        // Show it first, because the size can't be calculated while it is inactive
        gameObject.SetActive(true);

        // Show/hide title text
        Title.gameObject.SetActive(type == TooltipType.TitleAndText);
        Title.text = title;
        Text.text = text;

        RectTransform rect = GetComponent<RectTransform>();

        // 1) Force a max width initially
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, maxWidth);

        // 2) Update the TMP text so it wraps if necessary
        Title.ForceMeshUpdate();
        Text.ForceMeshUpdate();

        // 3) Measure the actual space needed *after* wrapping
        float neededWidth = Mathf.Max(Title.preferredWidth + 10, Text.preferredWidth + 10);

        // 4) Clamp the width if the content is smaller than max width
        float finalWidth = Mathf.Min(neededWidth, maxWidth);
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, finalWidth);

        // 5) Calculate the height now, else the initial placement would still use the one of the previous text
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        RepositionTooltip();
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void Update()
    {
        // If the tooltip is active, keep it following the mouse
        if (gameObject.activeSelf)
        {
            RepositionTooltip();
        }
    }

    /// <summary>
    /// Reposition the tooltip near the mouse, clamping to screen edges.
    /// </summary>
    private void RepositionTooltip()
    {
        RectTransform rect = GetComponent<RectTransform>();
        Vector3 position = Input.mousePosition + new Vector3(MOUSE_OFFSET, MOUSE_OFFSET, 0);

        // Fit on screen (the mouse position is in screen pixels, the rect in canvas units)
        Width = rect.rect.width * rect.lossyScale.x;
        Height = rect.rect.height * rect.lossyScale.y;

        // If tooltip would go off the right edge, nudge left
        if (position.x + Width > Screen.width - SCREEN_EDGE_OFFSET)
            position.x = Screen.width - Width - SCREEN_EDGE_OFFSET;

        // If it would go off the top
        if (position.y + Height > Screen.height - SCREEN_EDGE_OFFSET)
            position.y = Screen.height - Height - SCREEN_EDGE_OFFSET;

        transform.position = position;
    }


    public enum TooltipType
    {
        TitleAndText,
        TextOnly
    }
}

