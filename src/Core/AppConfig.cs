using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

internal sealed class CustomPromptItem
{
    public string Id { get; set; }
    public string Label { get; set; }
    public string Instruction { get; set; }
    public bool Enabled { get; set; }
}

internal sealed class HistoryRecord
{
    public string Timestamp { get; set; }
    public string Action { get; set; }
    public string Source { get; set; }
    public string Result { get; set; }
}

internal sealed class DailyUsageSummary
{
    public string Date { get; set; }
    public int Calls { get; set; }
    public int PromptTokens { get; set; }
    public int OutputTokens { get; set; }
    public int TotalTokens { get; set; }
    public Dictionary<string, int> Actions { get; set; }
    public Dictionary<string, int> Models { get; set; }
}

internal static class AppConfig
{
    public const string ConfigChangedEventName = @"Local\GeminiBallEnConfigChanged";

    public static readonly string[] SupportedThemes = new[] { "rainbow", "glacier", "obsidian", "light" };
    public static readonly string[] SupportedSizes = new[] { "small", "medium", "large" };
    public static readonly int[] SupportedOpacities = new[] { 60, 80, 100 };
    public static readonly string[] SupportedTargets = new[] { "en", "es", "fr", "de", "ja", "ko", "zh", "pt" };

    private static string _themeId = "rainbow";
    private static string _orbSize = "medium";
    private static int _idleOpacity = 100;
    private static bool _edgeAutoHide = false;
    private static string _targetLang = "en";
    private static string _apiProvider = "gemini";
    private static string _apiBaseUrl = "";
    private static string _apiModel = "gemini-3.5-flash-lite";

    private static bool _cliTheme;
    private static bool _cliSize;
    private static bool _cliOpacity;
    private static bool _cliTarget;

    public static string ThemeId { get { return _themeId; } }
    public static string OrbSize { get { return _orbSize; } }
    public static int IdleOpacity { get { return _idleOpacity; } }
    public static bool EdgeAutoHide { get { return _edgeAutoHide; } }
    public static string TargetLang { get { return _targetLang; } }
    public static string ApiProvider { get { return _apiProvider; } }
    public static string ApiBaseUrl { get { return _apiBaseUrl; } }
    public static string ApiModel { get { return _apiModel; } }

