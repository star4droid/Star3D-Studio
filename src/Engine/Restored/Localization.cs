using Star3D.Localization.Settings;
using Star3D.Localization.Tables;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Star3D.Localization;

public sealed class Locale
{
    public LocaleIdentifier Identifier { get; }

    public string LocaleName
    {
        get
        {
            CultureInfo cultureInfo = Identifier.CultureInfo;
            if (!cultureInfo.Equals(CultureInfo.InvariantCulture))
            {
                return cultureInfo.EnglishName;
            }
            return Identifier.Code;
        }
    }

    public string NativeName
    {
        get
        {
            CultureInfo cultureInfo = Identifier.CultureInfo;
            if (!cultureInfo.Equals(CultureInfo.InvariantCulture))
            {
                return cultureInfo.NativeName;
            }
            return Identifier.Code;
        }
    }

    public bool RightToLeft => Identifier.CultureInfo.TextInfo.IsRightToLeft;

    public Locale(string code)
    {
        Identifier = new LocaleIdentifier(code);
    }

    public static Locale CreateLocale(string code)
    {
        return new Locale(code);
    }

    public override string ToString()
    {
        return LocaleName + " (" + Identifier.Code + ")";
    }
}

public readonly struct LocaleIdentifier
{
    public string Code { get; }

    public CultureInfo CultureInfo
    {
        get
        {
            try
            {
                return CultureInfo.GetCultureInfo(Code);
            }
            catch (CultureNotFoundException)
            {
                return CultureInfo.InvariantCulture;
            }
        }
    }

    public LocaleIdentifier(string c)
    {
        Code = c;
    }

    public LocaleIdentifier(SystemLanguage l)
    {
        Code = CultureInfo.GetCultures(CultureTypes.NeutralCultures).FirstOrDefault((CultureInfo c) => c.EnglishName == l.ToString())?.TwoLetterISOLanguageName ?? "en";
    }

    public static implicit operator LocaleIdentifier(string c)
    {
        return new LocaleIdentifier(c);
    }

    public override string ToString()
    {
        return Code;
    }
}

[Serializable]
public class LocalizedGameObject : LocalizedAsset<GameObject>
{
}

[Serializable]
public class LocalizedAudioClip : LocalizedAsset<AudioClip>
{
}

[Serializable]
public class LocalizedSprite : LocalizedAsset<Sprite>
{
}

[Serializable]
public class LocalizedTexture : LocalizedAsset<Texture>
{
}

[Serializable]
public class LocalizedAsset<T> where T : Object
{
    public AssetTableCollection table;

    public string key = "";

    private Action<T> heard;

    public bool IsEmpty
    {
        get
        {
            if (!(table == null))
            {
                return string.IsNullOrEmpty(key);
            }
            return true;
        }
    }

    public event Action<T> AssetChanged
    {
        add
        {
            if (heard == null)
            {
                LocalizationSettings.SelectedLocaleChanged += Turn;
            }
            heard = (Action<T>)Delegate.Combine(heard, value);
            if (!IsEmpty)
            {
                value(LoadAsset());
            }
        }
        remove
        {
            heard = (Action<T>)Delegate.Remove(heard, value);
            if (heard == null)
            {
                LocalizationSettings.SelectedLocaleChanged -= Turn;
            }
        }
    }

    public T LoadAsset()
    {
        AssetTableCollection assetTableCollection = table;
        if ((object)assetTableCollection == null)
        {
            return null;
        }
        return assetTableCollection.Get<T>(key, LocalizationSettings.SelectedLocale?.Identifier.Code);
    }

    private void Turn(Locale _)
    {
        if (!IsEmpty)
        {
            heard?.Invoke(LoadAsset());
        }
    }
}

