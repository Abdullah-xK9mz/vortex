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

        public static string CurrentVersion = "1.0.5";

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

        // مسار API على جيت هاب: مش بيتأثر بكاش الـ CDN، بنستخدمه لو النسخة الخام متأخرة
        public const string ApiUrl =
            "https://api.github.com/repos/Abdullah-xK9mz/vortex/contents/update.json";

        private static void Check(Action<string> onUpdated)
        {
            Log.Step("update: check");
            try
            {
                if (IsAdmin())
                {
                    Log.Write("update: skipped, running as administrator");
                    return;
                }

                WebClient wc = new WebClient();
                wc.Headers.Add("User-Agent", App.UserAgent);

                string json = wc.DownloadString(ManifestUrl);
                Log.Write("update: manifest from raw, " + json.Length + " chars");
                UpdateManifest m = Parse(json);
                if (m == null || m.version == null || m.url == null)
                {
                    Log.Write("update: manifest unreadable or incomplete");
                    return;
                }
                Log.Write("update: remote " + m.version + " / local " + CurrentVersion);

                if (CompareVersion(m.version, CurrentVersion) <= 0)
                {
                    Log.Write("update: raw says up to date");
                    UpdateManifest fresh = FromApi(wc);
                    if (fresh == null || fresh.version == null || fresh.url == null ||
                        CompareVersion(fresh.version, CurrentVersion) <= 0)
                    {
                        Log.Write("update: api agrees, nothing to do");
                        return;
                    }
                    m = fresh;
                    Log.Write("update: api reports newer version " + m.version);
                }

                string targetDir = App.Root.TrimEnd('\\');
                string targetExe = Path.Combine(targetDir, "Vortex.exe");
                if (!File.Exists(targetExe))
                {
                    Log.Write("update: no Vortex.exe next to the app, stop");
                    return;
                }

                string tmp = Path.Combine(Path.GetTempPath(), "vortex-update-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tmp);
                string zip = Path.Combine(tmp, "update.zip");

                Log.Write("update: downloading " + m.url);
                wc.DownloadFile(m.url, zip);
                long size = new FileInfo(zip).Length;
                Log.Write("update: downloaded " + size + " bytes");

                string hash = Sha256Of(zip);
                if (hash == null || m.sha256 == null)
                {
                    Log.Write("update: no hash to compare, stop");
                    return;
                }
                if (!string.Equals(hash, m.sha256.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    Log.Write("update: hash mismatch, expected " + m.sha256.Trim() + " got " + hash +
                              " (will retry next launch)");
                    return;
                }
                Log.Write("update: hash ok");

                string stage = Path.Combine(tmp, "stage");
                ZipFile.ExtractToDirectory(zip, stage);
                string stagedExe = FindFile(stage, "Vortex.exe");
                if (stagedExe == null)
                {
                    Log.Write("update: staged zip has no Vortex.exe, stop");
                    return;
                }
                string stagedRoot = Path.GetDirectoryName(stagedExe);
                if (!File.Exists(Path.Combine(stagedRoot, "assets", "newtab.html")))
                {
                    Log.Write("update: staged zip has no assets, stop");
                    return;
                }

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

                Log.Write("update: swap scheduled, restarting into " + m.version);
                if (onUpdated != null)
                    onUpdated("اتحدّث VORTEX للنسخة " + m.version + " — بيعيد التشغيل");
            }
            catch (Exception ex)
            {
                // أي مشكلة في التحديث: البرنامج بيكمل عادي، بس بنسجّل السبب
                Log.Error("update: failed", ex);
            }
        }

        // بيقرأ نفس المانيفست من API جيت هاب (base64) عشان كاش الـ CDN مايأخرش التحديث
        private static UpdateManifest FromApi(WebClient wc)
        {
            try
            {
                wc.Headers["Accept"] = "application/vnd.github+json";
                string json = wc.DownloadString(ApiUrl);
                string b64 = Field(json, "content");
                if (b64 == null) { Log.Write("update: api returned no content"); return null; }
                b64 = b64.Replace("\\n", "").Replace("\n", "").Replace("\r", "");
                byte[] raw = Convert.FromBase64String(b64);
                return Parse(Encoding.UTF8.GetString(raw));
            }
            catch (Exception ex) { Log.Error("update: api", ex); return null; }
            finally { try { wc.Headers["Accept"] = "*/*"; } catch { } }
        }

        // استخراج قيمة نصية بسيطة من JSON من غير مكتبة زيادة
        private static string Field(string json, string name)
        {
            try
            {
                string key = "\"" + name + "\"";
                int i = json.IndexOf(key, StringComparison.Ordinal);
                if (i < 0) return null;
                i = json.IndexOf(':', i + key.Length);
                if (i < 0) return null;
                i = json.IndexOf('"', i + 1);
                if (i < 0) return null;
                int end = json.IndexOf('"', i + 1);
                if (end < 0) return null;
                return json.Substring(i + 1, end - i - 1);
            }
            catch { return null; }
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
