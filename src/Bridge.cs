using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace Vortex
{
    // ============================================================
    //  الرسائل بين صفحات VORTEX والبرنامج
    // ============================================================
    [DataContract]
    public class BridgeMsg
    {
        [DataMember] public string cmd;
        [DataMember] public string key;
        [DataMember] public string value;
        [DataMember] public string host;
        [DataMember] public string url;
        [DataMember] public bool shift;
    }

    public static class Bridge
    {
        public static string Version = "1.0";

        public static BridgeMsg Parse(string json)
        {
            try
            {
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(BridgeMsg));
                using (MemoryStream ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    BridgeMsg m = (BridgeMsg)ser.ReadObject(ms);
                    if (m != null) return m;
                }
            }
            catch { }
            return new BridgeMsg();
        }

        public static string Esc(string s)
        {
            if (s == null) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '"' || c == '\\') { sb.Append('\\'); sb.Append(c); }
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') { }
                else if (c < ' ') { }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        private static string B(bool v) { return v ? "true" : "false"; }

        // حالة الإعدادات
        public static string StateJson()
        {
            AppSettings s = SettingsStore.Current;
            if (s == null) { s = new AppSettings(); SettingsStore.Current = s; }
            if (s.AllowedSites == null) s.AllowedSites = new List<string>();
            StringBuilder sb = new StringBuilder();
            sb.Append("{");
            sb.Append("\"adblock\":" + B(s.AdBlock) + ",");
            sb.Append("\"cosmetic\":" + B(s.Cosmetic) + ",");
            sb.Append("\"popups\":" + B(s.BlockPopups) + ",");
            sb.Append("\"dark\":" + B(s.DarkMode) + ",");
            sb.Append("\"sleep\":" + B(s.SleepTabs) + ",");
            sb.Append("\"counter\":" + B(s.ShowCounter) + ",");
            sb.Append("\"bookmarksbar\":" + B(s.ShowBookmarksBar) + ",");
            sb.Append("\"restore\":" + B(s.RestoreSession) + ",");
            sb.Append("\"engine\":\"" + Esc(s.SearchEngine) + "\",");
            sb.Append("\"home\":\"" + Esc(s.HomePage) + "\",");
            sb.Append("\"wallpaper\":\"" + Esc(s.Wallpaper) + "\",");
            sb.Append("\"total\":" + s.TotalBlocks + ",");
            sb.Append("\"session\":" + App.Block.SessionBlocks + ",");
            sb.Append("\"popupsBlocked\":" + App.Block.PopupsBlocked + ",");
            sb.Append("\"rules\":" + App.Block.LoadedCount + ",");
            sb.Append("\"version\":\"" + Esc(Version) + "\",");
            sb.Append("\"allowed\":[");
            List<string> list = s.AllowedSites;
            if (list == null) list = new List<string>();
            for (int i = 0; i < list.Count; i++)
            {
                if (i > 0) sb.Append(",");
                sb.Append("\"" + Esc(list[i]) + "\"");
            }
            sb.Append("]}");
            return sb.ToString();
        }

        // الإشارات
        public static string BookmarksJson()
        {
            StringBuilder sb = new StringBuilder("[");
            for (int i = 0; i < Store.Bookmarks.Count; i++)
            {
                Bookmark b = Store.Bookmarks[i];
                if (i > 0) sb.Append(",");
                sb.Append("{\"title\":\"" + Esc(b.Title) + "\",\"url\":\"" + Esc(b.Url) + "\",\"added\":" + b.Added + "}");
            }
            sb.Append("]");
            return sb.ToString();
        }

        // السجل
        public static string HistoryJson()
        {
            StringBuilder sb = new StringBuilder("[");
            for (int i = 0; i < Store.History.Count; i++)
            {
                HistoryItem h = Store.History[i];
                if (i > 0) sb.Append(",");
                sb.Append("{\"title\":\"" + Esc(h.Title) + "\",\"url\":\"" + Esc(h.Url) +
                          "\",\"time\":" + h.Time + ",\"visits\":" + h.Visits + "}");
            }
            sb.Append("]");
            return sb.ToString();
        }

        // التحميلات
        public static string DownloadsJson()
        {
            StringBuilder sb = new StringBuilder("[");
            for (int i = 0; i < Store.Downloads.Count; i++)
            {
                DownloadItem d = Store.Downloads[i];
                if (i > 0) sb.Append(",");
                sb.Append("{\"name\":\"" + Esc(d.FileName) + "\",\"url\":\"" + Esc(d.Url) +
                          "\",\"path\":\"" + Esc(d.Path) + "\",\"time\":" + d.Time +
                          ",\"bytes\":" + d.Bytes + ",\"done\":" + B(d.Done) + ",\"failed\":" + B(d.Failed) + "}");
            }
            sb.Append("]");
            return sb.ToString();
        }
    }
}