internal static class Smart
{
    private static int Plural(string code, double n, int forms)
    {
        string text = (code ?? "en").Split('-')[0];
        int num = (int)Math.Abs(n);
        if (text == "ar")
        {
            if (forms >= 6)
            {
                switch (num)
                {
                default:
                {
                    int num2 = num % 100;
                    if (num2 < 3 || num2 > 10)
                    {
                        if (num % 100 < 11)
                        {
                            return 5;
                        }
                        return 4;
                    }
                    return 3;
                }
                case 2:
                    return 2;
                case 1:
                    return 1;
                case 0:
                    return 0;
                }
            }
            switch (forms)
            {
            case 4:
                switch (num)
                {
                default:
                {
                    int num2 = num % 100;
                    if (num2 < 3 || num2 > 10)
                    {
                        return 3;
                    }
                    return 2;
                }
                case 2:
                    return 1;
                case 1:
                    return 0;
                }
            case 3:
                return num switch
                {
                    2 => 1, 
                    1 => 0, 
                    _ => 2, 
                };
            }
        }
        bool flag;
        switch (text)
        {
        case "ru":
        case "uk":
        case "sr":
        case "hr":
        case "be":
            flag = true;
            break;
        default:
            flag = false;
            break;
        }
        if (flag && forms == 3)
        {
            if (num % 10 != 1 || num % 100 == 11)
            {
                int num2 = num % 10;
                if (num2 >= 2 && num2 <= 4)
                {
                    num2 = num % 100;
                    if (num2 < 12 || num2 > 14)
                    {
                        return 1;
                    }
                }
                return 2;
            }
            return 0;
        }
        if (text == "pl" && forms == 3)
        {
            if (num != 1)
            {
                int num2 = num % 10;
                if (num2 >= 2 && num2 <= 4)
                {
                    num2 = num % 100;
                    if (num2 < 12 || num2 > 14)
                    {
                        return 1;
                    }
                }
                return 2;
            }
            return 0;
        }
        switch (text)
        {
        case "ja":
        case "zh":
        case "ko":
        case "vi":
        case "th":
        case "id":
            flag = true;
            break;
        default:
            flag = false;
            break;
        }
        if (flag)
        {
            return forms - 1;
        }
        if (forms == 3 && n == 0.0)
        {
            return 0;
        }
        if (forms == 3)
        {
            if (num != 1)
            {
                return 2;
            }
            return 1;
        }
        if ((text == "fr" || text == "pt") && n < 2.0)
        {
            return 0;
        }
        if (n != 1.0)
        {
            return Math.Min(1, forms - 1);
        }
        return 0;
    }

    private static List<string> Cut(string s, char at)
    {
        List<string> list = new List<string>();
        int num = 0;
        int num2 = 0;
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '{')
            {
                num++;
            }
            else if (s[i] == '}')
            {
                num--;
            }
            else if (s[i] == at && num == 0)
            {
                int num3 = num2;
                list.Add(s.Substring(num3, i - num3));
                num2 = i + 1;
            }
        }
        list.Add(s.Substring(num2));
        return list;
    }

    private static object Look(string name, object[] a, object self)
    {
        if (name == "")
        {
            return self;
        }
        object v = null;
        bool flag = false;
        foreach (var (num, text) in name.Split('.').Select((string p, int i) => (i: i, p: p)))
        {
            if (num == 0)
            {
                if (int.TryParse(text, out var result))
                {
                    v = ((result < a.Length) ? a[result] : null);
                    flag = result < a.Length;
                    continue;
                }
                for (int num2 = 0; num2 < a.Length; num2++)
                {
                    if (Member(a[num2], text, out v))
                    {
                        flag = true;
                        break;
                    }
                }
                if (!flag)
                {
                    return "{" + name + "}";
                }
            }
            else if (!Member(v, text, out v))
            {
                return "{" + name + "}";
            }
        }
        return v;
    }

    private static bool Member(object o, string n, out object v)
    {
        v = null;
        if (o == null)
        {
            return false;
        }
        if (o is IDictionary dictionary)
        {
            if (!dictionary.Contains(n))
            {
                return false;
            }
            v = dictionary[n];
            return true;
        }
        Type type = o.GetType();
        PropertyInfo property = type.GetProperty(n);
        if ((object)property != null)
        {
            v = property.GetValue(o);
            return true;
        }
        FieldInfo field = type.GetField(n);
        if ((object)field != null)
        {
            v = field.GetValue(o);
            return true;
        }
        return false;
    }

    internal static string Format(string s, object[] a, string code, object self = null)
    {
        if (s.IndexOf('{') < 0)
        {
            return s;
        }
        CultureInfo cultureInfo = new LocaleIdentifier(code ?? "en").CultureInfo;
        StringBuilder stringBuilder = new StringBuilder();
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if ((c == '{' || c == '}') && i + 1 < s.Length && s[i + 1] == s[i] && (s[i] != '{' || s[i + 1] != '}'))
            {
                stringBuilder.Append(s[i++]);
                continue;
            }
            if (s[i] != '{')
            {
                stringBuilder.Append(s[i]);
                continue;
            }
            int num = 1;
            int j;
            for (j = i + 1; j < s.Length; j++)
            {
                if (num <= 0)
                {
                    break;
                }
                if (s[j] == '{')
                {
                    num++;
                }
                else if (s[j] == '}')
                {
                    num--;
                }
            }
            if (num > 0)
            {
                stringBuilder.Append(s.Substring(i));
                break;
            }
            int num2 = i + 1;
            string text = s.Substring(num2, j - 1 - num2);
            i = j - 1;
            int num3 = text.IndexOf(':');
            object obj = Look(((num3 < 0) ? text : text.Substring(0, num3)).Trim(), a, self);
            string text2 = ((num3 < 0) ? "" : text.Substring(num3 + 1));
            if (text2.StartsWith("plural:") || text2.StartsWith("p:"))
            {
                List<string> list = Cut(text2.Substring(text2.IndexOf(':') + 1), '|');
                double n;
                try
                {
                    n = Convert.ToDouble(obj, CultureInfo.InvariantCulture);
                }
                catch (Exception)
                {
                    n = 0.0;
                }
                stringBuilder.Append(Format(list[Math.Clamp(Plural(code, n, list.Count), 0, list.Count - 1)], a, code, obj));
                continue;
            }
            if (text2.StartsWith("choose("))
            {
                int num4 = text2.IndexOf("):");
                if (num4 > 0)
                {
                    string[] array = text2.Substring(7, num4 - 7).Split('|');
                    List<string> list2 = Cut(text2.Substring(num4 + 2), '|');
                    int num5 = Array.IndexOf(array, Convert.ToString(obj, CultureInfo.InvariantCulture));
                    stringBuilder.Append(Format(list2[(num5 >= 0 && num5 < list2.Count) ? num5 : (list2.Count - 1)], a, code, obj));
                    continue;
                }
            }
            if (obj is bool flag && text2.Contains('|'))
            {
                List<string> list3 = Cut(text2.StartsWith("cond:") ? text2.Substring(5) : text2, '|');
                stringBuilder.Append(Format(list3[(!flag) ? Math.Min(1, list3.Count - 1) : 0], a, code, obj));
            }
            else
            {
                stringBuilder.Append((obj is IFormattable formattable) ? formattable.ToString((text2 == "") ? null : text2, cultureInfo) : obj?.ToString());
            }
        }
        return stringBuilder.ToString();
    }
}

