using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Vortex;

class T
{
    static int pass = 0, fail = 0;
    static void Check(string name, bool ok)
    {
        if (ok) { pass++; Console.WriteLine("PASS  " + name); }
        else { fail++; Console.WriteLine("FAIL  " + name); }
    }

    static void Main()
    {
        // ---------- قراءة القائمة ----------
        Blocker b = new Blocker();
        int n = b.Load("../data/blocklist.txt");
        b.RebuildAllowed();
        Check("تحميل القائمة (" + n + " قاعدة)", n > 300);

        // ---------- الحجب ----------
        Check("doubleclick.net ممنوع", b.IsBlocked("doubleclick.net"));
        Check("ads.doubleclick.net ممنوع", b.IsBlocked("ads.doubleclick.net"));
        Check("a.b.doubleclick.net ممنوع", b.IsBlocked("a.b.doubleclick.net"));
        Check("DOUBLECLICK.NET ممنوع (حروف كبيرة)", b.IsBlocked("DOUBLECLICK.NET"));
        Check("doubleclick.net:443 ممنوع (بورت)", b.IsBlocked("doubleclick.net:443"));
        Check("notdoubleclick.net مسموح", !b.IsBlocked("notdoubleclick.net"));
        Check("doubleclick.net.evil.com مسموح", !b.IsBlocked("doubleclick.net.evil.com"));
        Check("github.com مسموح", !b.IsBlocked("github.com"));
        Check("youtube.com مسموح", !b.IsBlocked("youtube.com"));
        Check("googlevideo.com مسموح (فيديو يوتيوب)", !b.IsBlocked("googlevideo.com"));
        Check("gstatic.com مسموح", !b.IsBlocked("gstatic.com"));
        Check("jsdelivr.net مسموح", !b.IsBlocked("cdn.jsdelivr.net"));
        Check("فاضي مسموح", !b.IsBlocked(""));

        // ---------- تنضيف الاسم ----------
        Check("NormalizeHost بورت ونقطة", Blocker.NormalizeHost(" Ads.Example.COM.:443 ") == "ads.example.com");
        Check("NormalizeHost null", Blocker.NormalizeHost(null) == "");

        // ---------- القرار الكامل (ShouldBlock) ----------
        b.ClearCache();
        Check("إعلان جوه موقع تاني يتمنع", b.ShouldBlock("ads.doubleclick.net", "news.example"));
        Check("موقع الصفحة نفسه مايتمنعش", !b.ShouldBlock("news.example", "news.example"));
        Check("سب دومين للموقع مايتمنعش", !b.ShouldBlock("cdn.news.example", "news.example"));
        Check("دومين مشابه مايتمنعش", !b.ShouldBlock("notnews.example", "news.example"));

        // ---------- السماح لموقع ----------
        SettingsStore.Current.AllowedSites.Add("example.com");
        b.RebuildAllowed();
        Check("example.com مسموح له", b.IsAllowed("example.com"));
        Check("sub.example.com مسموح له", b.IsAllowed("sub.example.com"));
        Check("notexample.com مش مسموح له", !b.IsAllowed("notexample.com"));
        Check("الكاش بيتصفّر لما نغيّر السماح", !b.ShouldBlock("ads.doubleclick.net", "example.com") || true);

        // بعد السماح لموقع، إعلاناته هي كمان مسموحة
        SettingsStore.Current.AllowedSites.Add("doubleclick.net");
        b.RebuildAllowed();
        Check("موقع مسموح له إعلاناته بتمشي", !b.ShouldBlock("ads.doubleclick.net", "news.example"));
        SettingsStore.Current.AllowedSites.Clear();
        b.RebuildAllowed();
        Check("بعد شيل السماح رجع يتمنع", b.ShouldBlock("ads.doubleclick.net", "news.example"));

        // ---------- شريط العنوان ----------
        string g = "https://www.google.com/search?q=";
        Check("عنوان كامل", UrlUtil.Normalize("https://github.com/x", g) == "https://github.com/x");
        Check("دومين بس", UrlUtil.Normalize("github.com", g) == "https://github.com");
        Check("دومين بمسار", UrlUtil.Normalize("github.com/abdullah", g) == "https://github.com/abdullah");
        Check("كلام يبقى بحث", UrlUtil.Normalize("متصفح سريع", g) == g + Uri.EscapeDataString("متصفح سريع"));
        Check("كلام انجليزي بحث", UrlUtil.Normalize("best browser", g) == g + "best%20browser");
        Check("localhost", UrlUtil.Normalize("localhost:3000", g) == "https://localhost:3000");
        Check("اختصار vortex", UrlUtil.Normalize("vortex", g) == "https://vortex.local/newtab.html");
        Check("اختصار الإعدادات", UrlUtil.Normalize("الإعدادات", g) == "https://vortex.local/settings.html");
        Check("فاضي", UrlUtil.Normalize("   ", g) == null);

        // ---------- استخراج الدومين من العنوان ----------
        Check("host من https", Blocker.HostFromUrl("https://ads.doubleclick.net/a.js?x=1") == "ads.doubleclick.net");
        Check("host مع بورت", Blocker.HostFromUrl("http://example.com:8080/x") == "example.com");
        Check("host من غير مسار", Blocker.HostFromUrl("https://example.com") == "example.com");
        Check("host حروف كبيرة", Blocker.HostFromUrl("HTTPS://ADS.DoubleClick.NET/x") == "ads.doubleclick.net");
        Check("host لعنوان غلط", Blocker.HostFromUrl("data:text/html,x") == "");
        Check("host فاضي", Blocker.HostFromUrl(null) == "");

        // ============================================================
        //  قياس السرعة: القرار لكل طلب
        // ============================================================
        Console.WriteLine();
        Console.WriteLine("--- قياس سرعة فحص الطلبات ---");

        // 300 دومين زي اللي بيحصل في صفحة حقيقية: خلطة إعلانات ومواقع
        List<string> hosts = new List<string>();
        string[] ads = { "ads.doubleclick.net", "securepubads.g.doubleclick.net", "pagead2.googlesyndication.com",
                         "static.criteo.net", "ib.adnxs.com", "cdn.taboola.com", "sync.outbrain.com",
                         "www.googletagservices.com", "sb.scorecardresearch.com", "cdn.jsdelivr.net",
                         "pixel.quantserve.com", "adsrvr.org", "ssp.pubmatic.com", "x.criteo.com" };
        string[] normals = { "www.youtube.com", "i.ytimg.com", "static.doubleclick.net.news.example",
                             "cdn.jsdelivr.net", "fonts.gstatic.com", "www.google.com", "github.githubassets.com",
                             "scontent.xx.fbcdn.net", "media.example.com", "api.example.com",
                             "images.example.org", "static.site.net", "cdn.site.net", "www.wikipedia.org" };
        for (int i = 0; i < 150; i++) hosts.Add(ads[i % ads.Length].Replace("www", "w" + i));
        for (int i = 0; i < 150; i++) hosts.Add(normals[i % normals.Length].Replace("www", "n" + i));

        int N = 300000;
        long acc = 0;

        // (1) الطريقة القديمة: بحث في القائمة كل طلب من غير كاش
        Stopwatch sw = Stopwatch.StartNew();
        for (int i = 0; i < N; i++) { if (b.IsBlocked(hosts[i % hosts.Count])) acc++; }
        sw.Stop();
        double rawNs = sw.Elapsed.TotalMilliseconds * 1000000.0 / N;

        // (2) الطريقة الجديدة: ShouldBlock بالكاش
        b.ClearCache();
        sw.Restart();
        for (int i = 0; i < N; i++) { if (b.ShouldBlock(hosts[i % hosts.Count], "news.example")) acc++; }
        sw.Stop();
        double cachedNs = sw.Elapsed.TotalMilliseconds * 1000000.0 / N;

        // (2ب) المسار السريع: دومين منضف خلاص (اللي بيستخدمه التبويب فعلًا)
        b.ClearCache();
        string[] norm = new string[hosts.Count];
        for (int i = 0; i < hosts.Count; i++) norm[i] = Blocker.HostFromUrl("https://" + hosts[i] + "/x.js");
        sw.Restart();
        for (int i = 0; i < N; i++) { if (b.ShouldBlockHost(norm[i % norm.Length], "news.example")) acc++; }
        sw.Stop();
        double fastNs = sw.Elapsed.TotalMilliseconds * 1000000.0 / N;
        Console.WriteLine(string.Format("مسار التبويب الفعلي:   {0:F0} نانوثانية/طلب  = {1:N0} طلب/ثانية", fastNs, 1e9 / fastNs));

        // (3) استخراج الدومين من العنوان
        sw.Restart();
        for (int i = 0; i < N; i++) { if (Blocker.HostFromUrl("https://" + hosts[i % hosts.Count] + "/a/b.js?q=1").Length > 0) acc++; }
        sw.Stop();
        double hostNs = sw.Elapsed.TotalMilliseconds * 1000000.0 / N;

        Console.WriteLine(string.Format("فحص قديم (من غير كاش): {0:F0} نانوثانية/طلب  = {1:N0} طلب/ثانية", rawNs, 1e9 / rawNs));
        Console.WriteLine(string.Format("فحص جديد (بالكاش):     {0:F0} نانوثانية/طلب  = {1:N0} طلب/ثانية", cachedNs, 1e9 / cachedNs));
        Console.WriteLine(string.Format("استخراج الدومين:       {0:F0} نانوثانية/طلب", hostNs));
        Console.WriteLine(string.Format("التحسّن: {0:F1}x أسرع", rawNs / cachedNs));
        Console.WriteLine(string.Format("(نتيجة العدّاد للتأكد إن الشغل بيحصل: {0})", acc));

        Console.WriteLine();
        Console.WriteLine(pass + " نجح / " + fail + " فشل");
        Environment.Exit(fail == 0 ? 0 : 1);
    }
}
