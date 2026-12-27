using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace Vortex
{
    // ============================================================
    //  التحديث الذاتي: بيسأل المستودع لو فيه نسخة أحدث، وينزّلها
    //  ويتأكد منها قبل ما يلمس أي حاجة
    //  مفيش تحديث وإحنا شغالين أدمن، ومفيش استبدال قبل ما البصمة تطابق
    // ============================================================
    [DataContract]
    internal class UpdateManifest
    {
        [DataMember] public string version;
        [DataMember] public string url;
        [DataMember] public string sha256;
        [DataMember] public string note;
    }

    public static class Updater
    {
        public const string ManifestUrl =
            "https://raw.githubusercontent.com/Abdullah-xK9mz/vortex/main/update.json";

        public static string CurrentVersion = "1.0.1";

        public static void CheckInBackground(Action<string> onUpdated)
        {
            try
            {
                Thread t = new Thread(delegate () { Check(onUpdated); });
                t.IsBackground = true;
                t.Start();
            }
            catch { }
        }

        private static void Check(Action<string> onUpdated)
        {
            try
            {
                if (IsAdmin()) return;

                WebClient wc = new WebClient();
                wc.Headers.Add("User-Agent", App.UserAgent);
                string json = wc.DownloadString(ManifestUrl);
                UpdateManifest m = Parse(json);
                if (m == null || m.version == null || m.url == null) return;
                if (CompareVersion(m.version, CurrentVersion) <= 0) return;

                string targetDir = App.Root.TrimEnd('\\');
                string targetExe = Path.Combine(targetDir, "Vortex.exe");
                if (!File.Exists(targetExe)) return;

                string tmp = Path.Combine(Path.GetTempPath(), "vortex-update-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tmp);
                string zip = Path.Combine(tmp, "update.zip");
                wc.DownloadFile(m.url, zip);

                // التحقق قبل أي استبدال
                string hash = Sha256Of(zip);
                if (hash == null || m.sha256 == null) return;
                if (!string.Equals(hash, m.sha256.Trim(), StringComparison.OrdinalIgnoreCase)) return;

                string stage = Path.Combine(tmp, "stage");
                ZipFile.ExtractToDirectory(zip, stage);
                string stagedExe = FindFile(stage, "Vortex.exe");
                if (stagedExe == null) return;
                string stagedRoot = Path.GetDirectoryName(stagedExe);
                if (!File.Exists(Path.Combine(stagedRoot, "assets", "newtab.html"))) return;

                string cmd = Path.Combine(tmp, "apply.cmd");
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("@echo off");
                sb.AppendLine(":wait");
                sb.AppendLine("tasklist /fi \"imagename eq Vortex.exe\" | find /i \"Vortex.exe\" >nul");
                sb.AppendLine("if not errorlevel 1 (");
                sb.AppendLine("  timeout /t 1 /nobreak >nul");
                sb.AppendLine("  goto wait");
                sb.AppendLine(")");
                sb.AppendLine("xcopy /y /s /q \"" + stagedRoot + "\\*\" \"" + targetDir + "\\\" >nul");
                sb.AppendLine("start \"\" \"" + targetExe + "\"");
                File.WriteAllText(cmd, sb.ToString(), Encoding.Default);

                System.Diagnostics.ProcessStartInfo psi =
                    new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c \"" + cmd + "\"");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
                System.Diagnostics.Process.Start(psi);

                if (onUpdated != null)
                    onUpdated("اتحدّث VORTEX للنسخة " + m.version + " — بيعيد التشغيل");
            }
            catch
            {
                // أي مشكلة في التحديث: البرنامج بيكمل عادي
            }
        }

        private static UpdateManifest Parse(string json)
        {
            try
            {
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(UpdateManifest));
                using (MemoryStream ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                    return (UpdateManifest)ser.ReadObject(ms);
            }
            catch { return null; }
        }

        private static string Sha256Of(string path)
        {
            try
            {
                using (SHA256 sha = SHA256.Create())
                using (FileStream fs = File.OpenRead(path))
                {
                    byte[] hash = sha.ComputeHash(fs);
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                    return sb.ToString();
                }
            }
            catch { return null; }
        }

        private static string FindFile(string dir, string name)
        {
            try
            {
                string[] hits = Directory.GetFiles(dir, name, SearchOption.AllDirectories);
                return hits.Length > 0 ? hits[0] : null;
            }
            catch { return null; }
        }

        private static int CompareVersion(string a, string b)
        {
            try
            {
                Version va = new Version(Normalize(a));
                Version vb = new Version(Normalize(b));
                return va.CompareTo(vb);
            }
            catch { return 0; }
        }

        private static string Normalize(string v)
        {
            if (v == null) return "0";
            v = v.Trim();
            int parts = v.Split('.').Length;
            while (parts < 2) { v += ".0"; parts++; }
            return v;
        }

        public static bool IsAdmin()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal p = new WindowsPrincipal(id);
                    return p.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch { return true; }
        }
    }
}
