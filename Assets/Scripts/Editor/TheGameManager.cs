using MissionGrammar;
using ShapeGrammar;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor window (Tools/Manager) to browse, edit, create and delete mission and space rules.
/// </summary>
public class TheGameManager : EditorWindow
{
    private const float MenuWidth = 220f;

    private ManagerState managerState;

    private readonly DrawSelected<MissionRuleScriptableObject> drawMissionRules =
        new DrawSelected<MissionRuleScriptableObject>(Constants.MISSION_RULES_PATH);

    private readonly DrawSelected<SpaceRuleScriptableObject> drawSpaceRules =
        new DrawSelected<SpaceRuleScriptableObject>(Constants.SPACE_RULES_PATH);

    [MenuItem("Tools/Manager")]
    public static void OpenWindow()
    {
        GetWindow<TheGameManager>("The Manager").Show();
    }

    private IDrawSelected Current =>
        managerState == ManagerState.missionRules ? (IDrawSelected)drawMissionRules : drawSpaceRules;

    private void OnEnable()
    {
        drawMissionRules.Refresh();
        drawSpaceRules.Refresh();
    }

    private void OnDisable()
    {
        drawMissionRules.Dispose();
        drawSpaceRules.Dispose();
    }

    private void OnProjectChange()
    {
        drawMissionRules.Refresh();
        drawSpaceRules.Refresh();
        Repaint();
    }

    private void OnGUI()
    {
        GUILayout.Space(4f);
        GUILayout.Label("The Manager", new GUIStyle(EditorStyles.boldLabel)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 14
        });
        GUILayout.Label("Editor tool to aid creation of missions", new GUIStyle(EditorStyles.centeredGreyMiniLabel));
        EditorGUILayout.Space();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Manager View", GUILayout.Width(100f));
        managerState = (ManagerState)GUILayout.Toolbar((int)managerState,
            new[] { ObjectNames.NicifyVariableName(ManagerState.missionRules.ToString()),
                    ObjectNames.NicifyVariableName(ManagerState.spaceRules.ToString()) });
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space();

        Current.DrawToolbar();
        EditorGUILayout.Space();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.BeginVertical(GUILayout.Width(MenuWidth));
        Current.DrawMenu();
        EditorGUILayout.EndVertical();

        EditorGUILayout.BeginVertical();
        Current.DrawSelectedEditor();
        EditorGUILayout.EndVertical();
        EditorGUILayout.EndHorizontal();
    }

    public enum ManagerState
    {
        missionRules,
        spaceRules
    }
}

public interface IDrawSelected
{
    void DrawToolbar();
    void DrawMenu();
    void DrawSelectedEditor();
}

public class DrawSelected<T> : IDrawSelected where T : ScriptableObject
{
    public T selected;

    private readonly string path;
    private List<T> assets = new List<T>();
    private Editor cachedEditor;
    private Vector2 menuScroll;
    private Vector2 editorScroll;

    public DrawSelected(string path)
    {
        this.path = path.TrimEnd('/');
    }

    /// <summary>Reloads the assets of type T located directly in the rules folder.</summary>
    public void Refresh()
    {
        assets = !AssetDatabase.IsValidFolder(path)
            ? new List<T>()
            : AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { path })
                .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
                .Where(p => Path.GetDirectoryName(p)?.Replace('\\', '/') == path)
                .Select(p => AssetDatabase.LoadAssetAtPath<T>(p))
                .Where(a => a != null)
                .OrderBy(a => a.name)
                .ToList();

        if (selected == null)
        {
            DestroyEditor();
        }
    }

    public void Dispose()
    {
        DestroyEditor();
    }

    public void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.7f, 0.7f, 1f);
        if (GUILayout.Button("Create New"))
        {
            CreateNew();
        }

        GUI.backgroundColor = new Color(1f, 0.7f, 0.7f);
        using (new EditorGUI.DisabledScope(selected == null))
        {
            if (GUILayout.Button("Delete Selected"))
            {
                DeleteSelected();
            }
        }
        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();
    }

    public void DrawMenu()
    {
        EditorGUILayout.LabelField("Rules", EditorStyles.boldLabel);
        menuScroll = EditorGUILayout.BeginScrollView(menuScroll, EditorStyles.helpBox);
        foreach (T asset in assets)
        {
            if (asset == null)
            {
                continue;
            }

            bool isSelected = asset == selected;
            bool clicked = GUILayout.Toggle(isSelected, asset.name, EditorStyles.toolbarButton);
            if (clicked && !isSelected)
            {
                SetSelected(asset);
                GUI.FocusControl(null);
            }
        }
        EditorGUILayout.EndScrollView();
    }

    public void DrawSelectedEditor()
    {
        if (selected == null)
        {
            EditorGUILayout.HelpBox("Select a rule on the left, or create a new one.", MessageType.Info);
            return;
        }

        Editor.CreateCachedEditor(selected, null, ref cachedEditor);
        editorScroll = EditorGUILayout.BeginScrollView(editorScroll);
        cachedEditor.OnInspectorGUI();
        EditorGUILayout.EndScrollView();
    }

    public void CreateNew()
    {
        ScriptableObjectCreator.ShowDialog<T>(path, obj =>
        {
            Refresh();
            SetSelected(obj);
        });
    }

    public void DeleteSelected()
    {
        if (selected == null)
        {
            return;
        }

        string assetPath = AssetDatabase.GetAssetPath(selected);
        if (!EditorUtility.DisplayDialog("Delete rule", $"Delete '{assetPath}'?", "Delete", "Cancel"))
        {
            return;
        }

        selected = null;
        DestroyEditor();
        AssetDatabase.DeleteAsset(assetPath);
        AssetDatabase.SaveAssets();
        Refresh();
    }

    public void SetSelected(object item)
    {
        if (item is T attempt)
        {
            selected = attempt;
        }
    }

    private void DestroyEditor()
    {
        if (cachedEditor != null)
        {
            Object.DestroyImmediate(cachedEditor);
            cachedEditor = null;
        }
    }
}
