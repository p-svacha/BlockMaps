using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using BlockmapFramework;
using CaptureTheFlag.UI;

/// <summary>
/// One-time setup that rebuilds the character info panel in the CTF scene. Can be deleted after it has been executed and the scene is saved.
/// </summary>
public static class CharacterInfoPanelSetup
{
    private const string SCENE_PATH = "Assets/Scenes/CaptureTheFlag.unity";
    private const string STAR_PATH = "Assets/Resources/CaptureTheFlag/Icons/Star.png";
    private const string SKILL_ROW_PATH = "Assets/Scripts/CaptureTheFlag/UI/Match/CharacterInfo/SkillRow.prefab";
    private const string VALUE_ROW_PATH = "Assets/Scripts/UIBase/ValueRow/ValueRow.prefab";

    private static readonly Color TEXT_COLOR = new Color32(0xB3, 0xB7, 0xFA, 0xFF);

    [MenuItem("Tools/Setup CTF Character Info Panel")]
    public static void Execute()
    {
        if (EditorApplication.isPlaying) throw new System.Exception("Leave play mode first.");
        if (EditorSceneManager.GetActiveScene().path != SCENE_PATH)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(SCENE_PATH);
        }

        UI_CharacterInfo info = Resources.FindObjectsOfTypeAll<UI_CharacterInfo>().First(x => x.gameObject.scene.path == SCENE_PATH);
        Transform background = info.transform.Find("InfoBackground");
        if (background.Find("Description") == null) throw new System.Exception("The panel has already been set up.");

        // Assets
        UI_SkillRow skillRowPrefab = CreateSkillRowPrefab(LoadStarSprite());
        RemoveValueBar();

        // Panel
        info.GetComponent<RectTransform>().sizeDelta = new Vector2(300f, 172f);
        VerticalLayoutGroup layout = background.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(7, 7, 6, 6);
        layout.spacing = 6f;
        layout.childForceExpandHeight = false;
        background.Find("Header").GetComponent<LayoutElement>().preferredHeight = 22f;

        // Remove description and old skill panel
        Object.DestroyImmediate(background.Find("Description").gameObject);
        Object.DestroyImmediate(background.Find("Skills").gameObject);

        // Bars & item
        Transform barsAndItem = background.Find("Bars + Item");
        barsAndItem.GetComponent<LayoutElement>().preferredHeight = 40f;
        RectTransform bars = (RectTransform)barsAndItem.Find("Bars");
        bars.anchorMax = Vector2.one;
        SetOffsets(bars, 0f, 0f, 48f, 0f);
        SetupBar(bars.Find("Actions"));
        SetupBar(bars.Find("Stamina"));

        Object.DestroyImmediate(barsAndItem.Find("Item/ItemTitle").gameObject);
        ((RectTransform)barsAndItem.Find("Item/ItemImage")).sizeDelta = new Vector2(40f, 40f);
        ((RectTransform)barsAndItem.Find("Item/ItemImage/ItemOuterFrame/ItemInnerFrame")).sizeDelta = new Vector2(-2f, -2f);

        // Separator
        RectTransform separator = CreateUiObject("Separator", background);
        separator.gameObject.AddComponent<LayoutElement>().preferredHeight = 1f;
        Image separatorImage = separator.gameObject.AddComponent<Image>();
        separatorImage.color = new Color(TEXT_COLOR.r, TEXT_COLOR.g, TEXT_COLOR.b, 0.3f);
        separatorImage.raycastTarget = false;

        // Skills
        RectTransform skills = CreateUiObject("Skills", background);
        skills.gameObject.AddComponent<LayoutElement>().preferredHeight = 76f;
        HorizontalLayoutGroup columns = skills.gameObject.AddComponent<HorizontalLayoutGroup>();
        columns.spacing = 20f;
        columns.childControlWidth = true;
        columns.childControlHeight = true;
        columns.childForceExpandWidth = true;
        columns.childForceExpandHeight = true;

        info.GeneralSkillsContainer = CreateSkillColumn("GeneralSkills", skills);
        info.MovementSkillsContainer = CreateSkillColumn("MovementSkills", skills);
        info.SkillRowPrefab = skillRowPrefab;

