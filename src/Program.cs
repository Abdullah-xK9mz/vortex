using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

namespace Vortex
{
    // ============================================================
    //  الحاجات المشتركة
    // ============================================================
    public static class App
    {
        public static string Root;
        public static string AssetsDir;
        public static string DataDir;
        public static CoreWebView2Environment Env;
        public static Blocker Block = new Blocker();

        // بنعرّف نفسنا ككروم عادي على ويندوز، عشان المواقع ماتعاملهوش كبوت
        public static string UserAgent =
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
            "(KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

        // الصفحات الداخلية بتيجي من دومين وهمي جوه البرنامج
        public const string Host = "vortex.local";
        public const string NewTab = "https://vortex.local/newtab.html";
        public const string SettingsPage = "https://vortex.local/settings.html";
        public const string BookmarksPage = "https://vortex.local/bookmarks.html";
        public const string HistoryPage = "https://vortex.local/history.html";
        public const string DownloadsPage = "https://vortex.local/downloads.html";
        public const string LicensesPage = "https://vortex.local/licenses.html";
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            App.Root = AppDomain.CurrentDomain.BaseDirectory;
            App.AssetsDir = Path.Combine(App.Root, "assets");
            App.DataDir = Path.Combine(App.Root, "data");
            try { if (!Directory.Exists(App.DataDir)) Directory.CreateDirectory(App.DataDir); }
            catch { }

            SettingsStore.Load(Path.Combine(App.DataDir, "settings.json"));
            App.Block.Load(Path.Combine(App.DataDir, "blocklist.txt"));
            App.Block.RebuildAllowed();
            Store.Init(App.DataDir);
            Theme.Apply(SettingsStore.Current.DarkMode);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
            {
                MessageBox.Show("حصل خطأ في VORTEX:\n" + e.Exception.Message,
                                "VORTEX", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            };

            bool isPrivate = false;
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "--private") isPrivate = true;

            Application.Run(new MainForm(isPrivate));
        }
    }
}
