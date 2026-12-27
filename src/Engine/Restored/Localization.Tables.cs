using Star3D.Localization.Settings;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Star3D.Localization.Tables;

public sealed class AssetTableCollection : LocalizationTableCollection
{
    [HideInInspector]
    public string assetType = "Sprite";

    internal static readonly (string name, Type type)[] Kinds = new (string, Type)[5]
    {
        ("Sprite", typeof(Sprite)),
        ("Texture", typeof(Texture2D)),
        ("AudioClip", typeof(AudioClip)),
        ("GameObject", typeof(GameObject)),
        ("Material", typeof(Material))
    };

    [HideInInspector]
    public List<AssetTableEntry> entries = new List<AssetTableEntry>();

    public Type AssetType => Kinds.FirstOrDefault(((string name, Type type) k) => k.name == assetType).type ?? typeof(Sprite);

    public override int Count => entries.Count;

    public override string KeyAt(int i)
    {
        return entries[i].key;
    }

    internal override void Insert(string code)
    {
        foreach (AssetTableEntry entry in entries)
        {
            while (entry.assets.Count < locales.Count)
            {
                entry.assets.Add(null);
            }
        }
    }

    internal override void Drop(int c)
    {
        foreach (AssetTableEntry entry in entries)
        {
            if (c < entry.assets.Count)
            {
                entry.assets.RemoveAt(c);
            }
        }
    }

    public AssetTableEntry GetEntry(string key)
    {
        return entries.Find((AssetTableEntry x) => x.key == key);
    }

    public AssetTableEntry AddEntry(string key)
    {
        AssetTableEntry entry = GetEntry(key);
        if (entry != null)
        {
            return entry;
        }
        AssetTableEntry assetTableEntry = new AssetTableEntry
        {
            key = key
        };
        while (assetTableEntry.assets.Count < locales.Count)
        {
            assetTableEntry.assets.Add(null);
        }
        entries.Add(assetTableEntry);
        return assetTableEntry;
    }

    public void RemoveEntry(string key)
    {
        entries.RemoveAll((AssetTableEntry x) => x.key == key);
    }

    public T Get<T>(string key, string code) where T : Object
    {
        AssetTableEntry entry = GetEntry(key);
        if (entry == null)
        {
            return null;
        }
        int num = ((code == null) ? (-1) : Col(code));
        if (num >= 0 && num < entry.assets.Count && entry.assets[num] is T val && val != null)
        {
            return val;
        }
        if (!LocalizationSettings.UseFallback)
        {
            return null;
        }
        return entry.assets.OfType<T>().FirstOrDefault((T x) => x != null);
    }
}

public abstract class LocalizationTableCollection : ScriptableObject
{
    [HideInInspector]
    public List<string> locales = new List<string> { "en" };

    public string TableCollectionName => name;

    public abstract int Count { get; }

    internal int Col(string code)
    {
        int num = locales.IndexOf(code);
        if (num < 0 && code.Contains('-'))
        {
            num = locales.IndexOf(code.Split('-')[0]);
        }
        if (num < 0)
        {
            num = locales.FindIndex((string x) => x.Split('-')[0] == code.Split('-')[0]);
        }
        return num;
    }

    public abstract string KeyAt(int i);

    internal abstract void Insert(string code);

    internal abstract void Drop(int col);

    public void AddLocale(string code)
    {
        if (!locales.Contains(code))
        {
            locales.Add(code);
            Insert(code);
        }
    }

    public void RemoveLocale(string code)
    {
        int num = locales.IndexOf(code);
        if (num >= 0)
        {
            locales.RemoveAt(num);
            Drop(num);
        }
    }
}

[Serializable]
public class AssetTableEntry
{
    public string key = "";

    public List<Object> assets = new List<Object>();
}

public sealed class StringTableCollection : LocalizationTableCollection
{
    [HideInInspector]
    public List<StringTableEntry> entries = new List<StringTableEntry>();

    public override int Count => entries.Count;

    public override string KeyAt(int i)
    {
        return entries[i].key;
    }

    internal override void Insert(string code)
    {
        foreach (StringTableEntry entry in entries)
        {
            while (entry.texts.Count < locales.Count)
            {
                entry.texts.Add("");
            }
        }
    }

    internal override void Drop(int c)
    {
        foreach (StringTableEntry entry in entries)
        {
            if (c < entry.texts.Count)
            {
                entry.texts.RemoveAt(c);
            }
        }
    }

    public StringTableEntry GetEntry(string key)
    {
        StringTableEntry stringTableEntry = entries.Find((StringTableEntry x) => x.key == key);
        if (stringTableEntry != null)
        {
            stringTableEntry.of = this;
        }
        return stringTableEntry;
    }

