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
        public static bool Diagnostic;

        // بنعرّف نفسنا ككروم عادي على ويندوز، عشان المواقع ماتعاملهوش كبوت
        public static string UserAgent =
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
            "(KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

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
        private static int Main(string[] args)
        {
            bool isPrivate = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--private") isPrivate = true;
                if (args[i] == "--diag") App.Diagnostic = true;
            }

            // كل حاجة جوه try: أي خطأ بيتكتب في ملف وبيظهر في رسالة
            try
            {
                App.Root = AppDomain.CurrentDomain.BaseDirectory;
                App.AssetsDir = Path.Combine(App.Root, "assets");
                App.DataDir = Path.Combine(App.Root, "data");

                Log.Init();

                // ---------- التأكد إن الملفات كلها موجودة ----------
                string missing = Preflight();
                if (missing != null)
                {
                    Log.Write("preflight failed: " + missing);
                    Log.Fatal("VORTEX — ملفات ناقصة",
                        "البرنامج مش لاقي ملفات محتاجها:\n\n" + missing +
                        "\n\nفك ضغط VORTEX.zip كامل في مجلد، وبعدين شغّل Vortex.exe من جوه المجلد.\n" +
                        "لو شغّلت الملف من جوه الـ zip على طول، ويندوز بيفتحه لوحده من غير باقي الملفات.");
                    return 2;
                }

                // ---------- البيانات ----------
                Log.Write("step: create data folder");
                try { if (!Directory.Exists(App.DataDir)) Directory.CreateDirectory(App.DataDir); }
                catch (Exception ex) { Log.Error("create data dir", ex); }

                Log.Write("step: load settings");
                SettingsStore.Load(Path.Combine(App.DataDir, "settings.json"));

                Log.Write("step: load blocklist");
                App.Block.Load(Path.Combine(App.DataDir, "blocklist.txt"));
                App.Block.RebuildAllowed();
                Log.Write("blocklist rules: " + App.Block.LoadedCount);

                Log.Write("step: load store");
                Store.Init(App.DataDir);

                Log.Write("step: theme");
                Theme.Apply(SettingsStore.Current.DarkMode);

                // ---------- الواجهة ----------
                Log.Write("step: EnableVisualStyles");
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
                {
                    Log.Error("ThreadException", e.Exception);
                    Log.Fatal("VORTEX — خطأ",
                        "حصل خطأ والبرنامج هيكمل:\n\n" + e.Exception.Message);
                };

                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
                {
                    Exception ex = e.ExceptionObject as Exception;
                    Log.Error("AppDomain.UnhandledException", ex);
                };

                Log.Write("step: new MainForm");
                MainForm form = new MainForm(isPrivate);

                Log.Write("step: Application.Run");
                Application.Run(form);
                Log.Write("exit: normal");
                return 0;
            }
            catch (Exception ex)
            {
                Log.Error("Main", ex);
                Log.Fatal("VORTEX — مش قادر يفتح",
                    "البرنامج وقف وهو بيفتح:\n\n" + ex.GetType().Name + ": " + ex.Message);
                return 1;
            }
        }

        // الملفات اللي البرنامج مش بيشتغل من غيرها
        private static string Preflight()
        {
            string[] must = new string[] {
                "Vortex.exe",
                "Microsoft.Web.WebView2.Core.dll",
                "Microsoft.Web.WebView2.WinForms.dll",
                "WebView2Loader.dll",
                Path.Combine("assets", "newtab.html"),
                Path.Combine("assets", "style.css"),
                Path.Combine("data", "blocklist.txt")
            };
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < must.Length; i++)
            {
                string full = Path.Combine(App.Root, must[i]);
                if (!File.Exists(full)) sb.AppendLine("- " + must[i]);
            }
            Log.Write("preflight: " + (sb.Length == 0 ? "ok" : "missing files"));
            return sb.Length == 0 ? null : sb.ToString();
        }
    }
}
