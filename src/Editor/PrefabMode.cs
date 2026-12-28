using System; using System.Collections.Generic; using System.IO; using System.Linq; using Avalonia; using Avalonia.Controls; using Avalonia.Layout; using Avalonia.Media; using Star3D.UI; using UnityEditor.SceneManagement;
namespace Star3D.Editor;
using Grid = Avalonia.Controls.Grid; using Canvas = Star3D.Canvas;
/// A prefab opened alone. The scene waits as it was and comes back with the prefab's new form in it.
public static partial class EditorState {
    sealed record Waiting_(string path, string json, bool dirty, string[] changed, (string, byte[], long[])[] undo, (string, byte[], long[])[] redo, long[] sel, long root, long[] around); static readonly Stack<Waiting_> behind = new(); static long rootId; static long[] around = [];
    /// The file of the prefab that is open, or null while a scene is.
    public static string PrefabPath => behind.Count > 0 ? ScenePath : null; public static GameObject PrefabRoot => behind.Count > 0 ? Find(rootId) : null; public static bool IsAround(GameObject g) => behind.Count > 0 && around.Contains(g.fileId); public static string[] Way => behind.Reverse().Select(w => w.path).Append(ScenePath).ToArray();
    static (string, byte[], long[])[] Keep(LinkedList<(string, byte[], long[])> l) => l.ToArray();
    public static void OpenPrefab(string rel) {
        if (Playing || Scene == null || rel == ScenePath || Assets.Get(Project.Current.GuidOf(rel)) is not PrefabAsset p || p.Root is not { } model || !rel.EndsWith(".prefab")) return; LeavePreview(); End(); if (PrefabPath != null && Dirty) Save();
        var back = new Waiting_(ScenePath, Whole(), Dirty, Open_.Where(x => x.isDirty).Select(x => x.key).ToArray(), Keep(undo), Keep(redo), sel.ToArray(), rootId, around); var s = SceneFile.Read(p.json); var root = s.GetRootGameObjects()[0]; root.name = p.name; var held = SceneManager.Hold(); var keep = SceneManager.GetActiveScene(); SceneManager.Open(s); var more = new List<GameObject>();
        try {
            if (root.transform is RectTransform r && root.GetComponent<Canvas>() == null) { var c = new GameObject("Canvas (Environment)"); c.AddComponent<Canvas>(); var k = c.AddComponent<CanvasScaler>(); if (keep.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<CanvasScaler>(true)).FirstOrDefault() is { } like) { k.uiScaleMode = like.uiScaleMode; k.referenceResolution = like.referenceResolution; k.screenMatchMode = like.screenMatchMode; k.matchWidthOrHeight = like.matchWidthOrHeight; } r.SetParent(c.transform, false); more.Add(c); }
            else if (root.GetComponentInChildren<Light>(true) == null) { var l = new GameObject("Light (Environment)"); var x = l.AddComponent<Light>(); x.type = LightType.Directional; l.transform.eulerAngles = new(50, -30, 0); l.transform.position = new(0, 3, 0); more.Add(l); }
            foreach (var g in more) Id(g); Id(root);
        } finally { SceneManager.Back(held); }
        behind.Push(back); rootId = root.fileId; around = more.Select(g => g.fileId).ToArray(); ScenePath = rel; var j = SceneFile.Write(s); Close(s); Fresh(); Replace(j); sel.Add(rootId); SetDirty(false); After(); PrefabStage.prefabStageOpened?.Invoke(PrefabStageUtility.GetCurrentPrefabStage()); }
    static void Fresh() { undo.Clear(); redo.Clear(); open = null; sel.Clear(); SelectedAsset = null; SelectedFile = null; } static void After() { UndoChanged?.Invoke(); SelectionChanged?.Invoke(); }
    static bool SavePrefab() { if (PrefabRoot is not { } root) { Debug.LogError("The prefab has no root object any more, so it was not saved. Undo brings it back."); return false; } if (Assets.Get(Project.Current.GuidOf(ScenePath)) is not PrefabAsset p) return false; try { var j = SceneFile.WritePrefab(root); Project.Write(Project.Current.Full(ScenePath), j); p.Reset(j); SetDirty(false); PrefabStage.prefabSaved?.Invoke(PrefabStageUtility.GetCurrentPrefabStage()); return true; } catch (IOException e) { Debug.LogError("The prefab was not saved: " + e.Message); return false; } }
    /// Goes back to what was open before the prefab.
    public static void ClosePrefab(bool save = true) { if (behind.Count == 0 || Playing) return; LeavePreview(); End(); if (save && Dirty && !SavePrefab()) return; PrefabStage.prefabStageClosing?.Invoke(PrefabStageUtility.GetCurrentPrefabStage()); var b = behind.Pop(); Fresh(); ScenePath = b.path; rootId = b.root; around = b.around; Replace(b.json); foreach (var u in b.undo) undo.AddLast(u); foreach (var u in b.redo) redo.AddLast(u); sel.AddRange(b.sel); Dirty = !b.dirty; foreach (var x in Open_) x.isDirty = b.changed.Contains(x.key); SetDirty(b.dirty); After(); }
    public static void ForgetUndo() { End(); undo.Clear(); redo.Clear(); UndoChanged?.Invoke(); }
    /// A scene that has no file yet: a camera and a light in it, or nothing at all.
    public static void NewScene(bool full) { LeavePreview(); if (Playing) Stop(); LeaveAll(); ScenePath = null; Fresh(); Replace(full ? SceneFile.Write(Project.DefaultScene()) : SceneFile.Write(new Scene())); SetDirty(false); After(); }
    static void LeaveAll() { behind.Clear(); rootId = 0; around = []; }
}
/// The line over the scene that names the open prefab and leads back.
sealed class PrefabBar : Border {
    readonly Main main; public PrefabBar(Main m) { main = m; Background = C.AccentSoft; CornerRadius = new(8); Margin = new(6); HorizontalAlignment = HorizontalAlignment.Center; VerticalAlignment = VerticalAlignment.Bottom; IsVisible = false; Name = "prefabBar"; }
    string was; public void Fill() { var f = EditorState.PrefabPath; IsVisible = f != null && !EditorState.Playing; var now = f + EditorState.Dirty + S.Scale; if (now == was) return; was = now; if (f == null) { Child = null; return; } var t = Ui.Text(string.Join(" / ", EditorState.Way.Select(Path.GetFileNameWithoutExtension)) + (EditorState.Dirty ? " *" : ""), 14, wrap: false); t.VerticalAlignment = VerticalAlignment.Center; t.TextTrimming = TextTrimming.PrefixCharacterEllipsis; t.Margin = new(4, 0); var back = new Btn("arrow-left", null, () => { EditorState.ClosePrefab(); main.Refresh(); }, tip: L.T("Back to the scene")); var save = new Btn("save", null, main.Save, tip: L.T("Save")) { Off = !EditorState.Dirty }; Grid.SetColumn(t, 1); Grid.SetColumn(save, 2); Child = new Grid { ColumnDefinitions = new("Auto,*,Auto"), Children = { back, t, save } }; }
}