    public static string ResolveBaseDir()
    {
        try
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            if (File.Exists(Path.Combine(baseDir, "GeminiFloatingBall.exe")) ||
                File.Exists(Path.Combine(baseDir, "config.ini")))
            {
                return baseDir;
            }
            DirectoryInfo parent = Directory.GetParent(baseDir);
            if (parent != null &&
                (File.Exists(Path.Combine(parent.FullName, "GeminiFloatingBall.exe")) ||
                 File.Exists(Path.Combine(parent.FullName, "config.ini"))))
            {
                return parent.FullName;
            }
            return baseDir;
        }
        catch
        {
            return AppDomain.CurrentDomain.BaseDirectory;
        }
    }

    public static string ResolveConfigPath()
    {
        return Path.Combine(ResolveBaseDir(), "config.ini");
    }

    public static string ResolveUsageFilePath()
    {
        return Path.Combine(ResolveBaseDir(), "usage-stats.json");
    }

    public static string ResolveHistoryFilePath()
    {
        return Path.Combine(ResolveBaseDir(), "selection-history.json");
    }

    public static string ResolveCustomPromptsFilePath()
    {
        return Path.Combine(ResolveBaseDir(), "custom-prompts.json");
    }

    public static void Init(string[] args)
    {
        _cliTheme = false;
        _cliSize = false;
        _cliOpacity = false;
        _cliTarget = false;

        LoadFromIni(true);

        if (args == null) return;
        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i];
            if (string.IsNullOrEmpty(a)) continue;
            if (a.StartsWith("--theme=", StringComparison.OrdinalIgnoreCase))
            {
                _cliTheme = true;
                SetTheme(a.Substring(8));
            }
            else if (a.StartsWith("--size=", StringComparison.OrdinalIgnoreCase))
            {
                _cliSize = true;
                SetOrbSize(a.Substring(7));
            }
            else if (a.StartsWith("--opacity=", StringComparison.OrdinalIgnoreCase))
            {
                int op;
                if (int.TryParse(a.Substring(10), out op))
                {
                    _cliOpacity = true;
                    SetIdleOpacity(op);
                }
            }
            else if (a.StartsWith("--target=", StringComparison.OrdinalIgnoreCase))
            {
                _cliTarget = true;
                SetTargetLang(a.Substring(9));
            }
        }
    }

    public static void Reload()
    {
        LoadFromIni(false);
    }

    private static void LoadFromIni(bool includeOverrides)
    {
        try
        {
            string path = ResolveConfigPath();
            if (!File.Exists(path)) return;
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim();
                string v = line.Substring(eq + 1).Trim();
                if (string.Equals(k, "Theme", StringComparison.OrdinalIgnoreCase))
                {
                    if (includeOverrides || !_cliTheme) SetTheme(v);
                }
                else if (string.Equals(k, "OrbSize", StringComparison.OrdinalIgnoreCase))
                {
                    if (includeOverrides || !_cliSize) SetOrbSize(v);
                }
                else if (string.Equals(k, "IdleOpacity", StringComparison.OrdinalIgnoreCase))
                {
                    int op;
                    if ((includeOverrides || !_cliOpacity) && int.TryParse(v, out op)) SetIdleOpacity(op);
                }
                else if (string.Equals(k, "EdgeAutoHide", StringComparison.OrdinalIgnoreCase))
                {
                    _edgeAutoHide = string.Equals(v, "1", StringComparison.OrdinalIgnoreCase) ||
                                    string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
                }
                else if (string.Equals(k, "TargetLang", StringComparison.OrdinalIgnoreCase))
                {
                    if (includeOverrides || !_cliTarget) SetTargetLang(v);
                }
                else if (string.Equals(k, "ApiProvider", StringComparison.OrdinalIgnoreCase))
                {
                    SetApiProvider(v);
                }
                else if (string.Equals(k, "ApiBaseUrl", StringComparison.OrdinalIgnoreCase))
                {
                    SetApiBaseUrl(v);
                }
                else if (string.Equals(k, "ApiModel", StringComparison.OrdinalIgnoreCase))
                {
                    SetApiModel(v);
                }
            }
        }
        catch
        {
        }
    }

    public static void SetTheme(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return;
        string s = id.Trim().ToLowerInvariant();
        if (s == "glacier" || s == "obsidian" || s == "light" || s == "rainbow") _themeId = s;
    }

    public static void SetOrbSize(string size)
    {
        if (string.IsNullOrWhiteSpace(size)) return;
        string s = size.Trim().ToLowerInvariant();
        if (s == "small" || s == "medium" || s == "large") _orbSize = s;
    }

    public static void SetIdleOpacity(int percent)
    {
        if (percent <= 65) _idleOpacity = 60;
        else if (percent <= 88) _idleOpacity = 80;
        else _idleOpacity = 100;
    }

    public static void SetEdgeAutoHide(bool enabled)
    {
        _edgeAutoHide = enabled;
    }

    public static void SetTargetLang(string lang)
    {
        if (string.IsNullOrWhiteSpace(lang)) return;
        string s = lang.Trim().ToLowerInvariant();
        for (int i = 0; i < SupportedTargets.Length; i++)
        {
            if (SupportedTargets[i] == s)
            {
                _targetLang = s;
                return;
            }
        }
    }

    public static void SetApiProvider(string provider)
    {
        if (string.IsNullOrWhiteSpace(provider)) { _apiProvider = "gemini"; return; }
        string s = provider.Trim().ToLowerInvariant();
        _apiProvider = (s == "openai") ? "openai" : "gemini";
    }

    public static void SetApiBaseUrl(string url)
    {
        _apiBaseUrl = (url ?? "").Trim().TrimEnd('/');
    }

    public static void SetApiModel(string model)
    {
        string m = (model ?? "").Trim();
        _apiModel = string.IsNullOrEmpty(m)
            ? (_apiProvider == "openai" ? "gpt-4o-mini" : "gemini-3.5-flash-lite")
            : m;
    }

    public static void SaveSettings(double? left, double? top, bool? smallTopmost)
    {
        try
        {
            string path = ResolveConfigPath();
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (File.Exists(path))
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    int eq = line.IndexOf('=');
                    if (eq > 0)
                    {
                        map[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
                    }
                }
            }

            if (left.HasValue) map["Left"] = Math.Round(left.Value, 0).ToString(CultureInfo.InvariantCulture);
            if (top.HasValue) map["Top"] = Math.Round(top.Value, 0).ToString(CultureInfo.InvariantCulture);
            if (smallTopmost.HasValue) map["SmallTopmost"] = smallTopmost.Value ? "1" : "0";

            map["Theme"] = _themeId;
            map["OrbSize"] = _orbSize;
            map["IdleOpacity"] = _idleOpacity.ToString(CultureInfo.InvariantCulture);
            map["EdgeAutoHide"] = _edgeAutoHide ? "1" : "0";
            map["TargetLang"] = _targetLang;
            map["ApiProvider"] = _apiProvider;
            map["ApiBaseUrl"] = _apiBaseUrl;
            map["ApiModel"] = _apiModel;

            var sb = new StringBuilder();
            foreach (var kv in map)
            {
                sb.Append(kv.Key).Append('=').Append(kv.Value).Append("\r\n");
            }

            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
            if (File.Exists(tmp)) File.Delete(tmp);

            NotifyConfigChanged();
        }
        catch
        {
        }
    }

    public static void NotifyConfigChanged()
    {
        try
        {
            EventWaitHandle ev;
            if (EventWaitHandle.TryOpenExisting(ConfigChangedEventName, out ev))
            {
                using (ev) { ev.Set(); }
            }
        }
        catch
        {
        }
    }

    public static int GetOrbPixelSize()
    {
        if (_orbSize == "small") return 56;
        if (_orbSize == "large") return 82;
        return 68;
    }

    public static string GetThemeDisplayName()
    {
        if (_themeId == "glacier") return "Glacier Blue";
        if (_themeId == "obsidian") return "Obsidian Minimal";
        if (_themeId == "light") return "Frosted Light";
        return "Rainbow Neon";
    }

    public static string NextTheme()
    {
        int idx = Array.IndexOf(SupportedThemes, _themeId);
        return SupportedThemes[(idx + 1) % SupportedThemes.Length];
    }

    public static string GetSizeDisplayName()
    {
        if (_orbSize == "small") return "Small";
        if (_orbSize == "large") return "Large";
        return "Medium";
    }

    public static string NextSize()
    {
        int idx = Array.IndexOf(SupportedSizes, _orbSize);
        return SupportedSizes[(idx + 1) % SupportedSizes.Length];
    }

    public static string GetTargetDisplayName(string code)
    {
        string c = (code ?? "").ToLowerInvariant();
        if (c == "es") return "Spanish";
        if (c == "fr") return "French";
        if (c == "de") return "German";
        if (c == "ja") return "Japanese";
        if (c == "ko") return "Korean";
        if (c == "zh") return "Chinese";
        if (c == "pt") return "Portuguese";
        return "English";
    }

    public static string GetTargetPromptName(string code)
    {
        string c = (code ?? "").ToLowerInvariant();
        if (c == "zh") return "Simplified Chinese";
        return GetTargetDisplayName(c);
    }

    public static string GetFallbackTranslatePromptName(string code)
    {
        string c = (code ?? "").ToLowerInvariant();
        return (c == "en") ? "Spanish" : "English";
    }

    public static List<CustomPromptItem> GetDefaultCustomPrompts()
    {
        return new List<CustomPromptItem>
        {
            new CustomPromptItem
            {
                Id = "custom_1",
                Label = "Grammar",
                Instruction = "Fix grammar, spelling, and awkward phrasing while preserving the original meaning and language. Output plain corrected text only without quotes or Markdown.",
                Enabled = true
            },
            new CustomPromptItem
            {
                Id = "custom_2",
                Label = "Simplify",
                Instruction = "Rewrite the text into clear, simple plain language that is easy to understand quickly. Output plain text only without Markdown formatting.",
                Enabled = false
            }
        };
    }

    public static List<CustomPromptItem> LoadCustomPrompts()
    {
        try
        {
            string path = ResolveCustomPromptsFilePath();
            if (File.Exists(path))
            {
                var ser = new JavaScriptSerializer();
                var list = ser.Deserialize<List<CustomPromptItem>>(File.ReadAllText(path, Encoding.UTF8));
                if (list != null && list.Count > 0)
                {
                    while (list.Count < 2)
                    {
                        var defs = GetDefaultCustomPrompts();
                        list.Add(defs[list.Count]);
                    }
                    return list;
                }
            }
        }
        catch
        {
        }
        return GetDefaultCustomPrompts();
    }

    public static void SaveCustomPrompts(List<CustomPromptItem> items)
    {
        try
        {
            string path = ResolveCustomPromptsFilePath();
            var ser = new JavaScriptSerializer();
            string json = ser.Serialize(items ?? GetDefaultCustomPrompts());
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(tmp, json, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
            if (File.Exists(tmp)) File.Delete(tmp);
        }
        catch
        {
        }
    }

    public static List<HistoryRecord> LoadHistory()
    {
        try
        {
            string path = ResolveHistoryFilePath();
            if (File.Exists(path))
            {
                var ser = new JavaScriptSerializer { MaxJsonLength = 4000000 };
                var list = ser.Deserialize<List<HistoryRecord>>(File.ReadAllText(path, Encoding.UTF8));
                if (list != null) return list;
            }
        }
        catch
        {
        }
        return new List<HistoryRecord>();
    }

    public static void AppendHistory(string action, string source, string result)
    {
        try
        {
            var list = LoadHistory();
            list.Insert(0, new HistoryRecord
            {
                Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                Action = string.IsNullOrEmpty(action) ? "Translate" : action,
                Source = source ?? "",
                Result = result ?? ""
            });
            if (list.Count > 100) list.RemoveRange(100, list.Count - 100);
            string path = ResolveHistoryFilePath();
            var ser = new JavaScriptSerializer { MaxJsonLength = 4000000 };
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(tmp, ser.Serialize(list), new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
            if (File.Exists(tmp)) File.Delete(tmp);
        }
        catch
        {
        }
    }

    public static void ClearHistory()
    {
        try
        {
            string path = ResolveHistoryFilePath();
            if (File.Exists(path)) File.Delete(path);
        }
        catch
        {
        }
    }

    public static List<DailyUsageSummary> LoadUsageDays()
    {
        var result = new List<DailyUsageSummary>();
        try
        {
            string path = ResolveUsageFilePath();
            if (!File.Exists(path)) return result;
            var ser = new JavaScriptSerializer();
            var root = ser.Deserialize<Dictionary<string, object>>(File.ReadAllText(path, Encoding.UTF8));
            var days = (root != null && root.ContainsKey("days")) ? root["days"] as Dictionary<string, object> : null;
            if (days == null) return result;
            foreach (var kv in days)
            {
                var d = kv.Value as Dictionary<string, object>;
                if (d == null) continue;
                var item = new DailyUsageSummary
                {
                    Date = kv.Key,
                    Calls = ReadInt(d, "calls"),
                    PromptTokens = ReadInt(d, "promptTokens"),
                    OutputTokens = ReadInt(d, "outputTokens"),
                    TotalTokens = ReadInt(d, "totalTokens"),
                    Actions = ReadIntMap(d, "actions"),
                    Models = ReadIntMap(d, "models")
                };
                result.Add(item);
            }
            result.Sort((a, b) => string.Compare(a.Date, b.Date, StringComparison.Ordinal));
        }
        catch
        {
        }
        return result;
    }

    private static int ReadInt(Dictionary<string, object> d, string key)
    {
        object v;
        if (d != null && d.TryGetValue(key, out v) && v != null)
        {
            try { return Convert.ToInt32(v, CultureInfo.InvariantCulture); } catch { }
        }
        return 0;
    }

    private static Dictionary<string, int> ReadIntMap(Dictionary<string, object> d, string key)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        object raw;
        if (d != null && d.TryGetValue(key, out raw))
        {
            var sub = raw as Dictionary<string, object>;
            if (sub != null)
            {
                foreach (var kv in sub)
                {
                    try { map[kv.Key] = Convert.ToInt32(kv.Value, CultureInfo.InvariantCulture); } catch { }
                }
            }
        }
        return map;
    }
}
