using System;
using System.Collections.Generic;
using System.IO;

namespace Vortex
{
    // ============================================================
    //  مانع الإعلانات — بيقرا قائمة الدومينات ويقول الطلب ده يتمنع ولا لأ
    //  الملف: data/blocklist.txt (دومين في كل سطر)
    // ============================================================
    public class Blocker
    {
        private readonly HashSet<string> _list = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // كاش القرار: كل دومين بيتقرر مرة واحدة وبعدها الرد فوري
        private readonly Dictionary<string, bool> _cache = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private const int CacheLimit = 8192;
        public int LoadedCount { get { return _list.Count; } }
        public int SessionBlocks;      // اللي اتمنع من ساعة ما فتحت
        public int PopupsBlocked;      // نوافذ منبثقة اتمنعت

        // تحميل القائمة من الملف
        public int Load(string path)
        {
            _list.Clear();
            try
            {
                if (!File.Exists(path)) return 0;
                string[] lines = File.ReadAllLines(path);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0) continue;
                    if (line.StartsWith("#")) continue;
                    // صيغة hosts: 0.0.0.0 domain.com
                    if (line.IndexOf(' ') > 0)
                    {
                        string[] parts = line.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        line = parts[parts.Length - 1];
                    }
                    if (line.StartsWith("*.")) line = line.Substring(2);
                    line = NormalizeHost(line);
                    if (line.Length > 3 && line.IndexOf('.') > 0) _list.Add(line);
                }
            }
            catch { }
            _cache.Clear();
            return _list.Count;
        }

        // تنضيف اسم السيرفر: حروف صغيرة، من غير بورت ولا نقطة في الآخر
        public static string NormalizeHost(string host)
        {
            if (host == null) return "";
            host = host.Trim().ToLowerInvariant();
            if (host.Length == 0) return "";
            int colon = host.IndexOf(':');
            if (colon > 0) host = host.Substring(0, colon);
            if (host.StartsWith("[")) host = host.Trim('[', ']');
            if (host.EndsWith(".")) host = host.Substring(0, host.Length - 1);
            return host;
        }

        // استخراج اسم السيرفر من العنوان من غير ما نعمل Uri كامل (أسرع)
        public static string HostFromUrl(string url)
        {
            if (url == null || url.Length == 0) return "";
            int p = url.IndexOf("://");
            if (p < 0) return "";
            int start = p + 3;
            int end = url.IndexOf('/', start);
            if (end < 0) end = url.Length;
            string host = url.Substring(start, end - start);
            int at = host.LastIndexOf('@');
            if (at >= 0) host = host.Substring(at + 1);
            int colon = host.IndexOf(':');
            if (colon >= 0) host = host.Substring(0, colon);
            return host.ToLowerInvariant();
        }

        // هل الدومين ده (أو أبوه) موجود في القائمة؟
        public bool IsBlocked(string host)
        {
            host = NormalizeHost(host);
            if (host.Length == 0) return false;
            string current = host;
            while (true)
            {
                if (_list.Contains(current)) return true;
                int dot = current.IndexOf('.');
                if (dot < 0) return false;
                current = current.Substring(dot + 1);
                if (current.IndexOf('.') < 0) return false;   // مانلمسش آخر جزء (com, net…)
            }
        }

        // بناء قائمة السماح مرة واحدة (بدل ما نلف على القائمة في كل طلب)
        public void RebuildAllowed()
        {
            _allowed.Clear();
            List<string> allowed = SettingsStore.Current.AllowedSites;
            if (allowed != null)
            {
                for (int i = 0; i < allowed.Count; i++)
                {
                    string site = NormalizeHost(allowed[i]);
                    if (site.Length > 0) _allowed.Add(site);
                }
            }
            _cache.Clear();
        }

        public void ClearCache() { _cache.Clear(); }

        // هل الموقع ده مسموح له بالإعلانات؟
        public bool IsAllowed(string host)
        {
            if (_allowed.Count == 0) return false;
            host = NormalizeHost(host);
            if (host.Length == 0) return false;
            string current = host;
            while (true)
            {
                if (_allowed.Contains(current)) return true;
                int dot = current.IndexOf('.');
                if (dot < 0) return false;
                current = current.Substring(dot + 1);
                if (current.IndexOf('.') < 0) return false;
            }
        }

        // القرار النهائي لطلب واحد: نمنعه ولا لأ
        // pageHost = الموقع المفتوح دلوقتي (عشان مانلمسش موارده هو)
        public bool ShouldBlock(string host, string pageHost)
        {
            return ShouldBlockHost(NormalizeHost(host), NormalizeHost(pageHost));
        }

        // نفس الحاجة بس من غير تنضيف تاني — المسار السريع للطلبات
        // (المفروض الدومينين يكونوا منضفين خلاص: حروف صغيرة، من غير بورت)
        public bool ShouldBlockHost(string host, string pageHost)
        {
            if (host == null || host.Length == 0) return false;

            // موارد الموقع نفسه مش إعلانات (من غير أي تخصيص في الذاكرة)
            if (pageHost != null && pageHost.Length > 0)
            {
                if (host == pageHost) return false;
                if (host.Length > pageHost.Length + 1 && host.EndsWith(pageHost))
                {
                    if (host[host.Length - pageHost.Length - 1] == '.') return false;
                }
            }

            bool cached;
            if (_cache.TryGetValue(host, out cached)) return cached;

            bool block = !IsAllowed(host) && IsBlocked(host);
            if (_cache.Count >= CacheLimit) _cache.Clear();
            _cache[host] = block;
            return block;
        }
    }
}
