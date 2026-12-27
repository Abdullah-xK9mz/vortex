using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Net;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Vortex
{
    // ============================================================
    //  التبويب: محرك WebView2 + عنوانه + أيقونته + منع الإعلانات
    // ============================================================
    public class BrowserTab
    {
        public string Title = "تبويب جديد";
        public string Url = "";
        public string PendingUrl = "";
        public bool IsLoading;
        public bool IsSleeping;
        public int Blocks;
        public Image Favicon;
        public WebView2 View;
        public Panel Host;
        public Label Placeholder;
        public DateTime LastActive = DateTime.Now;

        private readonly MainForm _owner;
        private bool _creating;
        private string _pageHost = "";
        private string _faviconUri = "";

        private const string CosmeticCss =
            "ins.adsbygoogle,.adsbygoogle,.ad-banner,.ad-container,.ad-slot,.ad-wrapper," +
            ".ad-unit,.adunit,.advertisement,.advert,.adsbox,.adsbygoogle-noablate," +
            "#ad-slot,#ad-container,[id^=\"div-gpt-ad\"],[data-ad-slot],[data-ad-client]," +
            ".taboola,.outbrain,.OUTBRAIN,[id^=\"taboola\"],.mgid,.zergnet," +
            ".sponsored-ad,.ad-placeholder,.ad-placement,.promoted-post," +
            "iframe[src*=\"doubleclick.net\"],iframe[src*=\"googlesyndication\"]," +
            "iframe[src*=\"adservice.google\"],iframe[src*=\"amazon-adsystem\"]";

        private const string KeysScript =
            "(function(){try{if(window.top!==window)return;if(window.__vortexKeys)return;window.__vortexKeys=true;" +
            "document.addEventListener('keydown',function(ev){try{" +
            "if(ev.key==='F12'){window.chrome.webview.postMessage({cmd:'key',key:'f12'});return;}" +
            "if(ev.key==='F11'){ev.preventDefault();window.chrome.webview.postMessage({cmd:'key',key:'f11'});return;}" +
            "if(!ev.ctrlKey||ev.altKey||ev.metaKey)return;var k=(ev.key||'').toLowerCase();" +
            "if(ev.key==='+'||ev.key==='='){ev.preventDefault();window.chrome.webview.postMessage({cmd:'key',key:'zoomin'});return;}" +
            "if(ev.key==='-'||ev.key==='_'){ev.preventDefault();window.chrome.webview.postMessage({cmd:'key',key:'zoomout'});return;}" +
            "if(ev.key==='0'){ev.preventDefault();window.chrome.webview.postMessage({cmd:'key',key:'zoomreset'});return;}" +
            "if(k==='tab'){ev.preventDefault();window.chrome.webview.postMessage({cmd:'key',key:'tab',shift:ev.shiftKey});return;}" +
            "if(k==='t'||k==='w'||k==='l'||k==='r'||k==='d'||k==='f'||k==='h'||k==='j'||k==='p'){ev.preventDefault();" +
            "window.chrome.webview.postMessage({cmd:'key',key:k});}}catch(e){}},true);}catch(e){}})();";

        public BrowserTab(MainForm owner, string url)
        {
            _owner = owner;
            Url = url == null ? "" : url;
            PendingUrl = Url;

            Host = new Panel();
            Host.Dock = DockStyle.Fill;
            Host.BackColor = Theme.Bg;
            Host.Visible = false;

            Placeholder = new Label();
            Placeholder.Dock = DockStyle.Fill;
            Placeholder.TextAlign = ContentAlignment.MiddleCenter;
            Placeholder.ForeColor = Theme.TextDim;
            Placeholder.BackColor = Theme.Bg;
            Placeholder.Font = Theme.FontUi;
            Placeholder.Text = "";
            Host.Controls.Add(Placeholder);
        }

        public bool IsReady { get { return View != null && View.CoreWebView2 != null; } }

        // ============================================================
        //  إنشاء المحرك
        // ============================================================
        public void Create()
        {
            if (_creating || IsReady) return;
            _creating = true;
            IsSleeping = false;
            if (View == null)
            {
                try
                {
                    View = new WebView2();
                }
                catch (Exception ex)
                {
                    Log.Error("new WebView2", ex);
                    ShowPlaceholder("محرك WebView2 مش متاح على الجهاز.\n" +
                                    "نزّله من موقع مايكروسوفت (WebView2 Runtime) وبعدين افتح VORTEX تاني.\n\n" + ex.Message);
                    _creating = false;
                    return;
                }
                View.Dock = DockStyle.Fill;
                View.DefaultBackgroundColor = Theme.Bg;
                Host.Controls.Add(View);
                View.BringToFront();
            }
            Placeholder.Visible = false;
            InitAsync();
        }

        private async void InitAsync()
        {
            try
            {
                await View.EnsureCoreWebView2Async(App.Env);
                CoreWebView2 core = View.CoreWebView2;
                if (core == null) throw new Exception("المحرك مقدرش يقوم");

                core.Settings.AreDevToolsEnabled = true;
                core.Settings.IsStatusBarEnabled = false;
                core.Settings.AreDefaultContextMenusEnabled = false;   // قائمتنا احنا
                core.Settings.IsZoomControlEnabled = true;
                core.Settings.IsBuiltInErrorPageEnabled = true;
                core.Settings.AreBrowserAcceleratorKeysEnabled = true;
                try { core.Settings.IsSwipeNavigationEnabled = false; } catch { }
                try { core.Settings.UserAgent = App.UserAgent; } catch { }

                core.SetVirtualHostNameToFolderMapping(App.Host, App.AssetsDir, CoreWebView2HostResourceAccessKind.Allow);
                core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);

                core.WebResourceRequested += OnResourceRequested;
                core.NewWindowRequested += OnNewWindow;
                core.NavigationStarting += OnNavStarting;
                core.SourceChanged += OnSourceChanged;
                core.DocumentTitleChanged += OnTitleChanged;
                core.NavigationCompleted += OnNavCompleted;
                core.DownloadStarting += OnDownloadStarting;
                core.WebMessageReceived += OnWebMessage;
                core.ProcessFailed += OnProcessFailed;
                core.HistoryChanged += OnHistoryChanged;
                core.ContextMenuRequested += OnContextMenuRequested;
                core.FaviconChanged += delegate { LoadFaviconAsync(); };

                try { await core.AddScriptToExecuteOnDocumentCreatedAsync(KeysScript); }
                catch { }

                ApplyTheme();

                string go = PendingUrl;
                if (go == null || go.Length == 0) go = App.NewTab;
                Log.Write("tab navigate: " + go);
                core.Navigate(go);
            }
            catch (Exception ex)
            {
                Log.Error("InitAsync", ex);
                ShowPlaceholder("محرك WebView2 مش متاح على الجهاز.\n" +
                                "ثبّت WebView2 Runtime من مايكروسوفت وبعدين افتح VORTEX تاني.\n\n" + ex.Message);
            }
            finally
            {
                _creating = false;
                _owner.ChromeDirty();
            }
        }

        public void ApplyTheme()
        {
            try
            {
                if (!IsReady) return;
                View.CoreWebView2.Profile.PreferredColorScheme = SettingsStore.Current.DarkMode
                    ? CoreWebView2PreferredColorScheme.Dark
                    : CoreWebView2PreferredColorScheme.Light;
                View.DefaultBackgroundColor = Theme.Bg;
            }
            catch { }
        }

        // ============================================================
        //  التنقل
        // ============================================================
        public void Navigate(string url)
        {
            if (url == null || url.Length == 0) return;
            Url = url;
            if (!IsReady)
            {
                PendingUrl = url;
                Create();
                _owner.ChromeDirty();
                return;
            }
            try { View.CoreWebView2.Navigate(url); }
            catch { }
        }

        public void GoBack() { try { if (IsReady && View.CoreWebView2.CanGoBack) View.CoreWebView2.GoBack(); } catch { } }
        public void GoForward() { try { if (IsReady && View.CoreWebView2.CanGoForward) View.CoreWebView2.GoForward(); } catch { } }
        public void Reload() { try { if (IsReady) View.CoreWebView2.Reload(); } catch { } }
        public void Stop() { try { if (IsReady) View.CoreWebView2.Stop(); } catch { } }
        public bool CanGoBack { get { try { return IsReady && View.CoreWebView2.CanGoBack; } catch { return false; } } }
        public bool CanGoForward { get { try { return IsReady && View.CoreWebView2.CanGoForward; } catch { return false; } } }

        public double Zoom
        {
            get { try { return View == null ? 1.0 : View.ZoomFactor; } catch { return 1.0; } }
            set { try { if (View != null) View.ZoomFactor = Math.Max(0.25, Math.Min(5.0, value)); } catch { } }
        }

        public Action<int, int> FindResult;   // (رقم النتيجة، عدد النتائج)

        // بحث في الصفحة بمحرك البحث بتاع WebView2 نفسه
        private string _findTerm = "";
        public async void Find(string text, bool forward)
        {
            try
            {
                if (!IsReady || text == null) return;
                CoreWebView2 core = View.CoreWebView2;
                if (text.Length == 0) { core.Find.Stop(); return; }

                if (text != _findTerm)
                {
                    _findTerm = text;
                    CoreWebView2FindOptions opt = core.Environment.CreateFindOptions();
                    opt.FindTerm = text;
                    opt.IsCaseSensitive = false;
                    opt.ShouldHighlightAllMatches = true;
                    opt.SuppressDefaultFindDialog = true;
                    await core.Find.StartAsync(opt);
                    ReportFind();
                    return;
                }
                if (forward) core.Find.FindNext(); else core.Find.FindPrevious();
                ReportFind();
            }
            catch { }
        }

        public void FindStop()
        {
            try { if (IsReady) View.CoreWebView2.Find.Stop(); } catch { }
            _findTerm = "";
        }

        private void ReportFind()
        {
            try
            {
                if (FindResult != null && IsReady)
                    FindResult(View.CoreWebView2.Find.ActiveMatchIndex, View.CoreWebView2.Find.MatchCount);
            }
            catch { }
        }

        public void Print()
        {
            try { if (IsReady) View.CoreWebView2.ShowPrintUI(CoreWebView2PrintDialogKind.Browser); }
            catch { }
        }

        // ============================================================
        //  النوم والصحوة (توفير رام من غير ما نفقد الصفحة)
        // ============================================================
        public async void Sleep()
        {
            if (IsSleeping || !IsReady) return;
            try
            {
                bool ok = await View.CoreWebView2.TrySuspendAsync();
                if (ok)
                {
                    IsSleeping = true;
                    return;
                }
            }
            catch { }
            IsSleeping = false;
        }

        public void Wake()
        {
            if (!IsSleeping) return;
            IsSleeping = false;
            try { View.CoreWebView2.Resume(); } catch { }
        }

        public void ShowPlaceholder(string text)
        {
            Placeholder.Text = text;
            Placeholder.Visible = true;
            Placeholder.BringToFront();
        }

        // ============================================================
        //  منع الإعلانات
        // ============================================================
        private void OnResourceRequested(object sender, CoreWebView2WebResourceRequestedEventArgs e)
        {
            try
            {
                if (!SettingsStore.Current.AdBlock) return;
                if (e.ResourceContext == CoreWebView2WebResourceContext.Document) return;

                string host = Blocker.HostFromUrl(e.Request.Uri);
                if (host.Length == 0) return;
                if (host.EndsWith(App.Host)) return;

                if (_owner.Block.ShouldBlockHost(host, _pageHost))
                {
                    e.Response = View.CoreWebView2.Environment.CreateWebResourceResponse(
                        null, 403, "Blocked by VORTEX", "text/plain");
                    Blocks++;
                    _owner.OnBlocked(this);
                }
            }
            catch { }
        }

        private void OnNewWindow(object sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            try
            {
                e.Handled = true;
                if (SettingsStore.Current.BlockPopups && !e.IsUserInitiated)
                {
                    _owner.Block.PopupsBlocked++;
                    _owner.OnBlocked(this);
                    return;
                }
                _owner.OpenTab(e.Uri, true);
            }
            catch { }
        }

        // ============================================================
        //  أحداث الصفحة
        // ============================================================
        private void OnNavStarting(object sender, CoreWebView2NavigationStartingEventArgs e)
        {
            IsLoading = true;
            Url = e.Uri;
            _pageHost = Blocker.HostFromUrl(e.Uri);
            _owner.ChromeDirty();
        }

        private void OnSourceChanged(object sender, CoreWebView2SourceChangedEventArgs e)
        {
            try { Url = View.CoreWebView2.Source; } catch { }
            _pageHost = Blocker.HostFromUrl(Url);
            _owner.ChromeDirty();
        }

        private void OnTitleChanged(object sender, object e)
        {
            try
            {
                string t = View.CoreWebView2.DocumentTitle;
                if (t != null && t.Trim().Length > 0) Title = t.Trim();
            }
            catch { }
            _owner.ChromeDirty();
        }

        private void OnHistoryChanged(object sender, object e)
        {
            _owner.ChromeDirty();
        }

        private async void OnNavCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            IsLoading = false;
            try { Url = View.CoreWebView2.Source; } catch { }
            _pageHost = Blocker.HostFromUrl(Url);
            _owner.NoteHost(Url);
            if (e.IsSuccess) Store.AddHistory(Url, Title);
            _owner.ChromeDirty();
            _owner.OnTabNavigated(this);

            // أيقونة الموقع
            LoadFaviconAsync();

            // إخفاء أماكن الإعلانات
            try
            {
                if (SettingsStore.Current.AdBlock && SettingsStore.Current.Cosmetic)
                {
                    string host = Blocker.HostFromUrl(Url);
                    if (!_owner.Block.IsAllowed(host))
                    {
                        string css = CosmeticCss.Replace("'", "\\'");
                        string js = "(function(){try{if(document.getElementById('vortex-hide'))return;" +
                                    "var s=document.createElement('style');s.id='vortex-hide';" +
                                    "s.textContent='" + css + "{display:none !important}';" +
                                    "(document.head||document.documentElement).appendChild(s);}catch(e){}})();";
                        await View.CoreWebView2.ExecuteScriptAsync(js);
                    }
                }
            }
            catch { }
        }

        // أيقونة الموقع من المحرك نفسه (من غير طلب شبكة زيادة)
        private async void LoadFaviconAsync()
        {
            try
            {
                if (!IsReady) return;
                string uri = View.CoreWebView2.FaviconUri;
                if (uri == null || uri.Length == 0 || uri == _faviconUri) return;
                _faviconUri = uri;

                System.IO.Stream st = await View.CoreWebView2.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png);
                if (st == null) return;
                Image img = Image.FromStream(st);
                int size = 16 * DeviceDpiFactor();
                Bitmap small = new Bitmap(size, size);
                using (Graphics g = Graphics.FromImage(small))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(img, 0, 0, size, size);
                }
                Favicon = small;
                _owner.ChromeDirty();
            }
            catch { }
        }

        private int DeviceDpiFactor()
        {
            try { return Math.Max(1, (int)Math.Round(Host.DeviceDpi / 96.0)); }
            catch { return 1; }
        }

        private void OnDownloadStarting(object sender, CoreWebView2DownloadStartingEventArgs e)
        {
            try
            {
                CoreWebView2DownloadOperation op = e.DownloadOperation;
                string path = e.ResultFilePath;
                DownloadItem item = new DownloadItem();
                item.FileName = System.IO.Path.GetFileName(path);
                item.Path = path;
                item.Url = op.Uri;
                item.Time = Store.Now();
                item.Bytes = op.TotalBytesToReceive.HasValue ? (long)op.TotalBytesToReceive.Value : 0L;
                Store.Downloads.Insert(0, item);
                Store.SaveDownloads();
                _owner.SetStatus("بنزّل: " + item.FileName);

                op.StateChanged += delegate
                {
                    try
                    {
                        item.Bytes = (long)op.BytesReceived;
                        item.Done = op.State == CoreWebView2DownloadState.Completed;
                        item.Failed = op.State == CoreWebView2DownloadState.Interrupted;
                        Store.SaveDownloads();
                        _owner.OnDownloadsChanged();
                    }
                    catch { }
                };
                _owner.OnDownloadsChanged();
            }
            catch { }
        }

        private void OnProcessFailed(object sender, CoreWebView2ProcessFailedEventArgs e)
        {
            ShowPlaceholder("الصفحة وقعت (" + e.ProcessFailedKind + ")\nاضغط إعادة التحميل");
        }

        // ============================================================
        //  قائمة كليك يمين جوه الصفحة
        // ============================================================
        private void OnContextMenuRequested(object sender, CoreWebView2ContextMenuRequestedEventArgs e)
        {
            try
            {
                e.Handled = true;
                string link = "";
                string selected = "";
                try
                {
                    if (e.ContextMenuTarget != null)
                    {
                        if (e.ContextMenuTarget.HasLinkUri && e.ContextMenuTarget.LinkUri != null)
                            link = e.ContextMenuTarget.LinkUri;
                        if (e.ContextMenuTarget.HasSelection && e.ContextMenuTarget.SelectionText != null)
                            selected = e.ContextMenuTarget.SelectionText;
                    }
                }
                catch { }

                ContextMenuStrip m = new ContextMenuStrip();
                m.Renderer = new VortexMenuRenderer();
                m.BackColor = Theme.Surface;
                m.ForeColor = Theme.Text;
                m.ShowImageMargin = false;
                m.Font = Theme.FontMenu;
                m.RightToLeft = RightToLeft.Yes;

                if (link.Length > 0)
                {
                    ToolStripMenuItem open = new ToolStripMenuItem("فتح اللينك في تبويب جديد");
                    open.Click += delegate { _owner.OpenTab(link, true); };
                    m.Items.Add(open);

                    ToolStripMenuItem copyLink = new ToolStripMenuItem("نسخ عنوان اللينك");
                    copyLink.Click += delegate { TryCopy(link); };
                    m.Items.Add(copyLink);
                    m.Items.Add(new ToolStripSeparator());
                }

                ToolStripMenuItem back = new ToolStripMenuItem("رجوع");
                back.Enabled = CanGoBack;
                back.Click += delegate { GoBack(); };
                m.Items.Add(back);

                ToolStripMenuItem fwd = new ToolStripMenuItem("تقدّم");
                fwd.Enabled = CanGoForward;
                fwd.Click += delegate { GoForward(); };
                m.Items.Add(fwd);

                ToolStripMenuItem reload = new ToolStripMenuItem("إعادة تحميل");
                reload.Click += delegate { Reload(); };
                m.Items.Add(reload);

                m.Items.Add(new ToolStripSeparator());

                ToolStripMenuItem copy = new ToolStripMenuItem("نسخ");
                copy.Enabled = selected.Length > 0;
                copy.Click += delegate { RunJs("document.execCommand('copy')"); };
                m.Items.Add(copy);

                ToolStripMenuItem paste = new ToolStripMenuItem("لصق");
                paste.Click += delegate
                {
                    try
                    {
                        if (Clipboard.ContainsText())
                            RunJs("document.execCommand('insertText',false," + Js(Clipboard.GetText()) + ")");
                    }
                    catch { }
                };
                m.Items.Add(paste);

                ToolStripMenuItem all = new ToolStripMenuItem("تحديد الكل");
                all.Click += delegate { RunJs("document.execCommand('selectAll')"); };
                m.Items.Add(all);

                if (selected.Length > 0 && selected.Length < 120)
                {
                    m.Items.Add(new ToolStripSeparator());
                    ToolStripMenuItem search = new ToolStripMenuItem("ابحث عن \"" + Shorten(selected, 30) + "\"");
                    search.Click += delegate { _owner.OpenTab(SettingsStore.Current.SearchUrl + Uri.EscapeDataString(selected), true); };
                    m.Items.Add(search);
                }

                m.Items.Add(new ToolStripSeparator());
                ToolStripMenuItem dev = new ToolStripMenuItem("أدوات المطور");
                dev.Click += delegate { try { View.CoreWebView2.OpenDevToolsWindow(); } catch { } };
                m.Items.Add(dev);

                Point p = Cursor.Position;
                m.Show(p);
            }
            catch { }
        }

        private static string Shorten(string s, int n)
        {
            if (s == null) return "";
            s = s.Replace("\r", " ").Replace("\n", " ");
            return s.Length <= n ? s : s.Substring(0, n) + "…";
        }

        private void TryCopy(string text)
        {
            try { Clipboard.SetText(text); } catch { }
        }

        private void RunJs(string js)
        {
            try { if (IsReady) View.CoreWebView2.ExecuteScriptAsync(js); } catch { }
        }

        // تهريب نص لسكربت جافاسكريبت
        public static string Js(string s)
        {
            if (s == null) return "''";
            System.Text.StringBuilder sb = new System.Text.StringBuilder("'");
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\') sb.Append("\\\\");
                else if (c == '\'') sb.Append("\\'");
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') { }
                else if (c < ' ') { }
                else sb.Append(c);
            }
            sb.Append("'");
            return sb.ToString();
        }

        // ============================================================
        //  رسائل من الصفحات
        // ============================================================
        private void OnWebMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                string src = e.Source == null ? "" : e.Source;
                if (src.StartsWith("https://" + App.Host + "/"))
                {
                    _owner.HandleBridge(this, e.WebMessageAsJson);
                    return;
                }
                BridgeMsg m = Bridge.Parse(e.WebMessageAsJson);
                if (m.cmd == "key") _owner.HandleKeyFromPage(this, m);
            }
            catch { }
        }

        public void Dispose()
        {
            try { if (View != null) View.Dispose(); } catch { }
            View = null;
        }
    }
}
