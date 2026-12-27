using System;

namespace Unity.Burst;

[AttributeUsage(AttributeTargets.All)]
public sealed class BurstCompileAttribute : Attribute
{
    public bool CompileSynchronously { get; set; }
}