        EditorUtility.SetDirty(info);
        EditorSceneManager.MarkSceneDirty(info.gameObject.scene);
        Debug.Log("Character info panel has been set up. Save the scene to keep it.");
    }

    private static Sprite LoadStarSprite()
    {
        AssetDatabase.ImportAsset(STAR_PATH);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(STAR_PATH);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = true; // Displayed much smaller than the texture
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(STAR_PATH);
    }

    private static UI_SkillRow CreateSkillRowPrefab(Sprite star)
    {
        RectTransform row = CreateUiObject("SkillRow", null);
        row.sizeDelta = new Vector2(130f, 19f);
        row.gameObject.AddComponent<Image>().color = Color.clear; // So the tooltip works on the whole row
        UI_SkillRow skillRow = row.gameObject.AddComponent<UI_SkillRow>();
        skillRow.Tooltip = row.gameObject.AddComponent<TooltipTarget>();
        skillRow.FilledStarColor = new Color32(0xFF, 0xCF, 0x4A, 0xFF);
        skillRow.EmptyStarColor = new Color(TEXT_COLOR.r, TEXT_COLOR.g, TEXT_COLOR.b, 0.2f);

        RectTransform label = CreateUiObject("LabelText", row);
        SetAnchors(label, Vector2.zero, Vector2.one);
        SetOffsets(label, 0f, 0f, 50f, 0f);
        TextMeshProUGUI text = label.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/UI/Fonts/Utendo-Regular SDF.asset");
        text.fontSize = 13f;
        text.color = TEXT_COLOR;
        text.alignment = TextAlignmentOptions.Left;
        text.raycastTarget = false;
        text.text = "Skill";
        skillRow.LabelText = text;

        skillRow.Stars = new List<Image>();
        for (int i = 0; i < CaptureTheFlag.SkillDef.MAX_LEVEL; i++)
        {
            RectTransform starTransform = CreateUiObject($"Star{i + 1}", row);
            SetAnchors(starTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            starTransform.pivot = new Vector2(1f, 0.5f);
            starTransform.sizeDelta = new Vector2(15f, 15f);
            starTransform.anchoredPosition = new Vector2(-16f * (CaptureTheFlag.SkillDef.MAX_LEVEL - 1 - i), 0f);
            Image image = starTransform.gameObject.AddComponent<Image>();
            image.sprite = star;
            image.raycastTarget = false;
            skillRow.Stars.Add(image);
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(row.gameObject, SKILL_ROW_PATH);
        Object.DestroyImmediate(row.gameObject);
        return prefab.GetComponent<UI_SkillRow>();
    }

    /// <summary>
    /// The bar behind the value was only used for skills.
    /// </summary>
    private static void RemoveValueBar()
    {
        GameObject prefab = PrefabUtility.LoadPrefabContents(VALUE_ROW_PATH);
        Transform valueBar = prefab.transform.Find("Value/ValueBar");
        if (valueBar != null) Object.DestroyImmediate(valueBar.gameObject);
        PrefabUtility.SaveAsPrefabAsset(prefab, VALUE_ROW_PATH);
        PrefabUtility.UnloadPrefabContents(prefab);
    }

    /// <summary>
    /// Puts label, bar and regeneration of a bar next to each other in one line.
    /// </summary>
    private static void SetupBar(Transform row)
    {
        RectTransform label = (RectTransform)row.Find("Label");
        SetAnchors(label, Vector2.zero, new Vector2(0f, 1f));
        SetOffsets(label, 0f, 0f, -60f, 0f);
        label.GetComponent<TextMeshProUGUI>().fontSize = 13f;

        RectTransform bar = (RectTransform)row.Find("Bar");
        SetAnchors(bar, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f));
        bar.pivot = new Vector2(0.5f, 0.5f);
        SetOffsets(bar, 60f, -7f, 54f, -7f);
        ((RectTransform)bar.Find("BarBackground")).sizeDelta = new Vector2(-2f, -2f);
        TextMeshProUGUI barText = bar.GetComponent<UI_ProgressBar>().ProgressText;
        barText.fontSize = 11f;

        RectTransform sublabel = (RectTransform)row.Find("Sublabel");
        SetAnchors(sublabel, new Vector2(1f, 0f), Vector2.one);
        SetOffsets(sublabel, -48f, 0f, 0f, 0f);
        sublabel.GetComponent<TextMeshProUGUI>().fontSize = 11f;
    }

    private static GameObject CreateSkillColumn(string name, Transform parent)
    {
        RectTransform column = CreateUiObject(name, parent);
        VerticalLayoutGroup layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return column.gameObject;
    }

    private static RectTransform CreateUiObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.layer = LayerMask.NameToLayer("UI");
        obj.transform.SetParent(parent, worldPositionStays: false);
        return obj.GetComponent<RectTransform>();
    }

    private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
    }

    /// <summary>
    /// Sets the distance to the anchors on each side.
    /// </summary>
    private static void SetOffsets(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }
}
