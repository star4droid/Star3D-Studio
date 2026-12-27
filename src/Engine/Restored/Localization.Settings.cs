using Star3D.Localization.Tables;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Star3D.Localization.Settings;

public static class LocalizationSettings
{
    private static readonly LocalesProvider locales = new LocalesProvider();

    private static List<LocalizationTableCollection> tables;

    private static Locale now;

    private static GameFiles of;

    public static bool UseFallback = true;

    public static bool RememberChoice = true;

    public static LocalizedStringDatabase StringDatabase { get; } = new LocalizedStringDatabase();

    public static LocalizedAssetDatabase AssetDatabase { get; } = new LocalizedAssetDatabase();

    public static LocalesProvider AvailableLocales
    {
        get
        {
            Read();
            return locales;
        }
    }

    internal static List<LocalizationTableCollection> All
    {
        get
        {
            Read();
            return tables;
        }
    }

    public static AsyncOperation InitializationOperation
    {
        get
        {
            Read();
            AsyncOperation asyncOperation = new AsyncOperation();
            asyncOperation.Finish();
            return asyncOperation;
        }
    }

    public static Locale SelectedLocale
    {
        get
        {
            Read();
            return now;
        }
        set
        {
            Read();
            if (value != null && !(now?.Identifier.Code == value.Identifier.Code))
            {
                now = value;
                if (RememberChoice && Runtime.isPlaying)
                {
                    PlayerPrefs.SetString("selected-locale", value.Identifier.Code);
                    PlayerPrefs.Save();
                }
                SelectedLocaleChanged?.Invoke(now);
            }
        }
    }

    public static Locale ProjectLocale => AvailableLocales.Locales.FirstOrDefault();

    public static event Action<Locale> SelectedLocaleChanged;

    internal static bool Is(string json)
    {
        if (json.Contains("TableCollection\""))
        {
            return json.Contains("\"type\"");
        }
        return false;
    }

    private static void Read()
    {
        if (tables != null && of == GameFiles.Current)
        {
            return;
        }
        of = GameFiles.Current;
        tables = new List<LocalizationTableCollection>();
        if (of != null)
        {
            foreach (string item2 in of.All.Where((string x) => x.EndsWith(".asset") && of.Has(x)))
            {
                if (Is(of.Text(item2)) && Assets.Get(of.GuidOf(item2)) is LocalizationTableCollection item)
                {
                    tables.Add(item);
                }
            }
        }
        locales.list.Clear();
        foreach (string item3 in tables.SelectMany((LocalizationTableCollection t) => t.locales).Distinct())
        {
            locales.list.Add(new Locale(item3));
        }
        if (now != null)
        {
            now = locales.GetLocale(now.Identifier.Code);
        }
        if (now == null)
        {
            string text = (RememberChoice ? PlayerPrefs.GetString("selected-locale") : "");
            now = ((text != "") ? locales.GetLocale(text) : null) ?? locales.GetLocale(Host.language ?? "en") ?? locales.list.FirstOrDefault();
        }
    }

    public static void Refresh()
    {
        tables = null;
        if (now != null && Runtime.isPlaying)
        {
            Read();
            SelectedLocaleChanged?.Invoke(now);
        }
    }

    internal static void Forget()
    {
        tables = null;
        now = null;
        SelectedLocaleChanged = null;
    }

    internal static T Find<T>(string n) where T : LocalizationTableCollection
    {
        return All.OfType<T>().FirstOrDefault((T t) => t.name == n || t.guid == n);
    }
}

public sealed class LocalesProvider
{
    internal readonly List<Locale> list = new List<Locale>();

    public List<Locale> Locales => list;

    public Locale GetLocale(string code)
    {
        return list.Find((Locale l) => l.Identifier.Code == code) ?? list.Find((Locale l) => l.Identifier.Code.Split('-')[0] == code.Split('-')[0]);
    }

    public Locale GetLocale(SystemLanguage l)
    {
        return GetLocale(new LocaleIdentifier(l).Code);
    }
}

public sealed class LocalizedStringDatabase
{
    public string GetLocalizedString(string table, string key, params object[] a)
    {
        StringTableEntry stringTableEntry = LocalizationSettings.Find<StringTableCollection>(table)?.GetEntry(key);
        if (stringTableEntry == null)
        {
            return "No translation found for '" + key + "' in " + table;
        }
        return stringTableEntry.GetLocalizedString(a);
    }

    public string GetLocalizedString(string key, params object[] a)
    {
        foreach (StringTableCollection item in LocalizationSettings.All.OfType<StringTableCollection>())
        {
            StringTableEntry entry = item.GetEntry(key);
            if (entry != null)
            {
                return entry.GetLocalizedString(a);
            }
        }
        return "No translation found for '" + key + "'";
    }

    public StringTableCollection GetTable(string n)
    {
        return LocalizationSettings.Find<StringTableCollection>(n);
    }
}

public sealed class LocalizedAssetDatabase
{
    public T GetLocalizedAsset<T>(string table, string key) where T : Object
    {
        AssetTableCollection assetTableCollection = LocalizationSettings.Find<AssetTableCollection>(table);
        if ((object)assetTableCollection == null)
        {
            return null;
        }
        return assetTableCollection.Get<T>(key, LocalizationSettings.SelectedLocale?.Identifier.Code);
    }
}
