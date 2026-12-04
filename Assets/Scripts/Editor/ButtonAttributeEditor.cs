using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Fallback inspector for every MonoBehaviour that draws the default inspector
/// followed by a button for each method marked with <see cref="ButtonAttribute"/>.
/// Components with their own custom editor are unaffected.
/// </summary>
[CustomEditor(typeof(MonoBehaviour), true)]
[CanEditMultipleObjects]
public class ButtonAttributeEditor : Editor
{
    private const BindingFlags MethodFlags =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private class ButtonMethod
    {
        public MethodInfo method;
        public ParameterInfo[] parameters;
        public object[] arguments;
        public string label;
        public bool expanded = true;
    }

    private List<ButtonMethod> buttons;

    private void OnEnable()
    {
        buttons = new List<ButtonMethod>();
        if (target == null)
        {
            return;
        }

        var seen = new HashSet<string>();
        for (Type type = target.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
        {
            foreach (MethodInfo method in type.GetMethods(MethodFlags | BindingFlags.DeclaredOnly))
            {
                var attribute = method.GetCustomAttribute<ButtonAttribute>(true);
                if (attribute == null || method.IsGenericMethodDefinition || !seen.Add(method.Name))
                {
                    continue;
                }

                ParameterInfo[] parameters = method.GetParameters();
                buttons.Add(new ButtonMethod
                {
                    method = method,
                    parameters = parameters,
                    arguments = parameters.Select(GetDefaultArgument).ToArray(),
                    label = string.IsNullOrEmpty(attribute.Label)
                        ? ObjectNames.NicifyVariableName(method.Name)
                        : attribute.Label
                });
            }
        }
    }

    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        if (buttons == null || buttons.Count == 0)
        {
            return;
        }

        EditorGUILayout.Space();
        foreach (ButtonMethod button in buttons)
        {
            if (button.parameters.Length == 0)
            {
                if (GUILayout.Button(button.label))
                {
                    Invoke(button);
                }
                continue;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            button.expanded = EditorGUILayout.Foldout(button.expanded, GUIContent.none, true);
            if (GUILayout.Button(button.label))
            {
                Invoke(button);
            }
            EditorGUILayout.EndHorizontal();

            if (button.expanded)
            {
                EditorGUI.indentLevel++;
                for (int i = 0; i < button.parameters.Length; i++)
                {
                    button.arguments[i] = DrawArgument(button.parameters[i], button.arguments[i]);
                }
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.EndVertical();
        }
    }

    private void Invoke(ButtonMethod button)
    {
        IEnumerable<UnityEngine.Object> invokeTargets = button.method.IsStatic
            ? new[] { target }
            : targets;

        foreach (UnityEngine.Object invokeTarget in invokeTargets)
        {
            try
            {
                button.method.Invoke(button.method.IsStatic ? null : invokeTarget, button.arguments);
            }
            catch (TargetInvocationException exception)
            {
                Debug.LogException(exception.InnerException ?? exception, invokeTarget);
            }
        }
    }

    private static object GetDefaultArgument(ParameterInfo parameter)
    {
        if (parameter.HasDefaultValue)
        {
            return parameter.DefaultValue;
        }

        Type type = parameter.ParameterType;
        return type.IsValueType ? Activator.CreateInstance(type) : null;
    }

    private static object DrawArgument(ParameterInfo parameter, object value)
    {
        string name = ObjectNames.NicifyVariableName(parameter.Name);
        Type type = parameter.ParameterType;

        if (type == typeof(int))
            return EditorGUILayout.IntField(name, (int)value);
        if (type == typeof(long))
            return EditorGUILayout.LongField(name, (long)value);
        if (type == typeof(float))
            return EditorGUILayout.FloatField(name, (float)value);
        if (type == typeof(double))
            return EditorGUILayout.DoubleField(name, (double)value);
        if (type == typeof(bool))
            return EditorGUILayout.Toggle(name, (bool)value);
        if (type == typeof(string))
            return EditorGUILayout.TextField(name, (string)value ?? string.Empty);
        if (type.IsEnum)
            return EditorGUILayout.EnumPopup(name, (Enum)value);
        if (typeof(UnityEngine.Object).IsAssignableFrom(type))
            return EditorGUILayout.ObjectField(name, (UnityEngine.Object)value, type, true);

        using (new EditorGUI.DisabledScope(true))
        {
            EditorGUILayout.LabelField(name, $"{type.Name} (default value)");
        }
        return value;
    }
}
