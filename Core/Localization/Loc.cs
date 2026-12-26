using SmartAOI.Core.Utility;
using System;
using System.Collections.Generic;
using System.Windows;

namespace SmartAOI.Core.Localization
{

    public static class Loc
    {

        public const string ZhCN = "zh-CN";

        public const string EnUS = "en-US";

        public const string DefaultLang = ZhCN;

        private static readonly string[] _supported = { ZhCN, EnUS };

        public static string[] SupportedLanguages { get { return (string[])_supported.Clone(); } }

        public static string Current { get; private set; } = DefaultLang;

        public static event Action LanguageChanged;

        public static void Initialize(string lang)
        {
            Current = Normalize(lang);
            LoadAndReplace(Current);
            ValidateDictionaries();
        }

        public static bool Apply(string lang)
        {
            lang = Normalize(lang);
            if (string.Equals(lang, Current, StringComparison.Ordinal))
                return true;

            string prev = Current;
            if (!LoadAndReplace(lang))
            {
                LoadAndReplace(prev);
                return false;
            }

            Current = lang;
            SafeRaiseLanguageChanged();
            return true;
        }

        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;

            var app = Application.Current;
            if (app != null)
            {
                if (app.TryFindResource(key) is string s)
                    return s;

                string fb = FindInDefault(key);
                if (fb != null)
                {
                    WarnOnce("miss:" + key, "语言[" + Current + "]缺少 key，已回退 " + DefaultLang + "：" + key);
                    return fb;
                }
            }

            WarnOnce("nokey:" + key, "两套语言均无此 key（检查拼写）：" + key);
            return key;
        }

        public static string F(string key, params object[] args)
        {
            string tpl = T(key);
            if (args == null || args.Length == 0) return tpl;
            try
            {
                return string.Format(tpl, args);
            }
            catch
            {

                WarnOnce("fmt:" + key, "格式化失败（占位符与参数不匹配）：" + key);
                return tpl;
            }
        }

        public static void ReplaceFromFolder(ResourceDictionary host, string folderMarker, ResourceDictionary newDict)
        {
            if (host == null) return;

            var md = host.MergedDictionaries;
            for (int i = md.Count - 1; i >= 0; i--)
            {
                var src = md[i] == null ? null : md[i].Source;
                string s = src == null ? null : src.OriginalString;
                if (!string.IsNullOrEmpty(s) &&
                    s.IndexOf(folderMarker, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    md.RemoveAt(i);
                }
            }

            if (newDict != null) md.Add(newDict);
        }

        private static bool LoadAndReplace(string lang)
        {
            var app = Application.Current;
            if (app == null) return false;

            try
            {
                var dict = new ResourceDictionary
                {
                    Source = new Uri("Lang/" + lang + ".xaml", UriKind.Relative)
                };
                ReplaceFromFolder(app.Resources, "Lang/", dict);
                return true;
            }
            catch (Exception ex)
            {
                WarnOnce("load:" + lang, "语言字典加载失败 Lang/" + lang + ".xaml：" + ex.Message);
                return false;
            }
        }

        private static void SafeRaiseLanguageChanged()
        {
            var handler = LanguageChanged;
            if (handler == null) return;

            foreach (Action d in handler.GetInvocationList())
            {
                try { d(); }
                catch (Exception ex) { try { Log.Warning("[Loc] LanguageChanged 订阅者异常：" + ex.Message, "Loc"); } catch { } }
            }
        }

        private static ResourceDictionary _defaultDictCache;

        private static ResourceDictionary DefaultDict
        {
            get
            {
                if (_defaultDictCache == null)
                {
                    try
                    {
                        _defaultDictCache = new ResourceDictionary
                        {
                            Source = new Uri("Lang/" + DefaultLang + ".xaml", UriKind.Relative)
                        };
                    }
                    catch { }
                }
                return _defaultDictCache;
            }
        }

        private static string FindInDefault(string key)
        {
            var d = DefaultDict;
            if (d == null) return null;
            try { return d[key] as string; }
            catch { return null; }
        }

        private static void ValidateDictionaries()
        {
            try
            {
                var zh = new ResourceDictionary { Source = new Uri("Lang/" + ZhCN + ".xaml", UriKind.Relative) };
                var en = new ResourceDictionary { Source = new Uri("Lang/" + EnUS + ".xaml", UriKind.Relative) };
                ReportMissing(zh, en, "en-US 缺少");
                ReportMissing(en, zh, "zh-CN 缺少");
            }
            catch (Exception ex)
            {
                try { Log.Warning("[Loc] 语言字典对拍失败：" + ex.Message, "Loc"); } catch { }
            }
        }

        private static void ReportMissing(ResourceDictionary from, ResourceDictionary to, string label)
        {
            var missing = new List<string>();
            foreach (object k in from.Keys)
            {
                if (!to.Contains(k)) missing.Add(k == null ? "(null)" : k.ToString());
            }
            if (missing.Count == 0) return;

            try { Log.Warning("[Loc] " + label + " " + missing.Count + " 个 key：" + string.Join(", ", missing), "Loc"); } catch { }
        }

        public static string Normalize(string lang)
        {
            if (string.IsNullOrWhiteSpace(lang)) return DefaultLang;
            string t = lang.Trim();
            foreach (string s in _supported)
            {
                if (string.Equals(s, t, StringComparison.OrdinalIgnoreCase)) return s;
            }
            return DefaultLang;
        }

        public static bool IsSupported(string lang)
        {
            return string.Equals(Normalize(lang), lang == null ? null : lang.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private static readonly HashSet<string> _warned = new HashSet<string>();
        private static readonly object _warnLock = new object();

        private static void WarnOnce(string tag, string message)
        {
            bool first;
            lock (_warnLock) { first = _warned.Add(tag); }
            if (!first) return;

            try { Log.Warning("[Loc] " + message, "Loc"); } catch { }
        }
    }
}
