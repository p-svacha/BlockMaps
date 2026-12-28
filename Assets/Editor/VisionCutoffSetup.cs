using CaptureTheFlag;
using CaptureTheFlag.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time setup: adds the buttons for the altitude of the vision cutoff to the Capture The Flag scene, and a tooltip. Also saves the scene. Can be deleted afterwards.
/// </summary>
public static class VisionCutoffSetup
{
    [MenuItem("Tools/Setup Vision Cutoff")]
    public static void Execute()
    {
        CtfMatchUi ui = Object.FindFirstObjectByType<CtfMatchUi>(FindObjectsInactive.Include);
        if (ui == null) throw new System.Exception("Open the scene CaptureTheFlag first.");
        if (ui.VisionCutoffAltitudeButtons != null) throw new System.Exception("The buttons already exist.");

        // Container to the left of the vision cutoff button
        RectTransform container = CreateRect("VisionCutoffAltitudeButtons", ui.VisionCutoffButton.transform.parent);
        container.SetSiblingIndex(ui.VisionCutoffButton.transform.GetSiblingIndex());
        container.sizeDelta = new Vector2(24f, 0f);
        VerticalLayoutGroup layout = container.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 2f;
        layout.childControlWidth = layout.childControlHeight = layout.childForceExpandWidth = layout.childForceExpandHeight = true;
        ui.VisionCutoffAltitudeButtons = container.gameObject;

        // Buttons
        ui.VisionCutoffUpButton = CreateButton(ui, "Up", rotation: 0f);
        ui.VisionCutoffDownButton = CreateButton(ui, "Down", rotation: 180f);

        // Tooltip
        TooltipTarget tooltip = ui.VisionCutoffButton.gameObject.AddComponent<TooltipTarget>();
        tooltip.Type = Tooltip.TooltipType.TextOnly;
        tooltip.Text = "Hides everything above a certain height. Alt + Scroll to change it.";

        EditorUtility.SetDirty(ui);
        EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
        EditorSceneManager.SaveScene(ui.gameObject.scene);
        Debug.Log("The vision cutoff buttons have been added and the scene has been saved.");
    }

    /// <summary>
    /// Creates a small button with an arrow, in the same colors as the vision cutoff button.
    /// </summary>
    private static Button CreateButton(CtfMatchUi ui, string name, float rotation)
    {
        RectTransform rect = CreateRect(name, ui.VisionCutoffAltitudeButtons.transform);
        Image frame = rect.gameObject.AddComponent<Image>();
        frame.color = ui.VisionCutoffButton.GetComponent<Image>().color;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = frame;

        RectTransform inner = CreateRect("InnerFrame", rect);
        inner.anchorMin = Vector2.zero;
        inner.anchorMax = Vector2.one;
        inner.sizeDelta = new Vector2(-2f, -2f);
        inner.gameObject.AddComponent<Image>().color = ui.VisionCutoffButton.OffColor;

        RectTransform arrow = CreateRect("Arrow", rect);
        arrow.sizeDelta = new Vector2(10f, 10f);
        arrow.localRotation = Quaternion.Euler(0f, 0f, rotation);
        RawImage image = arrow.gameObject.AddComponent<RawImage>();
        image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/CaptureTheFlag/Textures/Arrow.png");
        if (image.texture == null) throw new System.Exception("Arrow texture not found.");
        image.color = UiColors.IMPORTANT;

        return button;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.layer = LayerMask.NameToLayer("UI");
        obj.transform.SetParent(parent, worldPositionStays: false);
        return obj.GetComponent<RectTransform>();
    }
}
