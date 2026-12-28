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

    public static Scene OpenScene(string scenePath, OpenSceneMode mode = OpenSceneMode.Single)
    {
        if (mode == OpenSceneMode.Additive && EditorHost.openBeside != null) return EditorHost.openBeside(scenePath);
        EditorHost.openScene?.Invoke(scenePath);
        return SceneManager.GetActiveScene();
    }

    public static bool SaveScene(Scene scene, string dstScenePath = "", bool saveAsCopy = false)
    {
        if (dstScenePath is null or "" && scene != null && scene != SceneManager.GetActiveScene() && EditorHost.saveOne != null) return EditorHost.saveOne(scene);
        return EditorHost.saveScene?.Invoke(dstScenePath, saveAsCopy) ?? EditorHost.save?.Invoke() ?? false;
    }

    public static bool SaveOpenScenes()
    {
        return EditorHost.save?.Invoke() ?? false;
    }

    public static bool MarkSceneDirty(Scene scene)
    {
        if (scene != null) scene.isDirty = true;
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
