using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace Vortex
{
    // ============================================================
    //  إعدادات VORTEX — بتتحفظ في data/settings.json
    // ============================================================
    [DataContract]
    public class AppSettings
    {
        [DataMember] public bool AdBlock;
        [DataMember] public bool Cosmetic;
        [DataMember] public bool BlockPopups;
        [DataMember] public bool DarkMode;
        [DataMember] public bool SleepTabs;
        [DataMember] public bool ShowCounter;
        [DataMember] public bool ShowBookmarksBar;
        [DataMember] public bool RestoreSession;
        [DataMember] public string SearchEngine;
        [DataMember] public string Wallpaper;
        [DataMember] public string HomePage;
        [DataMember] public List<string> AllowedSites;
        [DataMember] public bool WallpaperAsked;
        [DataMember] public bool WinSaved;
        [DataMember] public bool WinMax;
        [DataMember] public int WinX;
        [DataMember] public int WinY;
        [DataMember] public int WinW;
        [DataMember] public int WinH;
        [DataMember] public long TotalBlocks;

        public AppSettings()
        {
            AdBlock = true;
            Cosmetic = true;
            BlockPopups = true;
            DarkMode = true;
            SleepTabs = true;
            ShowCounter = true;
            ShowBookmarksBar = true;
            RestoreSession = true;
            SearchEngine = "google";
            Wallpaper = "wp1";
            WallpaperAsked = true;
            HomePage = "vortex://newtab";
            AllowedSites = new List<string>();
            TotalBlocks = 0;
        }

        public string SearchUrl
        {
            get
            {
                if (SearchEngine == "bing") return "https://www.bing.com/search?q=";
                if (SearchEngine == "duckduckgo") return "https://duckduckgo.com/?q=";
                if (SearchEngine == "brave") return "https://search.brave.com/search?q=";
                if (SearchEngine == "youtube") return "https://www.youtube.com/results?search_query=";
                return "https://www.google.com/search?q=";
            }
        }
    }

    public static class SettingsStore
    {
        public static AppSettings Current = new AppSettings();
        public static string FilePath = "";
        public static bool Dirty;

        public static void Load(string path)
        {
            FilePath = path;
            try
            {
                if (File.Exists(path))
                {
                    using (FileStream fs = File.OpenRead(path))
                    {
                        DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AppSettings));
                        AppSettings loaded = (AppSettings)ser.ReadObject(fs);
                        if (loaded != null) Current = loaded;
                    }
                }
                if (Current.AllowedSites == null) Current.AllowedSites = new List<string>();
                if (Current.SearchEngine == null) Current.SearchEngine = "google";
                if (Current.Wallpaper == null) Current.Wallpaper = "";
                // أول مرة: الخلفية الطبيعية تشتغل لوحدها
                if (!Current.WallpaperAsked)
                {
                    Current.WallpaperAsked = true;
                    if (Current.Wallpaper.Length == 0) Current.Wallpaper = "wp1";
                    Dirty = true;
                    Save();
                }
                if (Current.HomePage == null || Current.HomePage.Length == 0) Current.HomePage = "vortex://newtab";

                // ترقية من نسخة قديمة: صفحة البداية القديمة اتغيّر اسمها
                if (Current.HomePage.IndexOf("start.html") >= 0) Current.HomePage = "vortex://newtab";
            }
            catch
            {
                Current = new AppSettings();
            }
        }

        public static void SaveIfDirty()
        {
            if (Dirty) Save();
        }

        public static void Save()
        {
            try
            {
                if (FilePath == null || FilePath.Length == 0) return;
                string dir = Path.GetDirectoryName(FilePath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string tmp = FilePath + ".tmp";
                using (FileStream fs = File.Create(tmp))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AppSettings));
                    ser.WriteObject(fs, Current);
                }
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
                Dirty = false;
            }
            catch { }
        }
    }
}
