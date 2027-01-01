using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;


public class TooltipTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public const float DELAY = 0.5f; // seconds

    public Tooltip.TooltipType Type;
    public string Title;
    public string Text;

    [HideInInspector] public bool IsFocussed;
    [HideInInspector] public float CurrentDelay;

    public void OnPointerEnter(PointerEventData eventData)
    {
        IsFocussed = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideTooltip();
    }

    private void OnDisable()
    {
        if (IsFocussed && Tooltip.Instance != null) HideTooltip(); // Else the tooltip would stay when this gets removed while hovered
    }

    private void Update()
    {
        if(IsFocussed)
        {
            if(CurrentDelay < DELAY) CurrentDelay += Time.deltaTime;
            else ShowTooltip();
        }
    }

    private void ShowTooltip()
    {
        if (Tooltip.Instance.gameObject.activeSelf) return;

        Tooltip.Instance.gameObject.SetActive(true);
        Tooltip.Instance.Init(Type, Title, Text);
    }

    public void HideTooltip()
    {
        IsFocussed = false;
        CurrentDelay = 0;
        Tooltip.Instance.gameObject.SetActive(false);
    }
}