[Serializable]
public class LocalizedString
{
    public delegate void ChangeHandler(string value);

    public StringTableCollection table;

    public string key = "";

    [NonSerialized]
    public IList<object> Arguments;

    private ChangeHandler heard;

    public string TableReference
    {
        get
        {
            return table?.name;
        }
        set
        {
            table = LocalizationSettings.Find<StringTableCollection>(value);
        }
    }

    public string TableEntryReference
    {
        get
        {
            return key;
        }
        set
        {
            key = value;
            RefreshString();
        }
    }

    public bool IsEmpty
    {
        get
        {
            if (!(table == null))
            {
                return string.IsNullOrEmpty(key);
            }
            return true;
        }
    }

    public event ChangeHandler StringChanged
    {
        add
        {
            if (heard == null)
            {
                LocalizationSettings.SelectedLocaleChanged += Turn;
            }
            heard = (ChangeHandler)Delegate.Combine(heard, value);
            if (!IsEmpty)
            {
                value(GetLocalizedString());
            }
        }
        remove
        {
            heard = (ChangeHandler)Delegate.Remove(heard, value);
            if (heard == null)
            {
                LocalizationSettings.SelectedLocaleChanged -= Turn;
            }
        }
    }

    public LocalizedString()
    {
    }

    public LocalizedString(string tableName, string entry)
    {
        table = LocalizationSettings.Find<StringTableCollection>(tableName);
        key = entry;
    }

    public string GetLocalizedString()
    {
        return GetLocalizedString(Arguments?.ToArray() ?? Array.Empty<object>());
    }

    public string GetLocalizedString(params object[] a)
    {
        if (IsEmpty)
        {
            return "";
        }
        return table.GetEntry(key)?.GetLocalizedString(a) ?? ("No translation found for '" + key + "' in " + table.name);
    }

    private void Turn(Locale _)
    {
        RefreshString();
    }

    public bool RefreshString()
    {
        if (heard == null || IsEmpty)
        {
            return false;
        }
        heard(GetLocalizedString());
        return true;
    }
}
