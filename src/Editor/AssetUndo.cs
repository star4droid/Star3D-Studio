// Going back over changes made to files: materials, physics materials, data objects of scripts and the like.
using System; using System.Collections.Generic; using System.Linq; using System.Text.Json.Nodes; using Star3D; using Object = Star3D.Object;
namespace Star3D.Editor;
/// The files whose values are being changed, as they were at the last save. Each save that differs is one step back.
public static class AssetUndo {
    static readonly Dictionary<string, string> known = new(); static bool back; public static void Forget() => known.Clear();
    /// Panels with their own steps back (animation, timeline, sound mixer, input) look after themselves.
    static bool Can(Asset a) => a?.guid != null && !a.guid.Contains('#') && a is Material or PhysicsMaterial or PhysicsMaterial2D or TerrainLayer or AvatarMask or RenderTexture or ScriptableObject && a is not (TMPro.TMP_FontAsset or RuntimeAnimatorController or Star3D.Timeline.TimelineAsset or Star3D.Audio.AudioMixer or Star3D.InputSystem.InputActionAsset or PrefabAsset or ModelAsset);
    static Asset Top(Asset a) => a?.guid is { } g && g.IndexOf("#Sub/") is > 0 and var i ? Assets.Get(g[..i]) : a;
    public static void Watch(Asset a) { a = Top(a); if (!Can(a) || EditorState.Playing || Project.Current?.PathOf(a.guid) == null || known.ContainsKey(a.guid)) return; if (known.Count > 64) known.Clear(); try { if (Project.TextOf(a) is { } s) known[a.guid] = s; } catch (Exception e) when (e is InvalidOperationException or NotSupportedException) { } }
    /// Told by every save with what is about to be written.
    public static void Saved(Asset a, string now) { if (back || now == null || EditorState.Playing || !Can(a) || !known.TryGetValue(a.guid, out var old)) return; known[a.guid] = now; if (old == now || Subs(old) != Subs(now)) return; var id = a.guid; EditorState.Push(L.T("Change") + " \u2068" + a.name + "\u2069", () => Put(id, old), () => Put(id, now)); }
    static string Subs(string s) => s.Contains("\"subs\"") && JsonNode.Parse(s)["subs"] is JsonArray l ? string.Join(",", l.Select(x => (string)x["id"])) : "";
    static void Put(string id, string s) { if (Assets.Get(id) is not { } a || Project.Current?.PathOf(id) == null) return; back = true; try { Object Ref(JsonNode j, Type t) => (string)j?["guid"] is { } g ? Assets.Get(g, t) : null; var o = JsonNode.Parse(s).AsObject(); if (a is ScriptableObject so && o["data"] is JsonObject d) { Json.Fill(a, d, Ref); if (o["subs"] is JsonArray l) foreach (var x in l) if (so.subs?.FirstOrDefault(q => q != null && q.guid.EndsWith("#Sub/" + (string)x["id"])) is { } sub && x["data"] is JsonObject sd) { sub.name = (string)x["name"]; Json.Fill(sub, sd, Ref); } } else Json.Fill(a, o, Ref); known[id] = s; Project.Current.SaveAsset(a); } finally { back = false; } if (Top(EditorState.SelectedAsset) is { } on && ReferenceEquals(on, a)) EditorState.Again(); UnityEditor.EditorHost.repaint?.Invoke(); }
}
public static partial class EditorState { /// What is chosen changed from outside: shows it again.
    public static void Again() => SelectionChanged?.Invoke(); }
