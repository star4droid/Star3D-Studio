using System;

namespace UnityEditor.Callbacks;

[AttributeUsage(AttributeTargets.Method)]
public sealed class OnOpenAssetAttribute(int callbackOrder = 0) : Attribute
{
    public int order = callbackOrder;
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class DidReloadScripts : Attribute
{
}
