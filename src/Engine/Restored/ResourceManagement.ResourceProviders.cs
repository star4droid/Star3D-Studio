namespace Star3D.ResourceManagement.ResourceProviders;

/// A scene that was loaded by its address.
public struct SceneInstance
{
    internal string name;

    public readonly Scene Scene => name != null && SceneManager.GetSceneByName(name) is { } s ? s : SceneManager.GetActiveScene();

    public readonly AsyncOperation ActivateAsync()
    {
        if (name != null && SceneManager.GetSceneByName(name) is { } s) SceneManager.SetActiveScene(s);
        var o = new AsyncOperation(); Host.Post(o.Finish); return o;
    }

    public readonly void Activate() => ActivateAsync();
}