    public StringTableEntry AddEntry(string key)
    {
        StringTableEntry entry = GetEntry(key);
        if (entry != null)
        {
            return entry;
        }
        StringTableEntry stringTableEntry = new StringTableEntry
        {
            key = key,
            of = this
        };
        Insert("");
        while (stringTableEntry.texts.Count < locales.Count)
        {
            stringTableEntry.texts.Add("");
        }
        entries.Add(stringTableEntry);
        return stringTableEntry;
    }

    public void RemoveEntry(string key)
    {
        entries.RemoveAll((StringTableEntry x) => x.key == key);
    }

    public void Set(string key, string code, string v)
    {
        AddLocale(code);
        StringTableEntry stringTableEntry = AddEntry(key);
        int num = locales.IndexOf(code);
        while (stringTableEntry.texts.Count <= num)
        {
            stringTableEntry.texts.Add("");
        }
        stringTableEntry.texts[num] = v ?? "";
    }

    internal string Read(StringTableEntry e, string code)
    {
        int num = ((code == null) ? (-1) : Col(code));
        if (num >= 0 && num < e.texts.Count && !string.IsNullOrEmpty(e.texts[num]))
        {
            return e.texts[num];
        }
        if (LocalizationSettings.UseFallback)
        {
            foreach (string text in e.texts)
            {
                if (!string.IsNullOrEmpty(text))
                {
                    return text;
                }
            }
        }
        return null;
    }

    public string ToCsv()
    {
        StringBuilder stringBuilder = new StringBuilder("Key");
        foreach (string locale in locales)
        {
            stringBuilder.Append(',').Append(Q(locale));
        }
        stringBuilder.Append('\n');
        foreach (StringTableEntry entry in entries)
        {
            stringBuilder.Append(Q(entry.key));
            for (int i = 0; i < locales.Count; i++)
            {
                stringBuilder.Append(',').Append(Q((i < entry.texts.Count) ? (entry.texts[i] ?? "") : ""));
            }
            stringBuilder.Append('\n');
        }
        return stringBuilder.ToString();
        static string Q(string s)
        {
            if (s.IndexOfAny(new char[4] { ',', '"', '\n', '\r' }) < 0)
            {
                return s;
            }
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }
    }

    public int FromCsv(string t)
    {
        List<List<string>> list = new List<List<string>>();
        List<string> list2 = new List<string>();
        StringBuilder stringBuilder = new StringBuilder();
        bool flag = false;
        t = t.TrimStart('\ufeff');
        for (int i = 0; i < t.Length; i++)
        {
            char c = t[i];
            if (flag)
            {
                if (c == '"')
                {
                    if (i + 1 < t.Length && t[i + 1] == '"')
                    {
                        stringBuilder.Append('"');
                        i++;
                    }
                    else
                    {
                        flag = false;
                    }
                }
                else
                {
                    stringBuilder.Append(c);
                }
                continue;
            }
            switch (c)
            {
            case '"':
                flag = true;
                continue;
            case ',':
            case ';':
                if (c == ',' || !t.Split('\n')[0].Contains(','))
                {
                    list2.Add(stringBuilder.ToString());
                    stringBuilder.Clear();
                    continue;
                }
                break;
            }
            if (c == '\n')
            {
                list2.Add(stringBuilder.ToString().TrimEnd('\r'));
                stringBuilder.Clear();
                list.Add(list2);
                list2 = new List<string>();
            }
            else
            {
                stringBuilder.Append(c);
            }
        }
        if (stringBuilder.Length > 0 || list2.Count > 0)
        {
            list2.Add(stringBuilder.ToString());
            list.Add(list2);
        }
        if (list.Count == 0)
        {
            return 0;
        }
        string[] array = list[0].Select((string h) =>
        {
            h = h.Trim();
            int num3 = h.LastIndexOf('(');
            if (num3 < 0 || !h.EndsWith(')'))
            {
                return h;
            }
            string text = h;
            int num4 = num3 + 1;
            return text.Substring(num4, text.Length - 1 - num4);
        }).ToArray();
        int num = 0;
        foreach (List<string> item in list.Skip(1))
        {
            if (item.Count == 0 || item[0].Trim() == "")
            {
                continue;
            }
            num++;
            string key = item[0];
            AddEntry(key);
            for (int num2 = 1; num2 < Math.Min(item.Count, array.Length); num2++)
            {
                if (array[num2] != "" && !array[num2].Equals("Id", StringComparison.OrdinalIgnoreCase) && !array[num2].Contains("omment"))
                {
                    Set(key, array[num2], item[num2]);
                }
            }
        }
        return num;
    }
}

[Serializable]
public class StringTableEntry
{
    public string key = "";

    public List<string> texts = new List<string>();

    [NonSerialized]
    internal StringTableCollection of;

    public string Key => key;

    public string LocalizedValue => of?.Read(this, LocalizationSettings.SelectedLocale?.Identifier.Code);

    public string Value => LocalizedValue;

    public string GetLocalizedString(params object[] a)
    {
        return Smart.Format(LocalizedValue ?? "", a, LocalizationSettings.SelectedLocale?.Identifier.Code);
    }
}
