using Star3D;

namespace UnityEditor.SceneManagement;

public enum NewSceneSetup
{
    EmptyScene,
    DefaultGameObjects
}

public static partial class EditorSceneManager
{
    public static int sceneCount => SceneManager.sceneCount;

    public static Scene GetActiveScene()
    {
        return SceneManager.GetActiveScene();
    }

    public static Scene OpenScene(string p, OpenSceneMode m = OpenSceneMode.Single)
    {
        EditorHost.openScene?.Invoke(p);
        return SceneManager.GetActiveScene();
    }

    public static bool SaveScene(Scene s, string p = "", bool copy = false)
    {
        return EditorHost.saveScene?.Invoke(p, copy) ?? EditorHost.save?.Invoke() ?? false;
    }

    public static bool SaveOpenScenes()
    {
        return EditorHost.save?.Invoke() ?? false;
    }

    public static bool MarkSceneDirty(Scene s)
    {
        EditorHost.dirty?.Invoke();
        return true;
    }

    public static bool SaveCurrentModifiedScenesIfUserWantsTo()
    {
        return EditorHost.save?.Invoke() ?? true;
    }
}

public enum OpenSceneMode
{
    Single,
    Additive
}
