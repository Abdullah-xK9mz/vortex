using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Vortex
{
    // ============================================================
    //  سجل التشخيص: بيكتب كل خطوة في ملف نصي
    //  الأول جنب البرنامج، ولو مش مسموح، في مجلد المستخدم
    // ============================================================
    public static class Log
    {
        public static string Path = "";
        public static string CurrentStep = "start";
        private static bool _failed;

        // بنسجل اسم الخطوة الحالية، عشان أي خطأ بعدها يقول إحنا فين
        public static void Step(string name)
        {
            CurrentStep = name;
            Write("step: " + name);
        }

        public static void Init()
        {
            // بنكتب جنب البرنامج
            try
            {
                string p = System.IO.Path.Combine(App.Root, "vortex-log.txt");
                Rotate(p);
                File.WriteAllText(p, "", Encoding.UTF8);
                Path = p;
            }
            catch
            {
                // لو المجلد مش مسموح (زي Program Files) بنكتب في بيانات المستخدم
                try
                {
                    string dir = System.IO.Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VORTEX");
                    Directory.CreateDirectory(dir);
                    string p = System.IO.Path.Combine(dir, "vortex-log.txt");
                    Rotate(p);
                    File.WriteAllText(p, "", Encoding.UTF8);
                    Path = p;
                }
                catch { _failed = true; Path = ""; }
            }

            Write("VORTEX starting");
            Write("time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            Write("exe: " + Application.ExecutablePath);
            Write("root: " + App.Root);
            Write("os: " + Environment.OSVersion + "  64bit=" + Environment.Is64BitOperatingSystem +
                  "  clr=" + Environment.Version);
            Write("args: " + string.Join(" ", Environment.GetCommandLineArgs()));
            Write("net48 release: " + NetRelease());
            Write("webview2 runtime: " + WebViewRuntime());
        }

        private static void Rotate(string path)
        {
            try
            {
                if (!File.Exists(path)) return;
                string prev = System.IO.Path.Combine(
                    System.IO.Path.GetDirectoryName(path), "vortex-log.prev.txt");
                if (File.Exists(prev)) File.Delete(prev);
                File.Move(path, prev);
            }
            catch { }
        }

        public static void Write(string line)
        {
            if (_failed || Path.Length == 0) return;
            try { File.AppendAllText(Path, line + "\r\n", Encoding.UTF8); }
            catch { _failed = true; }
        }

        public static void Error(string where, Exception ex)
        {
            if (ex == null) { Write("ERROR " + where); return; }
            Write("ERROR at step [" + CurrentStep + "] in " + where + ": " +
                  ex.GetType().Name + ": " + ex.Message);
            Write(ex.ToString());
            Exception inner = ex.InnerException;
            int depth = 0;
            while (inner != null && depth < 3)
            {
                Write("  inner[" + depth + "]: " + inner.GetType().Name + ": " + inner.Message);
                Write(inner.StackTrace);
                inner = inner.InnerException;
                depth++;
            }
        }

        // رقم إصدار .NET Framework من الريجستري
        public static string NetRelease()
        {
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine
                    .OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full"))
                {
                    if (k == null) return "not found";
                    object v = k.GetValue("Release");
                    return v == null ? "unknown" : v.ToString();
                }
            }
            catch { return "unknown"; }
        }

        // إصدار WebView2 Runtime
        public static string WebViewRuntime()
        {
            string[] keys = new string[] {
                @"SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}",
                @"SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}" };
            for (int i = 0; i < keys.Length; i++)
            {
                try
                {
                    using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(keys[i]))
                    {
                        if (k == null) continue;
                        object v = k.GetValue("pv");
                        if (v != null) return v.ToString();
                    }
                }
                catch { }
            }
            return "not found";
        }

        // رسالة خطأ واضحة للمستخدم
        public static void Fatal(string title, string message)
        {
            Write("FATAL: " + message);
            try
            {
                string extra = Path.Length > 0 ? "\n\nالملف اللي فيه التفاصيل:\n" + Path : "";
                MessageBox.Show(message + extra, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { }
        }
    }
}
