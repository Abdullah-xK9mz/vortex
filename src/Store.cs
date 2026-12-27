using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace Vortex
{
    // ============================================================
    //  البيانات المحفوظة: الإشارات، السجل، التحميلات، الجلسة
    // ============================================================
    [DataContract]
    public class Bookmark
    {
        [DataMember] public string Title;
        [DataMember] public string Url;
        [DataMember] public long Added;
    }

    [DataContract]
    public class HistoryItem
    {
        [DataMember] public string Title;
        [DataMember] public string Url;
        [DataMember] public long Time;
        [DataMember] public int Visits;
    }

    [DataContract]
    public class DownloadItem
    {
        [DataMember] public string FileName;
        [DataMember] public string Url;
        [DataMember] public string Path;
        [DataMember] public long Time;
        [DataMember] public long Bytes;
        [DataMember] public bool Done;
        [DataMember] public bool Failed;
    }

    [DataContract] internal class BookmarkFile { [DataMember] public List<Bookmark> Items; }
    [DataContract] internal class HistoryFile { [DataMember] public List<HistoryItem> Items; }
    [DataContract] internal class DownloadFile { [DataMember] public List<DownloadItem> Items; }
    [DataContract] internal class SessionFile { [DataMember] public List<string> Urls; }

    public static class Store
    {
        public static List<Bookmark> Bookmarks = new List<Bookmark>();
        public static List<HistoryItem> History = new List<HistoryItem>();
        public static List<DownloadItem> Downloads = new List<DownloadItem>();

        private static string _dir = "";

        public static void Init(string dataDir)
        {
            _dir = dataDir;
            try { if (!Directory.Exists(_dir)) Directory.CreateDirectory(_dir); }
            catch { }
            Bookmarks = LoadBookmarks(PathOf("bookmarks.json"));
            History = LoadHistory(PathOf("history.json"));
            Downloads = LoadDownloads(PathOf("downloads.json"));
            if (Bookmarks == null) Bookmarks = new List<Bookmark>();
            if (History == null) History = new List<HistoryItem>();
            if (Downloads == null) Downloads = new List<DownloadItem>();
        }

        private static string PathOf(string name) { return Path.Combine(_dir, name); }

        private static List<Bookmark> LoadBookmarks(string path)
        {
            try
            {
                if (!File.Exists(path)) return new List<Bookmark>();
                using (FileStream fs = File.OpenRead(path))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(BookmarkFile));
                    BookmarkFile f = (BookmarkFile)ser.ReadObject(fs);
                    return f == null || f.Items == null ? new List<Bookmark>() : f.Items;
                }
            }
            catch { return new List<Bookmark>(); }
        }

        private static List<HistoryItem> LoadHistory(string path)
        {
            try
            {
                if (!File.Exists(path)) return new List<HistoryItem>();
                using (FileStream fs = File.OpenRead(path))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(HistoryFile));
                    HistoryFile f = (HistoryFile)ser.ReadObject(fs);
                    return f == null || f.Items == null ? new List<HistoryItem>() : f.Items;
                }
            }
            catch { return new List<HistoryItem>(); }
        }

        private static List<DownloadItem> LoadDownloads(string path)
        {
            try
            {
                if (!File.Exists(path)) return new List<DownloadItem>();
                using (FileStream fs = File.OpenRead(path))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(DownloadFile));
                    DownloadFile f = (DownloadFile)ser.ReadObject(fs);
                    return f == null || f.Items == null ? new List<DownloadItem>() : f.Items;
                }
            }
            catch { return new List<DownloadItem>(); }
        }

        private static void Write<T>(string path, T file)
        {
            try
            {
                string tmp = path + ".tmp";
                using (FileStream fs = File.Create(tmp))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(T));
                    ser.WriteObject(fs, file);
                }
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch { }
        }

        // ---------- الإشارات ----------
        public static void SaveBookmarks()
        {
            BookmarkFile f = new BookmarkFile();
            f.Items = Bookmarks;
            Write(PathOf("bookmarks.json"), f);
        }

        public static bool IsBookmarked(string url)
        {
            if (url == null) return false;
            for (int i = 0; i < Bookmarks.Count; i++)
                if (string.Equals(Bookmarks[i].Url, url, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static void AddBookmark(string url, string title)
        {
            if (url == null || url.Length == 0) return;
            if (IsBookmarked(url)) return;
            Bookmark b = new Bookmark();
            b.Url = url;
            b.Title = (title == null || title.Length == 0) ? url : title;
            b.Added = Now();
            Bookmarks.Add(b);
            SaveBookmarks();
        }

        public static void RemoveBookmark(string url)
        {
            for (int i = Bookmarks.Count - 1; i >= 0; i--)
            {
                if (string.Equals(Bookmarks[i].Url, url, StringComparison.OrdinalIgnoreCase))
                {
                    Bookmarks.RemoveAt(i);
                    SaveBookmarks();
                    return;
                }
            }
        }

        public static void ToggleBookmark(string url, string title)
        {
            if (IsBookmarked(url)) RemoveBookmark(url);
            else AddBookmark(url, title);
        }

        // ---------- السجل ----------
        private static DateTime _lastHistorySave = DateTime.MinValue;
        private static bool _historyDirty;

        // بنكتب ملف السجل كل 5 ثواني بالكتير، مش مع كل صفحة
        public static void SaveHistoryThrottled()
        {
            if ((DateTime.Now - _lastHistorySave).TotalSeconds < 5) { _historyDirty = true; return; }
            SaveHistory();
            _lastHistorySave = DateTime.Now;
            _historyDirty = false;
        }

        public static void FlushHistory()
        {
            if (!_historyDirty) return;
            SaveHistory();
            _historyDirty = false;
        }

        public static void AddHistory(string url, string title)
        {
            if (url == null) return;
            if (url.StartsWith("vortex://")) return;
            if (url.StartsWith("about:")) return;
            for (int i = 0; i < History.Count; i++)
            {
                if (string.Equals(History[i].Url, url, StringComparison.OrdinalIgnoreCase))
                {
                    HistoryItem h = History[i];
                    h.Time = Now();
                    h.Visits = h.Visits + 1;
                    if (title != null && title.Length > 0) h.Title = title;
                    History.RemoveAt(i);
                    History.Insert(0, h);
                    SaveHistoryThrottled();
                    return;
                }
            }
            HistoryItem item = new HistoryItem();
            item.Url = url;
            item.Title = (title == null || title.Length == 0) ? url : title;
            item.Time = Now();
            item.Visits = 1;
            History.Insert(0, item);
            while (History.Count > 3000) History.RemoveAt(History.Count - 1);
            SaveHistory();
        }

        public static void SaveHistory()
        {
            HistoryFile f = new HistoryFile();
            f.Items = History;
            Write(PathOf("history.json"), f);
        }

        public static void ClearHistory()
        {
            History.Clear();
            SaveHistory();
        }

        // ---------- التحميلات ----------
        public static void SaveDownloads()
        {
            DownloadFile f = new DownloadFile();
            f.Items = Downloads;
            Write(PathOf("downloads.json"), f);
        }

        public static DownloadItem FindDownload(string path)
        {
            for (int i = 0; i < Downloads.Count; i++)
                if (string.Equals(Downloads[i].Path, path, StringComparison.OrdinalIgnoreCase)) return Downloads[i];
            return null;
        }

        // ---------- الجلسة ----------
        public static void SaveSession(List<string> urls)
        {
            SessionFile f = new SessionFile();
            f.Urls = urls;
            Write(PathOf("session.json"), f);
        }

        public static List<string> LoadSession()
        {
            try
            {
                string path = PathOf("session.json");
                if (!File.Exists(path)) return new List<string>();
                using (FileStream fs = File.OpenRead(path))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(SessionFile));
                    SessionFile f = (SessionFile)ser.ReadObject(fs);
                    return f == null || f.Urls == null ? new List<string>() : f.Urls;
                }
            }
            catch { return new List<string>(); }
        }

        public static long Now()
        {
            return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
        }
    }
}
