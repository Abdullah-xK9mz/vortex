// بدائل صغيرة عشان نختبر المنطق من غير ويندوز
using System.Collections.Generic;
namespace Vortex
{
    public class AppSettings { public List<string> AllowedSites = new List<string>(); }
    public static class SettingsStore { public static AppSettings Current = new AppSettings(); }
    public static class App
    {
        public const string Host = "vortex.local";
        public const string NewTab = "https://vortex.local/newtab.html";
        public const string SettingsPage = "https://vortex.local/settings.html";
        public const string BookmarksPage = "https://vortex.local/bookmarks.html";
        public const string HistoryPage = "https://vortex.local/history.html";
        public const string DownloadsPage = "https://vortex.local/downloads.html";
        public const string LicensesPage = "https://vortex.local/licenses.html";
    }
}
