#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

//
// Replacement for the [CreateAssetMenu] attribute, used by the Manager window.
//
// ScriptableObjectCreator.ShowDialog<T>(...) finds every concrete ScriptableObject type that is
// (or inherits from) T. If there is only one, it is created straight away; otherwise a menu lets
// the user pick the type. The user is then prompted for where to save the new asset, starting in
// the given default directory.
//

public static class ScriptableObjectCreator
{
    public static void ShowDialog<T>(string defaultDestinationPath, Action<T> onScriptableObjectCreated = null)
        where T : ScriptableObject
    {
        Type[] types = TypeCache.GetTypesDerivedFrom<T>()
            .Append(typeof(T))
            .Where(x => x.IsClass && !x.IsAbstract && !x.IsGenericTypeDefinition)
            .Distinct()
            .OrderBy(x => x.Name)
            .ToArray();

        if (types.Length == 0)
        {
            Debug.LogWarning($"No concrete ScriptableObject type found for {typeof(T).Name}.");
            return;
        }

        if (types.Length == 1)
        {
            CreateAsset(types[0], defaultDestinationPath, onScriptableObjectCreated);
            return;
        }

        var menu = new GenericMenu();
        foreach (Type type in types)
        {
            Type selected = type;
            menu.AddItem(new GUIContent(ObjectNames.NicifyVariableName(type.Name)), false,
                () => CreateAsset(selected, defaultDestinationPath, onScriptableObjectCreated));
        }
        menu.ShowAsContext();
    }

    private static void CreateAsset<T>(Type type, string defaultDestinationPath, Action<T> onScriptableObjectCreated)
        where T : ScriptableObject
    {
        string directory = defaultDestinationPath.TrimEnd('/');
        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
            AssetDatabase.Refresh();
        }

        string assetPath = EditorUtility.SaveFilePanelInProject(
            "Save object as",
            "New " + ObjectNames.NicifyVariableName(typeof(T).Name),
            "asset",
            "Choose where to save the new asset",
            directory);

        if (string.IsNullOrEmpty(assetPath))
        {
            return;
        }

        var obj = ScriptableObject.CreateInstance(type) as T;
        AssetDatabase.CreateAsset(obj, assetPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        onScriptableObjectCreated?.Invoke(obj);
    }
}
#endif
