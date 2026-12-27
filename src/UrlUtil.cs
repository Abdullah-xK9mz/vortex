using System;

namespace Vortex
{
    // ============================================================
    //  تحويل اللي المستخدم بيكتبه لعنوان حقيقي أو بحث
    // ============================================================
    public static class UrlUtil
    {
        public static string Normalize(string input, string searchUrl)
        {
            if (input == null) return null;
            string s = input.Trim();
            if (s.Length == 0) return null;

            // صفحات VORTEX الداخلية
            if (s == "vortex" || s == "vortex://newtab" || s == "newtab") return App.NewTab;
            if (s == "settings" || s == "الإعدادات" || s == "الاعدادات") return App.SettingsPage;
            if (s == "bookmarks" || s == "الإشارات") return App.BookmarksPage;
            if (s == "history" || s == "السجل") return App.HistoryPage;
            if (s == "downloads" || s == "التحميلات") return App.DownloadsPage;

            if (s.StartsWith("vortex://"))
            {
                if (s == "vortex://settings") return App.SettingsPage;
                if (s == "vortex://bookmarks") return App.BookmarksPage;
                if (s == "vortex://history") return App.HistoryPage;
                if (s == "vortex://downloads") return App.DownloadsPage;
                if (s == "vortex://licenses") return App.LicensesPage;
                return App.NewTab;
            }

            if (s.StartsWith("http://") || s.StartsWith("https://") || s.StartsWith("file://")) return s;
            if (s.StartsWith("about:")) return s;

            bool looksLikeUrl = s.IndexOf(' ') < 0 && (s.IndexOf('.') >= 0 || s.StartsWith("localhost"));
            if (looksLikeUrl) return "https://" + s;

            string engine = (searchUrl == null || searchUrl.Length == 0)
                ? "https://www.google.com/search?q="
                : searchUrl;
            return engine + Uri.EscapeDataString(s);
        }

        // الاسم اللي بيتعرض في شريط العنوان
        // بنعرض العنوان كامل زي باقي المتصفحات، مش مختصر
        public static string Pretty(string url)
        {
            if (url == null) return "";
            string s = url;
            if (s == App.NewTab || s == App.SettingsPage || s == App.BookmarksPage ||
                s == App.HistoryPage || s == App.DownloadsPage || s == App.LicensesPage) return "";
            return s;
        }

        public static string HostOf(string url)
        {
            if (url == null) return "";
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

        public static bool IsSecure(string url)
        {
            return url != null && url.StartsWith("https://");
        }
    }
}
