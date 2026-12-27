using System;

namespace UnityEditor.Callbacks;

[AttributeUsage(AttributeTargets.Method)]
public sealed class OnOpenAssetAttribute(int order = 0) : Attribute
{
    public int order = order;
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class DidReloadScripts : Attribute
{
}
