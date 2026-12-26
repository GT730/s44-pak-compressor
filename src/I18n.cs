// ============================================================================
// I18n.cs - 多语言支持
//
// 设计：以「中文原文」为键（编译期散落在引擎/UI 里），运行时查表替换。
//   · 语言包是 exe 尾部 CNPDATA2 里的 i18n/<code>.txt
//   · 每行 "中文原文<TAB>译文"，\n 表示换行，\t 表示制表符
//   · zh-Hans 直接返回原文；其他语言缺失时回退 en，再缺失回退中文
//   · 占位符 {0} / {1:F1} 保留原样，由 L.F 统一 string.Format
// ============================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace S44PakCompressor
{
    public static class L
    {
        public const string ZhHans = "zh-Hans";
        public const string ZhHant = "zh-Hant";

        public static readonly string[] Codes = new[] {
            "zh-Hans", "zh-Hant", "en", "de", "fr", "es", "it", "pt-BR", "ru", "pl", "ja", "ko"
        };

        // 语言自称，界面上不翻译
        public static readonly string[] NativeNames = new[] {
            "简体中文", "繁體中文", "English", "Deutsch", "Français", "Español",
            "Italiano", "Português (Brasil)", "Русский", "Polski", "日本語", "한국어"
        };

        public static string Current { get; private set; }

        static Dictionary<string, string> _map = new Dictionary<string, string>(StringComparer.Ordinal);
        static Dictionary<string, string> _fallback = new Dictionary<string, string>(StringComparer.Ordinal);
        static readonly HashSet<string> _missing = new HashSet<string>(StringComparer.Ordinal);

        static L()
        {
            Current = ZhHans;
        }

        /// <summary>按代码切换语言；空值表示跟随系统。</summary>
        public static void SetLang(string code)
        {
            string c = Normalize(string.IsNullOrEmpty(code) ? DetectSystem() : code);
            Current = c;
            _map = Load(c);
            _fallback = (c == "en") ? new Dictionary<string, string>(StringComparer.Ordinal) : Load("en");
        }

        /// <summary>系统 UI 语言 -> 支持的语言代码。</summary>
        public static string DetectSystem()
        {
            try
            {
                CultureInfo c = CultureInfo.CurrentUICulture;
                string name = c.Name ?? "";
                if (name.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
                {
                    if (name.IndexOf("Hant", StringComparison.OrdinalIgnoreCase) >= 0
                        || name.IndexOf("TW", StringComparison.OrdinalIgnoreCase) >= 0
                        || name.IndexOf("HK", StringComparison.OrdinalIgnoreCase) >= 0
                        || name.IndexOf("MO", StringComparison.OrdinalIgnoreCase) >= 0)
                        return ZhHant;
                    return ZhHans;
                }
                switch (c.TwoLetterISOLanguageName.ToLowerInvariant())
                {
                    case "en": return "en";
                    case "de": return "de";
                    case "fr": return "fr";
                    case "es": return "es";
                    case "it": return "it";
                    case "pt": return "pt-BR";
                    case "ru": return "ru";
                    case "pl": return "pl";
                    case "ja": return "ja";
                    case "ko": return "ko";
                }
            }
            catch { }
            return "en";
        }

        public static string Normalize(string code)
        {
            if (string.IsNullOrEmpty(code)) return ZhHans;
            string c = code.Trim();
            if (string.Equals(c, "zh", StringComparison.OrdinalIgnoreCase)) return ZhHans;
            if (c.StartsWith("zh-CN", StringComparison.OrdinalIgnoreCase)) return ZhHans;
            if (c.StartsWith("zh-SG", StringComparison.OrdinalIgnoreCase)) return ZhHans;
            if (c.StartsWith("zh-TW", StringComparison.OrdinalIgnoreCase)) return ZhHant;
            if (c.StartsWith("zh-HK", StringComparison.OrdinalIgnoreCase)) return ZhHant;
            if (c.StartsWith("zh-Hant", StringComparison.OrdinalIgnoreCase)) return ZhHant;
            if (c.StartsWith("pt", StringComparison.OrdinalIgnoreCase)) return "pt-BR";
            foreach (string x in Codes)
                if (string.Equals(x, c, StringComparison.OrdinalIgnoreCase)) return x;
            return "en";
        }

        public static string T(string source)
        {
            if (string.IsNullOrEmpty(source)) return source;
            if (Current == ZhHans) return source;
            string key = Key(source);
            string v;
            if (_map.TryGetValue(key, out v)) return Unescape(v);
            if (_fallback.TryGetValue(key, out v)) return Unescape(v);
            _missing.Add(key);
            return source;
        }

        public static string F(string format, params object[] args)
        {
            string f = T(format);
            try { return string.Format(f, args); }
            catch { return f; }
        }

        public static int MissingCount { get { return _missing.Count; } }

        /// <summary>主键表 = i18n/zh-Hans.txt 的第一列（顺序无关）。</summary>
        public static string[] MasterKeys()
        {
            var list = new List<string>();
            try
            {
                string text = Encoding.UTF8.GetString(ResourceStore.Get("i18n/zh-Hans.txt"));
                string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                foreach (string line in lines)
                {
                    if (line.Length == 0 || line[0] == '#') continue;
                    int t = line.IndexOf('\t');
                    string k = t > 0 ? line.Substring(0, t) : line;
                    if (k.Length > 0 && !list.Contains(k)) list.Add(k);
                }
            }
            catch { }
            return list.ToArray();
        }

        /// <summary>检查某语言的覆盖率与占位符一致性。</summary>
        public static void Check(string code, out int missing, out int badPlaceholders, out string[] missingKeys)
        {
            var map = Load(Normalize(code));
            string[] master = MasterKeys();
            var miss = new List<string>();
            int bad = 0;
            foreach (string k in master)
            {
                string v;
                if (!map.TryGetValue(k, out v)) { miss.Add(k); continue; }
                if (!SamePlaceholders(k, v)) bad++;
            }
            missing = miss.Count;
            badPlaceholders = bad;
            missingKeys = miss.ToArray();
        }

        static bool SamePlaceholders(string a, string b)
        {
            var re = new Regex(@"\{[^{}]*\}");
            MatchCollection x = re.Matches(a);
            MatchCollection y = re.Matches(b);
            if (x.Count != y.Count) return false;
            var la = new List<string>();
            var lb = new List<string>();
            foreach (Match m in x) la.Add(m.Value);
            foreach (Match m in y) lb.Add(m.Value);
            la.Sort(StringComparer.Ordinal);
            lb.Sort(StringComparer.Ordinal);
            for (int i = 0; i < la.Count; i++) if (la[i] != lb[i]) return false;
            return true;
        }

        public static string[] MissingKeys()
        {
            string[] a = new string[_missing.Count];
            _missing.CopyTo(a);
            Array.Sort(a, StringComparer.Ordinal);
            return a;
        }

        static Dictionary<string, string> Load(string code)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            if (code == ZhHans) return d;
            try
            {
                byte[] raw = ResourceStore.Get("i18n/" + code + ".txt");
                string text = Encoding.UTF8.GetString(raw);
                string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                foreach (string line in lines)
                {
                    if (line.Length == 0 || line[0] == '#') continue;
                    int t = line.IndexOf('\t');
                    if (t <= 0) continue;
                    string k = line.Substring(0, t);
                    string v = line.Substring(t + 1);
                    d[k] = v;
                }
            }
            catch { }
            return d;
        }

        static string Key(string s)
        {
            return s.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\\n");
        }

        static string Unescape(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (ch == '\\' && i + 1 < s.Length)
                {
                    char n = s[i + 1];
                    if (n == 'n') { sb.Append('\n'); i++; continue; }
                    if (n == 't') { sb.Append('\t'); i++; continue; }
                    if (n == '\\') { sb.Append('\\'); i++; continue; }
                }
                sb.Append(ch);
            }
            return sb.ToString();
        }
    }
}
