using System;

/// <summary>
/// Draws a button in the inspector that invokes the decorated method.
/// Methods with parameters get editable fields for each argument
/// (int, float, double, long, bool, string, enums and UnityEngine.Object).
/// Rendered by <c>ButtonAttributeEditor</c> for MonoBehaviours.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public class ButtonAttribute : Attribute
{
    public string Label { get; }

    public ButtonAttribute()
    {
    }

    public ButtonAttribute(string label)
    {
        Label = label;
    }
}
