using Star3D.ResourceManagement.AsyncOperations;
using Star3D.ResourceManagement.ResourceProviders;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Star3D.AddressableAssets;

[Serializable]
public partial class AssetReference
{
    [HideInInspector]
    public string m_AssetGUID = "";

    public Object editorAsset;

    public string AssetGUID
    {
        get
        {
            if (!(editorAsset is Asset { guid: { } guid }))
            {
                return m_AssetGUID;
            }
            return guid;
        }
    }

    public object RuntimeKey => AssetGUID;

    public Object Asset => editorAsset;

    public bool RuntimeKeyIsValid()
    {
        return AssetGUID != "";
    }

    public AssetReference()
    {
    }

    public AssetReference(string guid)
    {
        m_AssetGUID = guid;
    }

    public AsyncOperationHandle<T> LoadAssetAsync<T>() where T : Object
    {
        var h = Addressables.LoadAssetAsync<T>(this); Keep(h); return h;
    }

    public AsyncOperationHandle<GameObject> InstantiateAsync(Transform parent = null)
    {
        return Addressables.InstantiateAsync(this, parent);
    }

    public void ReleaseAsset()
    {
    }
}

[Serializable]
public class AssetReferenceT<T> : AssetReference where T : Object
{
    public AsyncOperationHandle<T> LoadAssetAsync()
    {
        return LoadAssetAsync<T>();
    }
}

public static partial class Addressables
{
    public sealed class InvalidKeyException(object key) : Exception($"Nothing has the address '{key}'")
    {
        public object Key => key;
    }

    private static readonly List<GameObject> made = new List<GameObject>();

    private static readonly Dictionary<string, string> table = new Dictionary<string, string>();

    private static GameFiles of;

    private static void Read()
    {
        if (of == GameFiles.Current)
        {
            return;
        }
        of = GameFiles.Current;
        table.Clear();
        if (of == null)
        {
            return;
        }
        foreach (string item in of.All)
        {
            string text = (string?)of.Info(item)?["address"];
            if (text != null && text.Length > 0)
            {
                table[text] = item;
            }
        }
    }

    public static void Refresh()
    {
        of = null;
    }

    private static IEnumerable<string> Files(object key)
    {
        Read();
        string k = ((!(key is AssetReference assetReference)) ? (key as string) : of?.PathOf(assetReference.AssetGUID.Split('#')[0]));
        if (k == null || of == null)
        {
            return Array.Empty<string>();
        }
        if (table.TryGetValue(k, out var value))
        {
            return new string[1] { value };
        }
        if (of.Has(k))
        {
            return new string[1] { k };
        }
        return of.All.Where((string x) =>
        {
            string? text = (string?)of.Info(x)?["labels"];
            return text != null && text.Split(',', StringSplitOptions.TrimEntries).Contains(k);
        });
    }

    private static T Get<T>(string f) where T : Object
    {
        Asset asset = Assets.Get(of.GuidOf(f), typeof(T));
        if (asset is PrefabAsset prefab && typeof(T) == typeof(GameObject))
        {
            return prefab.Root as T;
        }
        if (asset is ModelAsset modelAsset && typeof(T) == typeof(GameObject))
        {
            return modelAsset.Root as T;
        }
        if (asset is Texture2D texture2D && typeof(T) == typeof(Sprite))
        {
            return texture2D.sprites.FirstOrDefault() as T;
        }
        return asset as T;
    }

    private static AsyncOperationHandle<T> Run<T>(Func<T> f)
    {
        AsyncOperationHandle<T> h = new AsyncOperationHandle<T>(new Op<T>());
        Host.Post(() =>
        {
            try
            {
                h.o.Result = f();
                h.o.Status = AsyncOperationStatus.Succeeded;
            }
            catch (Exception ex)
            {
                h.o.Error = ex;
                h.o.Status = AsyncOperationStatus.Failed;
                Debug.LogException(ex);
            }
            h.o.Finish();
        });
        return h;
    }

    public static AsyncOperationHandle<bool> InitializeAsync()
    {
        return Run(() => true);
    }

    public static AsyncOperationHandle<T> LoadAssetAsync<T>(object key) where T : Object
    {
        return Run(() => Files(key).Select(Get<T>).FirstOrDefault((T x) => x != null) ?? throw new InvalidKeyException(key));
    }

    public static AsyncOperationHandle<IList<T>> LoadAssetsAsync<T>(object key, Action<T> each) where T : Object
    {
        return Run((Func<IList<T>>)(() =>
        {
            List<T> list = (from x in Files(key).Select(Get<T>)
                where x != null
                select x).ToList();
            if (each != null)
            {
                foreach (T item in list)
                {
                    each(item);
                }
            }
            return list;
        }));
    }

    public static AsyncOperationHandle<GameObject> InstantiateAsync(object key, Transform parent = null, bool instantiateInWorldSpace = false)
    {
        return InstantiateAsync(key, null, null, parent);
    }

    public static AsyncOperationHandle<GameObject> InstantiateAsync(object key, Vector3 p, Quaternion r, Transform parent = null)
    {
        return InstantiateAsync(key, (Vector3?)p, (Quaternion?)r, parent);
    }

    private static AsyncOperationHandle<GameObject> InstantiateAsync(object key, Vector3? p, Quaternion? r, Transform parent)
    {
        return Run(() =>
        {
            GameObject original = Files(key).Select(Get<GameObject>).FirstOrDefault((GameObject x) => x != null) ?? throw new InvalidKeyException(key);
            GameObject gameObject;
            if (p.HasValue)
            {
                Vector3 valueOrDefault = p.GetValueOrDefault();
                gameObject = Object.Instantiate(original, valueOrDefault, r.Value, parent);
            }
            else
            {
                gameObject = Object.Instantiate(original, parent);
            }
            GameObject gameObject2 = gameObject;
            made.Add(gameObject2);
            return gameObject2;
        });
    }

    public static AsyncOperationHandle<SceneInstance> LoadSceneAsync(object key, LoadSceneMode mode = LoadSceneMode.Single)
    {
        string f = Files(key).FirstOrDefault((string x) => x.EndsWith(".scene"));
        return Run((Func<SceneInstance>)(() =>
        {
            if (f == null)
            {
                throw new InvalidKeyException(key);
            }
            SceneManager.LoadScene(f, mode);
            return new SceneInstance { name = System.IO.Path.GetFileNameWithoutExtension(f) };
        }));
    }

    public static void Release<T>(T o)
    {
    }

    public static void Release<T>(AsyncOperationHandle<T> h)
    {
    }

    public static bool ReleaseInstance(GameObject g)
    {
        if (!made.Remove(g))
        {
            return false;
        }
        Object.Destroy(g);
        return true;
    }
}

[Serializable]
public class AssetReferenceTexture2D : AssetReferenceT<Texture2D>
{
}

[Serializable]
public class AssetReferenceGameObject : AssetReferenceT<GameObject>
{
}

[Serializable]
public class AssetReferenceSprite : AssetReferenceT<Sprite>
{
}
