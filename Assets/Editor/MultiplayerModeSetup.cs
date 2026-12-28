using CaptureTheFlag.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-time setup: adds the dropdown for the multiplayer mode to the lobby in the Capture The Flag scene. Also saves the scene. Can be deleted afterwards.
/// </summary>
public static class MultiplayerModeSetup
{
    [MenuItem("Tools/Setup Multiplayer Mode")]
    public static void Execute()
    {
        UI_Lobby lobby = Object.FindFirstObjectByType<UI_Lobby>(FindObjectsInactive.Include);
        if (lobby == null) throw new System.Exception("Open the scene CaptureTheFlag first.");
        if (lobby.MultiplayerModeDropdown != null) throw new System.Exception("The dropdown already exists.");

        // Same kind of row as for the other settings, below the character spawns
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Scripts/CaptureTheFlag/UI/Lobby/GameSettingsRow.prefab");
        if (prefab == null) throw new System.Exception("Prefab for the row not found.");
        Transform previousRow = lobby.SpawnTypeDropdown.transform.parent;
        GameObject row = (GameObject)PrefabUtility.InstantiatePrefab(prefab, previousRow.parent);
        row.name = "MultiplayerMode";
        row.transform.SetSiblingIndex(previousRow.GetSiblingIndex() + 1);
        row.transform.Find("Label").GetComponent<TextMeshProUGUI>().text = "Multiplayer Mode";

        lobby.MultiplayerModeRow = row;
        lobby.MultiplayerModeDropdown = row.GetComponentInChildren<TMP_Dropdown>(includeInactive: true);

        EditorUtility.SetDirty(lobby);
        EditorSceneManager.MarkSceneDirty(lobby.gameObject.scene);
        EditorSceneManager.SaveScene(lobby.gameObject.scene);
        Debug.Log("The multiplayer mode dropdown has been added and the scene has been saved.");
    }
}
