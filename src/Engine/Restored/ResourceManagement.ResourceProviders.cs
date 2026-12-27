using System.Runtime.InteropServices;

namespace Star3D.ResourceManagement.ResourceProviders;

[StructLayout(LayoutKind.Sequential, Size = 1)]
public struct SceneInstance
{
    public Scene Scene => SceneManager.GetActiveScene();
}
