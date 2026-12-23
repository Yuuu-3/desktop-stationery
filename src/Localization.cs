using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

// UI strings only. Note contents, RTF and persistent paper IDs are never translated.
static class L {
    static readonly KeyValuePair<string,string>[] available = {
        new KeyValuePair<string,string>("zh-Hans", "简体中文"),
        new KeyValuePair<string,string>("zh-Hant", "繁體中文"),
        new KeyValuePair<string,string>("ja", "日本語"),
        new KeyValuePair<string,string>("en", "English"),
        new KeyValuePair<string,string>("ko", "한국어")
    };
    static readonly Dictionary<string,string> fallback = ReadEnglish();
    static Dictionary<string,string> strings;

    public static string Code { get; private set; }
    public static string Font { get; private set; }

    static L() { Set(""); }

    public static IEnumerable<KeyValuePair<string,string>> Languages {
        get {
            yield return new KeyValuePair<string,string>("", T("auto"));
            foreach (var language in available) yield return language;
        }
    }

    internal static string Resolve(string name) {
        if (String.IsNullOrWhiteSpace(name)) name = CultureInfo.CurrentUICulture.Name;
        string[] parts = name.ToLowerInvariant().Replace('_', '-').Split('-');
        switch (parts[0]) {
            case "zh":
                // An explicit script takes precedence over the region.
                if (Array.IndexOf(parts, "hans") >= 0) return "zh-Hans";
                if (Array.IndexOf(parts, "hant") >= 0) return "zh-Hant";
                foreach (string part in parts)
                    if (part == "tw" || part == "hk" || part == "mo" || part == "cht")
                        return "zh-Hant";
                return "zh-Hans";
            case "ja": return "ja";
            case "ko": return "ko";
            default: return "en";
        }
    }

    public static void Set(string language) {
        string requested = Resolve(language);
        strings = ReadFile(requested);
        Code = strings == null ? "en" : requested;
        switch (Code) {
            case "zh-Hans": Font = "Microsoft YaHei UI, Microsoft YaHei, Segoe UI"; break;
            case "zh-Hant": Font = "Microsoft JhengHei UI, Microsoft JhengHei, Segoe UI"; break;
            case "ja": Font = "Yu Gothic UI, Meiryo UI, Meiryo, Segoe UI"; break;
            case "ko": Font = "Malgun Gothic, Segoe UI"; break;
            default: Font = "Segoe UI, Arial"; break;
        }
    }

    static Dictionary<string,string> Parse(Stream stream) {
        using (var reader = new StreamReader(stream, Encoding.UTF8)) {
            var parser = new JavaScriptSerializer { MaxJsonLength = 65536, RecursionLimit = 4 };
            return parser.Deserialize<Dictionary<string,string>>(reader.ReadToEnd());
        }
    }

    static Dictionary<string,string> ReadEnglish() {
        using (var stream = typeof(L).Assembly.GetManifestResourceStream("DesktopStationery.en.json"))
            if (stream != null) return Parse(stream);
        return ReadFile("en") ?? new Dictionary<string,string>();
    }

    static Dictionary<string,string> ReadFile(string code) {
        string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "locales", code + ".json");
        try {
            using (var file = File.OpenRead(path)) {
                if (file.Length > 65536) return null;
                return Parse(file);
            }
        } catch (IOException) {
        } catch (UnauthorizedAccessException) {
        } catch (ArgumentException) {
        } catch (InvalidOperationException) {
        } catch (FormatException) {
        }
        // Keep the app usable even with a missing or malformed translation.
        return null;
    }

    public static string T(string key, params object[] args) {
        string text;
        if (strings != null && strings.TryGetValue(key, out text) && !String.IsNullOrWhiteSpace(text)) {
            if (args.Length == 0) return text;
            try { return String.Format(CultureInfo.CurrentCulture, text, args); }
            catch (FormatException) { }
        }
        if (!fallback.TryGetValue(key, out text)) return key;
        return args.Length == 0 ? text : String.Format(CultureInfo.CurrentCulture, text, args);
    }
}
