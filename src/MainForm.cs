using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

namespace Vortex
{
    // ============================================================
    //  نافذة VORTEX: التبويبات + شريط الأدوات + شريط الإشارات
    // ============================================================
    public class MainForm : Form
    {
        // ---------- الحالة ----------
        private readonly List<BrowserTab> _tabs = new List<BrowserTab>();
        private readonly List<string> _closed = new List<string>();
        private readonly bool _private;
        private int _active = -1;
        private bool _addrFocused;
        private bool _findVisible;
        private bool _fullscreen;
        private Rectangle _normalBounds;
        public string LastHost = "";

        // ---------- التكبير ----------
        private int _dpi = 96;
        private float Sc { get { return _dpi / 96f; } }
        private int S(int v) { return (int)Math.Round(v * Sc); }

        // ---------- عناصر الواجهة ----------
        private TabStrip _strip;
        private Panel _nav, _content, _status, _bmBar;
        private Panel _addrWrap;
        private TextBox _addr;
        private FlatButton _back, _fwd, _reload, _home, _star, _downloads, _menu;
        private Label _statusLeft, _statusRight;
        private Panel _findBar;
        private TextBox _findBox;
        private Label _findInfo;
        private FlowLayoutPanel _bmFlow;
        private Timer _ui, _tick;

        public Blocker Block { get { return App.Block; } }
        public int ActiveIndex { get { return _active; } }
        public BrowserTab Active
        {
            get { return (_active >= 0 && _active < _tabs.Count) ? _tabs[_active] : null; }
        }

        // ============================================================
        //  البناء
        // ============================================================
        public MainForm(bool isPrivate)
        {
            _private = isPrivate;
            Text = _private ? "VORTEX — نافذة خاصة" : "VORTEX";
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Size = new Size(1200, 780);
            MinimumSize = new Size(720, 460);
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            _dpi = DeviceDpi;
            KeyPreview = true;
            DoubleBuffered = true;
            try
            {
                string ico = Path.Combine(App.AssetsDir, "vortex.ico");
                if (File.Exists(ico)) Icon = new Icon(ico);
            }
            catch { }

            BuildUi();

            Log.Step("window state");
            try { ApplyStartupWindowState(); }
            catch (Exception ex) { Log.Error("ApplyStartupWindowState", ex); WindowState = FormWindowState.Maximized; }

            _ui = new Timer();
            _ui.Interval = 180;
            _ui.Tick += delegate { _ui.Stop(); RefreshChrome(); };

            _tick = new Timer();
            _tick.Interval = 60000;
            _tick.Tick += delegate { OnMinute(); };
            _tick.Start();
        }

        private void BuildUi()
        {
            Log.Step("BuildUi: start");
            Log.Step("BuildUi: content panel");
            // ---------- المحتوى ----------
            _content = new Panel();
            _content.Dock = DockStyle.Fill;
            _content.BackColor = Theme.Bg;

            // ---------- شريط الحالة ----------
            _status = new Panel();
            _status.Dock = DockStyle.Bottom;
            _status.Height = S(24);
            _status.BackColor = Theme.Bg;
            _status.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Border))
                    e.Graphics.DrawLine(p, 0, 0, _status.Width, 0);
            };

            _statusLeft = new Label();
            _statusLeft.AutoSize = false;
            _statusLeft.Dock = DockStyle.Fill;
            _statusLeft.TextAlign = ContentAlignment.MiddleLeft;
            _statusLeft.Padding = new Padding(S(14), 0, 0, 0);
            _statusLeft.ForeColor = Theme.TextDim2;
            _statusLeft.Font = Theme.FontSmall;
            _statusLeft.BackColor = Theme.Bg;

            _statusRight = new Label();
            _statusRight.AutoSize = false;
            _statusRight.Dock = DockStyle.Right;
            _statusRight.Width = S(220);
            _statusRight.TextAlign = ContentAlignment.MiddleRight;
            _statusRight.Padding = new Padding(0, 0, S(14), 0);
            _statusRight.ForeColor = Theme.TextDim2;
            _statusRight.Font = Theme.FontSmall;
            _statusRight.BackColor = Theme.Bg;

            _status.Controls.Add(_statusLeft);
            _status.Controls.Add(_statusRight);

            // ---------- بحث في الصفحة ----------
            _findBar = new Panel();
            _findBar.Dock = DockStyle.Bottom;
            _findBar.Height = S(40);
            _findBar.BackColor = Theme.Surface;
            _findBar.Visible = false;
            _findBar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Border))
                    e.Graphics.DrawLine(p, 0, 0, _findBar.Width, 0);
            };

            _findBox = new TextBox();
            _findBox.BorderStyle = BorderStyle.FixedSingle;
            _findBox.BackColor = Theme.Surface2;
            _findBox.ForeColor = Theme.Text;
            _findBox.Font = Theme.FontUi;
            _findBox.Width = S(240);
            _findBox.KeyDown += OnFindKeyDown;
            _findBox.TextChanged += delegate { DoFind(true); };
            _findBar.Controls.Add(_findBox);

            _findInfo = new Label();
            _findInfo.AutoSize = false;
            _findInfo.TextAlign = ContentAlignment.MiddleLeft;
            _findInfo.ForeColor = Theme.TextDim;
            _findInfo.Font = Theme.FontSmall;
            _findInfo.BackColor = Theme.Surface;
            _findBar.Controls.Add(_findInfo);

            FlatButton findPrev = new FlatButton("up");
            findPrev.Click += delegate { DoFind(false); };
            FlatButton findNext = new FlatButton("down");
            findNext.Click += delegate { DoFind(true); };
            FlatButton findClose = new FlatButton("close");
            findClose.Click += delegate { HideFind(); };
            _findBar.Controls.Add(findPrev);
            _findBar.Controls.Add(findNext);
            _findBar.Controls.Add(findClose);
            _findBar.Resize += delegate
            {
                int y = (S(40) - S(26)) / 2;
                int x = S(10);
                findClose.SetBounds(_findBar.Width - S(36), y, S(26), S(26));
                findNext.SetBounds(findClose.Left - S(28), y, S(26), S(26));
                findPrev.SetBounds(findNext.Left - S(28), y, S(26), S(26));
                _findInfo.SetBounds(S(258), y, Math.Max(S(60), findPrev.Left - S(268)), S(26));
                _findBox.SetBounds(x, y + S(2), S(240), S(24));
            };

            // ---------- شريط الإشارات ----------
            _bmBar = new Panel();
            _bmBar.Dock = DockStyle.Top;
            _bmBar.Height = S(32);
            _bmBar.BackColor = Theme.Bg;
            _bmBar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Border))
                    e.Graphics.DrawLine(p, 0, _bmBar.Height - 1, _bmBar.Width, _bmBar.Height - 1);
            };

            _bmFlow = new FlowLayoutPanel();
            _bmFlow.Dock = DockStyle.Fill;
            _bmFlow.FlowDirection = FlowDirection.LeftToRight;
            _bmFlow.WrapContents = false;
            _bmFlow.AutoScroll = false;
            _bmFlow.BackColor = Theme.Bg;
            _bmFlow.Padding = new Padding(S(8), S(4), S(8), S(4));
            _bmBar.Controls.Add(_bmFlow);

            // ---------- شريط الأدوات ----------
            _nav = new Panel();
            _nav.Dock = DockStyle.Top;
            _nav.Height = S(50);
            _nav.BackColor = Theme.Surface;
            _nav.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Border))
                    e.Graphics.DrawLine(p, 0, _nav.Height - 1, _nav.Width, _nav.Height - 1);
            };

            _back = new FlatButton("back");
            _back.Click += delegate { if (Active != null) Active.GoBack(); };
            _fwd = new FlatButton("fwd");
            _fwd.Click += delegate { if (Active != null) Active.GoForward(); };
            _reload = new FlatButton("reload");
            _reload.Click += delegate
            {
                if (Active == null) return;
                if (Active.IsLoading) Active.Stop(); else Active.Reload();
            };
            _home = new FlatButton("home");
            _home.Click += delegate { Go(App.NewTab); };
            _star = new FlatButton("star");
            _star.Click += delegate { ToggleBookmark(); };
            _downloads = new FlatButton("downloads");
            _downloads.Click += delegate { OpenTab(App.DownloadsPage, true); };
            _menu = new FlatButton("menu");
            _menu.Click += delegate { ShowMainMenu(); };

            _nav.Controls.Add(_back);
            _nav.Controls.Add(_fwd);
            _nav.Controls.Add(_reload);
            _nav.Controls.Add(_home);
            _nav.Controls.Add(_star);
            _nav.Controls.Add(_downloads);
            _nav.Controls.Add(_menu);

            // ---------- مربع العنوان ----------
            _addrWrap = new Panel();
            _addrWrap.BackColor = Theme.Surface;
            _addrWrap.Paint += OnPaintAddress;
            _addrWrap.MouseDown += delegate(object s2, MouseEventArgs me)
            {
                Rectangle clear = new Rectangle(_addrWrap.Width - S(28), 0, S(28), _addrWrap.Height);
                if (_addrFocused && _addr.TextLength > 0 && clear.Contains(me.Location))
                {
                    _addr.Text = "";
                    _addr.Focus();
                    return;
                }
                FocusAddress();
            };

            _addr = new TextBox();
            _addr.BorderStyle = BorderStyle.None;
            _addr.BackColor = Theme.Surface2;
            _addr.ForeColor = Theme.Text;
            _addr.Font = Theme.FontAddr;
            _addr.Parent = _addrWrap;
            _addr.Enter += delegate { _addrFocused = true; _addrWrap.Invalidate(); _addr.SelectAll(); };
            _addr.Leave += delegate { _addrFocused = false; _addrWrap.Invalidate(); RefreshChrome(); };
            _addr.KeyDown += OnAddrKeyDown;
            _addr.HandleCreated += delegate { SetCue(_addr, "ابحث أو اكتب عنوان"); };

            _nav.Controls.Add(_addrWrap);
            _nav.Resize += delegate { LayoutNav(); };

            // ---------- شريط التبويبات ----------
            _strip = new TabStrip(_tabs);
            _strip.Dock = DockStyle.Top;
            _strip.Height = S(42);
            _strip.NewTabClicked += delegate { OpenTab(App.NewTab, true); };
            _strip.SelectionChanged += delegate(object s, EventArgs e) { SelectTab((int)s); };
            _strip.CloseClicked += delegate(object s, EventArgs e) { CloseTab((int)s); };
            _strip.Reordered += delegate { RefreshChrome(); SaveSession(); };
            _strip.TabContextRequested = ShowTabMenu;

            Log.Step("BuildUi: adding controls");
            // الترتيب: اللي بيتضاف الأول بيتحسب آخره
            Controls.Add(_content);
            Controls.Add(_findBar);
            Controls.Add(_status);
            Controls.Add(_bmBar);
            Controls.Add(_nav);
            Controls.Add(_strip);
            Log.Step("BuildUi: done");
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try
            {
                Log.Step("OnShown");
                LayoutNav();
                LayoutAddr();
                RebuildBookmarksBar();
                StartAsync();
            }
            catch (Exception ex)
            {
                Log.Error("OnShown", ex);
                ShowStartupError(ex);
            }
        }

        // رسالة خطأ واضحة جوه النافذة بدل ما البرنامج يقفل في السكات
        public void ShowStartupError(Exception ex)
        {
            try
            {
                Label msg = new Label();
                msg.Dock = DockStyle.Fill;
                msg.TextAlign = ContentAlignment.MiddleCenter;
                msg.BackColor = Theme.Bg;
                msg.ForeColor = Theme.Danger;
                msg.Font = Theme.FontUi;
                msg.Text = "حصل خطأ:\n\n" + ex.GetType().Name + ": " + ex.Message +
                           "\n\nالتفاصيل في: " + Log.Path;
                _content.Controls.Add(msg);
                msg.BringToFront();
            }
            catch { }
        }

        private async void StartAsync()
        {
            Log.Step("StartAsync: engine");
            try
            {
                string engineDir = _private
                    ? Path.Combine(Path.GetTempPath(), "VORTEX-private-" + Guid.NewGuid().ToString("N"))
                    : Path.Combine(App.Root, "engine");

                CoreWebView2EnvironmentOptions opt = new CoreWebView2EnvironmentOptions();
                opt.AdditionalBrowserArguments =
                    "--enable-low-end-device-mode " +
                    "--renderer-process-limit=3 " +
                    "--disk-cache-size=52428800 " +
                    "--disable-background-networking " +
                    "--disable-domain-reliability " +
                    "--disable-sync --no-pings --no-first-run " +
                    "--disable-features=Translate,MediaRouter,OptimizationHints," +
                    "InterestFeedContentSuggestions,UserAgentClientHint";

                App.Env = await CoreWebView2Environment.CreateAsync(null, engineDir, opt);
                Log.Write("environment ok: " + engineDir);
            }
            catch (Exception ex)
            {
                Log.Error("CreateAsync", ex);
                MessageBox.Show(
                    "محرك WebView2 (محرك مايكروسوفت إيدج) مش موجود على الجهاز.\n" +
                    "نزّله من: https://developer.microsoft.com/microsoft-edge/webview2/\n\n" + ex.Message,
                    "VORTEX", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            Log.Step("StartAsync: first tab");
            try
            {
                RestoreOrOpenFirst();
                Log.Write("StartAsync: first tab ok");
            }
            catch (Exception ex)
            {
                Log.Error("RestoreOrOpenFirst", ex);
                ShowStartupError(ex);
            }
            StartUpdateCheck();
        }

        // التحديث الذاتي: بيشتغل في الخلفية ومش بيعطل حاجة
        private void StartUpdateCheck()
        {
            if (_private) return;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "--no-update") return;

            // فحص التحديث بعد 45 ثانية، مش في وش أول صفحة
            Timer later = new Timer();
            later.Interval = 45000;
            later.Tick += delegate
            {
                later.Stop();
                later.Dispose();
                Updater.CheckInBackground(delegate(string msg)
            {
                try
                {
                        BeginInvoke(new Action(delegate
                        {
                            SetStatus(msg);
                            Timer t = new Timer();
                            t.Interval = 1400;
                            t.Tick += delegate { t.Stop(); Close(); };
                            t.Start();
                        }));
                    }
                    catch { }
                });
            };
            later.Start();
        }

        private void RestoreOrOpenFirst()
        {
            List<string> session = null;
            if (!_private && SettingsStore.Current.RestoreSession)
            {
                try { session = Store.LoadSession(); }
                catch { }
            }
            if (session != null && session.Count > 0)
            {
                for (int i = 0; i < session.Count && i < 20; i++) OpenTab(session[i], i == session.Count - 1);
                if (_tabs.Count > 0) SelectTab(_tabs.Count - 1);
            }
            else
            {
                OpenTab(App.NewTab, true);
            }
        }

        // ============================================================
        //  الترتيب
        // ============================================================
        private void LayoutNav()
        {
            try { LayoutNavCore(); }
            catch (Exception ex) { Log.Error("LayoutNav", ex); }
        }

        private void LayoutNavCore()
        {
            if (_nav == null) return;
            int w = _nav.ClientSize.Width;
            int y = S(9);
            int bw = S(32), bh = S(32);
            _back.SetBounds(S(8), y, bw, bh);
            _fwd.SetBounds(S(42), y, bw, bh);
            _reload.SetBounds(S(76), y, bw, bh);
            _home.SetBounds(S(110), y, bw, bh);
            _menu.SetBounds(w - S(40), y, bw, bh);
            _downloads.SetBounds(w - S(78), y, bw, bh);
            _star.SetBounds(w - S(116), y, bw, bh);

            int left = S(148);
            int right = _star.Left - S(10);
            int width = right - left;
            if (width < S(160)) width = S(160);
            _addrWrap.SetBounds(left, S(9), width, S(32));
            LayoutAddr();
        }

        private void LayoutAddr()
        {
            try { LayoutAddrCore(); }
            catch (Exception ex) { Log.Error("LayoutAddr", ex); }
        }

        private void LayoutAddrCore()
        {
            if (_addr == null || _addrWrap == null) return;
            int h = _addr.PreferredHeight;
            int left = S(34);                                  // مكان أيقونة القفل
            int right = _addrWrap.Width - S(34);               // مكان زرار المسح
            _addr.SetBounds(left, (_addrWrap.Height - h) / 2, Math.Max(S(60), right - left), h);
        }

        private void OnPaintAddress(object sender, PaintEventArgs e)
        {
            try { OnPaintAddressCore(e); }
            catch (Exception ex) { Log.Error("OnPaintAddress", ex); }
        }

        private void OnPaintAddressCore(PaintEventArgs e)
        {
            if (_addrWrap == null) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, _addrWrap.Width - 1, _addrWrap.Height - 1);
            using (GraphicsPath p = Draw.Round(r, S(10)))
            {
                using (SolidBrush b = new SolidBrush(Theme.Surface2)) g.FillPath(b, p);
                using (Pen pen = new Pen(_addrFocused ? Theme.Accent : Theme.Border, _addrFocused ? 1.6f : 1f))
                    g.DrawPath(pen, p);
            }

            // أيقونة الأمان
            BrowserTab t = Active;
            bool secure = t != null && UrlUtil.IsSecure(t.Url);
            string glyph = secure ? "lock" : "globe";
            Color c = secure ? Theme.Accent2 : Theme.TextDim;
            Ico.Paint(g, glyph, new Rectangle(S(10), (S(32) - S(15)) / 2, S(15), S(15)), c, DeviceDpi);

            // زرار المسح
            if (_addrFocused && _addr != null && _addr.TextLength > 0)
            {
                Rectangle cr = new Rectangle(_addrWrap.Width - S(26), (S(32) - S(16)) / 2, S(16), S(16));
                Ico.Paint(g, "close", cr, Theme.TextDim, DeviceDpi);
            }
        }

        // ============================================================
        //  التبويبات
        // ============================================================
        public void OpenTab(string url, bool activate)
        {
            BrowserTab t = new BrowserTab(this, url);
            _tabs.Add(t);
            _content.Controls.Add(t.Host);
            if (activate) SelectTab(_tabs.Count - 1);
            else t.Host.Visible = false;
            ChromeDirty();
        }

        public void SelectTab(int index)
        {
            if (index < 0 || index >= _tabs.Count) return;
            try { SelectTabCore(index); }
            catch (Exception ex) { Log.Error("SelectTab", ex); ShowStartupError(ex); }
        }

        private void SelectTabCore(int index)
        {
            _active = index;
            for (int i = 0; i < _tabs.Count; i++) _tabs[i].Host.Visible = (i == index);

            BrowserTab t = _tabs[index];
            t.LastActive = DateTime.Now;
            t.FindResult = OnFindResult;
            if (t.IsSleeping) t.Wake();
            else t.Create();

            t.Host.BringToFront();
            _strip.ActiveIndex = index;
            _strip.Invalidate();
            if (!_addrFocused) UpdateAddress(t.Url);
            RefreshChrome();
            try { if (t.IsReady) t.View.Focus(); else _content.Focus(); }
            catch { }
        }

        public void CloseTab(int index)
        {
            if (index < 0 || index >= _tabs.Count) return;
            BrowserTab t = _tabs[index];
            if (t.Url != null && t.Url.Length > 0 && !t.Url.StartsWith("https://" + App.Host))
            {
                _closed.Add(t.Url);
                while (_closed.Count > 20) _closed.RemoveAt(0);
            }
            _tabs.RemoveAt(index);
            try { _content.Controls.Remove(t.Host); t.Dispose(); t.Host.Dispose(); }
            catch { }

            if (_tabs.Count == 0)
            {
                _active = -1;
                OpenTab(App.NewTab, true);
                return;
            }
            int next = index;
            if (next >= _tabs.Count) next = _tabs.Count - 1;
            _active = -1;
            SelectTab(next);
            SaveSession();
        }

        public void CloseOthers(int keep)
        {
            for (int i = _tabs.Count - 1; i >= 0; i--)
                if (i != keep) CloseTab(i);
            _active = -1;
            SelectTab(0);
        }

        public void CloseAfter(int from)
        {
            for (int i = _tabs.Count - 1; i > from; i--) CloseTab(i);
        }

        public void ReopenClosed()
        {
            if (_closed.Count == 0) return;
            string url = _closed[_closed.Count - 1];
            _closed.RemoveAt(_closed.Count - 1);
            OpenTab(url, true);
        }

        public void DuplicateTab(int index)
        {
            if (index < 0 || index >= _tabs.Count) return;
            OpenTab(_tabs[index].Url, true);
        }

        public void CycleTab(int dir)
        {
            if (_tabs.Count < 2) return;
            int n = _active + dir;
            if (n < 0) n = _tabs.Count - 1;
            if (n >= _tabs.Count) n = 0;
            SelectTab(n);
        }

        // ============================================================
        //  شريط العنوان
        // ============================================================
        private void UpdateAddress(string url)
        {
            try
            {
                if (_addr == null) return;
                _addr.Text = UrlUtil.Pretty(url);
            }
            catch (Exception ex) { Log.Error("UpdateAddress", ex); }
        }

        private void OnAddrKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Go(_addr.Text);
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                if (Active != null) UpdateAddress(Active.Url);
                _content.Focus();
            }
        }

        public void FocusAddress()
        {
            _addr.Focus();
            _addr.SelectAll();
        }

        // البحث دايمًا بجوجل، ومفيش اختيار في الإعدادات
        public const string GoogleSearch = "https://www.google.com/search?q=";

        public static string NormalizeInput(string input)
        {
            return UrlUtil.Normalize(input, GoogleSearch);
        }

        public void Go(string input)
        {
            string url = NormalizeInput(input);
            if (url == null) return;
            BrowserTab t = Active;
            if (t == null) { OpenTab(url, true); return; }
            t.Navigate(url);
            _content.Focus();
        }

        // ============================================================
        //  تحديث الواجهة
        // ============================================================
        public void ChromeDirty()
        {
            try
            {
                if (InvokeRequired) { BeginInvoke(new Action(ChromeDirty)); return; }
                _ui.Stop();
                _ui.Start();
            }
            catch { }
        }

        private void RefreshChrome()
        {
            try { RefreshChromeCore(); }
            catch (Exception ex) { Log.Error("RefreshChrome", ex); }
        }

        private void RefreshChromeCore()
        {
            if (_strip == null || _star == null || _downloads == null || _statusRight == null) return;
            BrowserTab t = Active;
            _strip.ActiveIndex = _active;
            _strip.Invalidate();

            if (t != null)
            {
                if (!_addrFocused) UpdateAddress(t.Url);
                string title = t.Title == null ? "VORTEX" : t.Title;
                Text = title + (_private ? " — نافذة خاصة" : " — VORTEX");
                _back.Enabled = t.CanGoBack;
                _fwd.Enabled = t.CanGoForward;
                _reload.Glyph = t.IsLoading ? "stop" : "reload";
                _star.Glyph = (t.Url != null && Store.IsBookmarked(t.Url)) ? "star-filled" : "star";
                _star.ForeColor = (t.Url != null && Store.IsBookmarked(t.Url)) ? Theme.Accent2 : Theme.Text;
            }
            else
            {
                Text = "VORTEX";
                _back.Enabled = false;
                _fwd.Enabled = false;
            }

            _downloads.ForeColor = HasActiveDownload() ? Theme.Accent2 : Theme.Text;
            _statusRight.Text = "VORTEX • " + App.Block.LoadedCount + " قاعدة حجب";
            _addrWrap.Invalidate();
        }

        private bool HasActiveDownload()
        {
            for (int i = 0; i < Store.Downloads.Count; i++)
                if (!Store.Downloads[i].Done && !Store.Downloads[i].Failed) return true;
            return false;
        }

        public void SetStatus(string text)
        {
            try
            {
                if (InvokeRequired) { BeginInvoke(new Action<string>(SetStatus), text); return; }
                _statusLeft.Text = text;
            }
            catch { }
        }

        public void OnBlocked(BrowserTab tab)
        {
            App.Block.SessionBlocks++;
            SettingsStore.Current.TotalBlocks++;
            SettingsStore.Dirty = true;
            ChromeDirty();
        }

        public void NoteHost(string url)
        {
            try
            {
                string h = UrlUtil.HostOf(url);
                if (h.Length > 0 && !h.EndsWith(App.Host)) LastHost = h;
            }
            catch { }
        }

        public void OnTabNavigated(BrowserTab tab)
        {
            if (tab == Active) RefreshChrome();
            SaveSession();
        }

        public void OnDownloadsChanged()
        {
            ChromeDirty();
        }

        public void RecordHistory(string url, string title)
        {
            if (_private) return;
            Store.AddHistory(url, title);
        }

        // ============================================================
        //  الإشارات
        // ============================================================
        public void ToggleBookmark()
        {
            BrowserTab t = Active;
            if (t == null || t.Url == null || t.Url.Length == 0) return;
            if (t.Url.StartsWith("https://" + App.Host)) return;
            Store.ToggleBookmark(t.Url, t.Title);
            RebuildBookmarksBar();
            RefreshChrome();
        }

        public void RebuildBookmarksBar()
        {
            try { RebuildBookmarksBarCore(); }
            catch (Exception ex) { Log.Error("RebuildBookmarksBar", ex); }
        }

        private void RebuildBookmarksBarCore()
        {
            if (_bmFlow == null || _bmBar == null) return;
            _bmFlow.Controls.Clear();
            bool show = SettingsStore.Current.ShowBookmarksBar && Store.Bookmarks.Count > 0;
            _bmBar.Visible = show;
            if (!show) return;

            for (int i = 0; i < Store.Bookmarks.Count; i++)
            {
                Bookmark bm = Store.Bookmarks[i];
                LinkChip chip = new LinkChip(bm.Title, bm.Url);
                chip.Clicked += delegate(string url) { OpenTab(url, true); };
                chip.RemoveRequested += delegate(string url)
                {
                    Store.RemoveBookmark(url);
                    RebuildBookmarksBar();
                    RefreshChrome();
                };
                _bmFlow.Controls.Add(chip);
            }
        }

        // ============================================================
        //  بحث في الصفحة
        // ============================================================
        public void ShowFind()
        {
            _findVisible = true;
            _findBar.Visible = true;
            _findBox.Focus();
            _findBox.SelectAll();
        }

        public void HideFind()
        {
            _findVisible = false;
            _findBar.Visible = false;
            if (Active != null) Active.FindStop();
            if (Active != null && Active.IsReady) Active.View.Focus();
        }

        private void OnFindKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { DoFind(!e.Shift); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Escape) { HideFind(); e.SuppressKeyPress = true; }
        }

        private void DoFind(bool forward)
        {
            if (Active == null) return;
            string text = _findBox.Text;
            if (text.Length == 0) { _findInfo.Text = ""; return; }
            Active.Find(text, forward);
        }

        private void OnFindResult(int active, int total)
        {
            try
            {
                if (total <= 0) _findInfo.Text = "مفيش نتائج";
                else _findInfo.Text = (active + 1) + " من " + total;
            }
            catch { }
        }

        // ============================================================
        //  التكبير وملء الشاشة
        // ============================================================
        public void ZoomBy(double delta)
        {
            if (Active == null) return;
            Active.Zoom = Math.Round(Active.Zoom + delta, 2);
            SetStatus("تكبير " + (int)Math.Round(Active.Zoom * 100) + "%");
        }

        public void ZoomReset()
        {
            if (Active == null) return;
            Active.Zoom = 1.0;
            SetStatus("تكبير 100%");
        }

        public void ToggleFullscreen()
        {
            if (!_fullscreen)
            {
                _normalBounds = Bounds;
                _fullscreen = true;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Normal;
                Bounds = Screen.FromControl(this).Bounds;
                _strip.Visible = false;
                _nav.Visible = false;
                _bmBar.Visible = false;
                _status.Visible = false;
            }
            else
            {
                _fullscreen = false;
                FormBorderStyle = FormBorderStyle.Sizable;
                Bounds = _normalBounds;
                _strip.Visible = true;
                _nav.Visible = true;
                _bmBar.Visible = SettingsStore.Current.ShowBookmarksBar && Store.Bookmarks.Count > 0;
                _status.Visible = true;
            }
        }

        // ============================================================
        //  القوايم
        // ============================================================
        private ToolStripMenuItem Mi(string text, EventHandler onClick, string shortcut)
        {
            ToolStripMenuItem it = new ToolStripMenuItem(text);
            if (onClick != null) it.Click += onClick;
            if (shortcut != null) it.ShortcutKeyDisplayString = shortcut;
            return it;
        }

        private ContextMenuStrip NewMenu()
        {
            ContextMenuStrip m = new ContextMenuStrip();
            m.Renderer = new VortexMenuRenderer();
            m.BackColor = Theme.Surface;
            m.ForeColor = Theme.Text;
            m.ShowImageMargin = false;
            m.Font = Theme.FontMenu;
            m.RightToLeft = RightToLeft.Yes;
            m.Padding = new Padding(0, S(4), 0, S(4));
            return m;
        }

        private void ShowMainMenu()
        {
            ContextMenuStrip m = NewMenu();

            m.Items.Add(Mi("تبويب جديد", delegate { OpenTab(App.NewTab, true); }, "Ctrl+T"));
            m.Items.Add(Mi("نافذة جديدة", delegate { NewWindow(false); }, "Ctrl+N"));
            m.Items.Add(Mi("نافذة خاصة", delegate { NewWindow(true); }, "Ctrl+Shift+N"));
            m.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem bm = Mi("الإشارات", delegate { OpenTab(App.BookmarksPage, true); }, "Ctrl+Shift+O");
            m.Items.Add(bm);
            m.Items.Add(Mi("السجل", delegate { OpenTab(App.HistoryPage, true); }, "Ctrl+H"));
            m.Items.Add(Mi("التحميلات", delegate { OpenTab(App.DownloadsPage, true); }, "Ctrl+J"));
            m.Items.Add(new ToolStripSeparator());

            m.Items.Add(Mi("بحث في الصفحة", delegate { ShowFind(); }, "Ctrl+F"));

            ToolStripMenuItem zoom = new ToolStripMenuItem("التكبير");
            zoom.DropDownItems.Add(Mi("تكبير", delegate { ZoomBy(0.1); }, "Ctrl++"));
            zoom.DropDownItems.Add(Mi("تصغير", delegate { ZoomBy(-0.1); }, "Ctrl+-"));
            zoom.DropDownItems.Add(Mi("الحجم الأصلي", delegate { ZoomReset(); }, "Ctrl+0"));
            m.Items.Add(zoom);

            m.Items.Add(Mi("طباعة", delegate { if (Active != null) Active.Print(); }, "Ctrl+P"));
            m.Items.Add(Mi("ملء الشاشة", delegate { ToggleFullscreen(); }, "F11"));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(Mi("الإعدادات", delegate { OpenTab(App.SettingsPage, true); }, null));
            m.Items.Add(Mi("التراخيص", delegate { OpenTab(App.LicensesPage, true); }, null));
            m.Items.Add(Mi("عن VORTEX", delegate { ShowAbout(); }, null));
            m.Items.Add(new ToolStripSeparator());

            m.Show(_menu, new Point(0, _menu.Height + S(2)));
        }

        private void ShowTabMenu(int index, Point screen)
        {
            ContextMenuStrip m = NewMenu();
            m.Items.Add(Mi("تبويب جديد", delegate { OpenTab(App.NewTab, true); }, null));
            m.Items.Add(Mi("نسخة من التبويب", delegate { DuplicateTab(index); }, null));
            m.Items.Add(Mi("إعادة تحميل", delegate { if (index < _tabs.Count) _tabs[index].Reload(); }, null));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(Mi("إغلاق", delegate { CloseTab(index); }, "Ctrl+W"));
            m.Items.Add(Mi("إغلاق التبويبات التانية", delegate { CloseOthers(index); }, null));
            m.Items.Add(Mi("إغلاق اللي بعده", delegate { CloseAfter(index); }, null));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(Mi("إعادة فتح آخر تبويب مقفول", delegate { ReopenClosed(); }, "Ctrl+Shift+T"));
            m.Show(screen);
        }

        private void ShowAbout()
        {
            MessageBox.Show(
                "VORTEX 1.0\n\n" +
                "متصفح خفيف، أزرق كهربائي على أسود.\n" +
                "مانع إعلانات وتتبع مدمج • تبويبات • إشارات • سجل • تحميلات\n\n" +
                "قواعد الحجب: " + App.Block.LoadedCount + "\n" +
                "إجمالي اللي اتمنع: " + SettingsStore.Current.TotalBlocks,
                "عن VORTEX", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void NewWindow(bool isPrivate)
        {
            try
            {
                string exe = Application.ExecutablePath;
                ProcessStartInfo psi = new ProcessStartInfo(exe);
                psi.UseShellExecute = true;
                if (isPrivate) psi.Arguments = "--private";
                Process.Start(psi);
            }
            catch { }
        }

        // ============================================================
        //  رسائل الصفحات الداخلية
        // ============================================================
        public void HandleBridge(BrowserTab tab, string json)
        {
            try { HandleBridgeCore(tab, json); }
            catch (Exception ex) { Log.Error("HandleBridge", ex); }
        }

        private void HandleBridgeCore(BrowserTab tab, string json)
        {
            if (tab == null || !tab.IsReady) return;
            CoreWebView2 core = tab.View.CoreWebView2;
            BridgeMsg m = Bridge.Parse(json);
            if (m.cmd == null) return;

            if (m.cmd == "get") core.PostWebMessageAsJson(Bridge.StateJson());
            else if (m.cmd == "set") { ApplySetting(m.key, m.value); core.PostWebMessageAsJson(Bridge.StateJson()); }
            else if (m.cmd == "go") { string u = NormalizeInput(m.url); if (u != null) tab.Navigate(u); }
            else if (m.cmd == "open") { string u = NormalizeInput(m.url); if (u != null) OpenTab(u, true); }
            else if (m.cmd == "allow") { ToggleAllow(m.host); core.PostWebMessageAsJson(Bridge.StateJson()); }
            else if (m.cmd == "allowCurrent") { ToggleAllow(LastHost); core.PostWebMessageAsJson(Bridge.StateJson()); }
            else if (m.cmd == "settings") OpenTab(App.SettingsPage, true);
            else if (m.cmd == "licenses") OpenTab(App.LicensesPage, true);
            else if (m.cmd == "history") OpenTab(App.HistoryPage, true);
            else if (m.cmd == "downloads") OpenTab(App.DownloadsPage, true);
            else if (m.cmd == "bookmarks") OpenTab(App.BookmarksPage, true);
            else if (m.cmd == "newtab") OpenTab(App.NewTab, true);
            else if (m.cmd == "reset") { SettingsStore.Current.TotalBlocks = 0; App.Block.SessionBlocks = 0; SettingsStore.Save(); core.PostWebMessageAsJson(Bridge.StateJson()); }
            else if (m.cmd == "defaults") OpenDefaultApps();
            else if (m.cmd == "resetAll") { ResetAllSettings(); tab.Reload(); }
            else if (m.cmd == "clear") { ClearData(tab); core.PostWebMessageAsJson(Bridge.StateJson()); }
            else if (m.cmd == "close") CloseTab(_active);
            else if (m.cmd == "bookmarksJson") core.PostWebMessageAsJson(Bridge.BookmarksJson());
            else if (m.cmd == "bookmarkDel") { Store.RemoveBookmark(m.url); RebuildBookmarksBar(); core.PostWebMessageAsJson(Bridge.BookmarksJson()); }
            else if (m.cmd == "historyJson") core.PostWebMessageAsJson(Bridge.HistoryJson());
            else if (m.cmd == "historyClear") { Store.ClearHistory(); core.PostWebMessageAsJson(Bridge.HistoryJson()); }
            else if (m.cmd == "downloadsJson") core.PostWebMessageAsJson(Bridge.DownloadsJson());
            else if (m.cmd == "downloadOpen") OpenPath(m.url, false);
            else if (m.cmd == "downloadFolder") OpenPath(m.url, true);
            else if (m.cmd == "downloadClear") { Store.Downloads.Clear(); Store.SaveDownloads(); core.PostWebMessageAsJson(Bridge.DownloadsJson()); }
        }

        private void OpenPath(string path, bool folder)
        {
            try
            {
                if (path == null || path.Length == 0) return;
                if (folder)
                {
                    string dir = Path.GetDirectoryName(path);
                    if (Directory.Exists(dir)) Process.Start("explorer.exe", "\"" + dir + "\"");
                }
                else if (File.Exists(path))
                {
                    Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                }
            }
            catch { }
        }

        // نافذة "التطبيقات الافتراضية" في ويندوز
        private void OpenDefaultApps()
        {
            try
            {
                Process.Start(new ProcessStartInfo("ms-settings:defaultapps") { UseShellExecute = true });
            }
            catch (Exception ex) { Log.Error("OpenDefaultApps", ex); }
        }

        // إعادة تعيين كل الإعدادات زي أول مرة (الإشارات والسجل مش بنلمسهم)
        private void ResetAllSettings()
        {
            try
            {
                SettingsStore.Current = new AppSettings();
                SettingsStore.Dirty = true;
                SettingsStore.Save();
                Theme.Apply(SettingsStore.Current.DarkMode);
                ApplyThemeToChrome();
                RebuildBookmarksBar();
                RefreshChrome();
                Log.Write("settings reset to defaults");
            }
            catch (Exception ex) { Log.Error("ResetAllSettings", ex); }
        }

        private void ApplySetting(string key, string value)
        {
            bool on = (value == "true" || value == "1");
            AppSettings s = SettingsStore.Current;
            if (key == "adblock") s.AdBlock = on;
            else if (key == "cosmetic") s.Cosmetic = on;
            else if (key == "popups") s.BlockPopups = on;
            else if (key == "sleep") s.SleepTabs = on;
            else if (key == "counter") s.ShowCounter = on;
            else if (key == "bookmarksbar") { s.ShowBookmarksBar = on; RebuildBookmarksBar(); }
            else if (key == "restore") s.RestoreSession = on;
            else if (key == "dark")
            {
                s.DarkMode = on;
                Theme.Apply(on);
                ApplyThemeToChrome();
            }
            else if (key == "wallpaper")
            {
                s.Wallpaper = value == null ? "" : value;
            }
            else if (key == "engine")
            {
                s.SearchEngine = value;
            }
            else if (key == "home")
            {
                if (value != null && value.Length > 0) s.HomePage = value;
            }
            SettingsStore.Save();
            RefreshChrome();
        }

        private void ApplyThemeToChrome()
        {
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            _nav.BackColor = Theme.Surface;
            _status.BackColor = Theme.Bg;
            _bmBar.BackColor = Theme.Bg;
            _findBar.BackColor = Theme.Surface;
            _addr.BackColor = Theme.Surface2;
            _addr.ForeColor = Theme.Text;
            _findBox.BackColor = Theme.Surface2;
            _findBox.ForeColor = Theme.Text;
            for (int i = 0; i < _tabs.Count; i++) _tabs[i].ApplyTheme();
            RebuildBookmarksBar();
            Invalidate(true);
            RefreshChrome();
        }

        private async void ClearData(BrowserTab tab)
        {
            try { await tab.View.CoreWebView2.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.AllProfile); }
            catch { }
        }

        public void ToggleAllow(string host)
        {
            host = Blocker.NormalizeHost(host);
            if (host.Length == 0) return;
            List<string> list = SettingsStore.Current.AllowedSites;
            string found = null;
            for (int i = 0; i < list.Count; i++)
            {
                string s = Blocker.NormalizeHost(list[i]);
                if (host == s || host.EndsWith("." + s)) { found = list[i]; break; }
            }
            if (found != null) list.Remove(found);
            else list.Add(host);
            SettingsStore.Save();
            App.Block.RebuildAllowed();
            RefreshChrome();
        }

        // ============================================================
        //  كل دقيقة: حفظ + تنويم التبويبات
        // ============================================================
        private void OnMinute()
        {
            try
            {
                SettingsStore.SaveIfDirty();
                if (!SettingsStore.Current.SleepTabs) return;
                if (_tabs.Count < 3) return;
                DateTime now = DateTime.Now;
                for (int i = 0; i < _tabs.Count; i++)
                {
                    if (i == _active) continue;
                    BrowserTab t = _tabs[i];
                    if (t.IsSleeping || !t.IsReady) continue;
                    if ((now - t.LastActive).TotalMinutes >= 10) t.Sleep();
                }
            }
            catch { }
        }

        // ============================================================
        //  الجلسة
        // ============================================================
        private DateTime _lastSessionSave = DateTime.MinValue;
        private bool _sessionDirty;

        // بنكتب الجلسة كل 5 ثواني بالكتير، مش مع كل صفحة
        public void SaveSession()
        {
            if (_private) return;
            if ((DateTime.Now - _lastSessionSave).TotalSeconds < 5) { _sessionDirty = true; return; }
            _lastSessionSave = DateTime.Now;
            _sessionDirty = false;
            try
            {
                List<string> urls = new List<string>();
                for (int i = 0; i < _tabs.Count; i++)
                {
                    string u = _tabs[i].Url;
                    if (u != null && u.Length > 0) urls.Add(u);
                }
                Store.SaveSession(urls);
            }
            catch { }
        }

        // ============================================================
        //  اختصارات الكيبورد
        // ============================================================
        public void HandleKeyFromPage(BrowserTab tab, BridgeMsg m)
        {
            string k = m.key == null ? "" : m.key.ToLowerInvariant();
            if (k == "t") OpenTab(App.NewTab, true);
            else if (k == "w") CloseTab(_active);
            else if (k == "l") FocusAddress();
            else if (k == "r") { if (tab != null) tab.Reload(); }
            else if (k == "d") ToggleBookmark();
            else if (k == "f") ShowFind();
            else if (k == "h") OpenTab(App.HistoryPage, true);
            else if (k == "j") OpenTab(App.DownloadsPage, true);
            else if (k == "p") { if (tab != null) tab.Print(); }
            else if (k == "zoomin") ZoomBy(0.1);
            else if (k == "zoomout") ZoomBy(-0.1);
            else if (k == "zoomreset") ZoomReset();
            else if (k == "f11") ToggleFullscreen();
            else if (k == "tab") CycleTab(m.shift ? -1 : 1);
            else if (k == "f12") { try { if (tab != null && tab.IsReady) tab.View.CoreWebView2.OpenDevToolsWindow(); } catch { } }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.T)) { OpenTab(App.NewTab, true); return true; }
            if (keyData == (Keys.Control | Keys.Shift | Keys.T)) { ReopenClosed(); return true; }
            if (keyData == (Keys.Control | Keys.W)) { CloseTab(_active); return true; }
            if (keyData == (Keys.Control | Keys.L)) { FocusAddress(); return true; }
            if (keyData == (Keys.Control | Keys.R) || keyData == Keys.F5) { if (Active != null) Active.Reload(); return true; }
            if (keyData == (Keys.Control | Keys.D)) { ToggleBookmark(); return true; }
            if (keyData == (Keys.Control | Keys.F)) { ShowFind(); return true; }
            if (keyData == (Keys.Control | Keys.H)) { OpenTab(App.HistoryPage, true); return true; }
            if (keyData == (Keys.Control | Keys.J)) { OpenTab(App.DownloadsPage, true); return true; }
            if (keyData == (Keys.Control | Keys.P)) { if (Active != null) Active.Print(); return true; }
            if (keyData == (Keys.Control | Keys.N)) { NewWindow(false); return true; }
            if (keyData == (Keys.Control | Keys.Shift | Keys.N)) { NewWindow(true); return true; }
            if (keyData == (Keys.Control | Keys.Tab)) { CycleTab(1); return true; }
            if (keyData == (Keys.Control | Keys.Shift | Keys.Tab)) { CycleTab(-1); return true; }
            if (keyData == (Keys.Control | Keys.Oemplus) || keyData == (Keys.Control | Keys.Add)) { ZoomBy(0.1); return true; }
            if (keyData == (Keys.Control | Keys.OemMinus) || keyData == (Keys.Control | Keys.Subtract)) { ZoomBy(-0.1); return true; }
            if (keyData == (Keys.Control | Keys.D0)) { ZoomReset(); return true; }
            if (keyData == (Keys.Alt | Keys.Left)) { if (Active != null) Active.GoBack(); return true; }
            if (keyData == (Keys.Alt | Keys.Right)) { if (Active != null) Active.GoForward(); return true; }
            if (keyData == Keys.F11) { ToggleFullscreen(); return true; }
            if (keyData == Keys.F12) { try { if (Active != null && Active.IsReady) Active.View.CoreWebView2.OpenDevToolsWindow(); } catch { } return true; }
            if (keyData == Keys.Escape)
            {
                if (_findVisible) { HideFind(); return true; }
                if (_fullscreen) { ToggleFullscreen(); return true; }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ============================================================
        //  التكبير / العنوان الغامق
        // ============================================================
        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            _dpi = e.DeviceDpiNew;
            ApplyScale();
        }

        private void ApplyScale()
        {
            try
            {
                _nav.Height = S(50);
                _strip.Height = S(42);
                _status.Height = S(24);
                _findBar.Height = S(40);
                _bmBar.Height = S(32);
                _statusRight.Width = S(220);
                _statusLeft.Padding = new Padding(S(14), 0, 0, 0);
                _statusRight.Padding = new Padding(0, 0, S(14), 0);
                LayoutNav();
                LayoutAddr();
                Invalidate(true);
            }
            catch { }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        private const int EM_SETCUEBANNER = 0x1501;

        private static void SetCue(TextBox box, string text)
        {
            try { SendMessage(box.Handle, EM_SETCUEBANNER, (IntPtr)1, text); }
            catch { }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _dpi = DeviceDpi;
            ApplyScale();
            try
            {
                int on = Theme.Dark ? 1 : 0;
                if (DwmSetWindowAttribute(Handle, 20, ref on, 4) != 0)
                    DwmSetWindowAttribute(Handle, 19, ref on, 4);
            }
            catch { }
        }

        // أول مرة تفتح مكبّرة زي أي متصفح، وبعد كده تفتكر آخر حالة
        private void ApplyStartupWindowState()
        {
            AppSettings s = SettingsStore.Current;
            if (s == null) { WindowState = FormWindowState.Maximized; return; }

            if (s.WinW > 400 && s.WinH > 300)
            {
                Rectangle r = new Rectangle(s.WinX, s.WinY, s.WinW, s.WinH);
                bool onScreen = false;
                try
                {
                    Screen[] screens = Screen.AllScreens;
                    for (int i = 0; i < screens.Length; i++)
                        if (screens[i].WorkingArea.IntersectsWith(r)) { onScreen = true; break; }
                }
                catch { }
                if (onScreen)
                {
                    StartPosition = FormStartPosition.Manual;
                    Bounds = r;
                }
            }

            if (!s.WinSaved) { WindowState = FormWindowState.Maximized; return; }
            WindowState = s.WinMax ? FormWindowState.Maximized : FormWindowState.Normal;
        }

        private void SaveWindowState()
        {
            try
            {
                AppSettings s = SettingsStore.Current;
                if (s == null) return;
                Rectangle b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                if (b.Width > 400 && b.Height > 300)
                {
                    s.WinX = b.X;
                    s.WinY = b.Y;
                    s.WinW = b.Width;
                    s.WinH = b.Height;
                }
                s.WinMax = WindowState == FormWindowState.Maximized;
                s.WinSaved = true;
                SettingsStore.Dirty = true;
            }
            catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try
            {
                _lastSessionSave = DateTime.MinValue;   // آخر حفظ لازم ينفّذ، مش يتهدّى
                SaveSession();
                Store.FlushHistory();
                SaveWindowState();
                SettingsStore.Save();
            }
            catch { }
            for (int i = 0; i < _tabs.Count; i++) { try { _tabs[i].Dispose(); } catch { } }
            base.OnFormClosing(e);
        }
    }

    // ============================================================
    //  شريحة إشارة في شريط الإشارات
    // ============================================================
    public class LinkChip : Control
    {
        public event Action<string> Clicked;
        public event Action<string> RemoveRequested;
        private readonly string _url;
        private bool _hover;

        public LinkChip(string title, string url)
        {
            // لازم الأول نسمح بالخلفية الشفافة قبل ما نستخدمها
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.SupportsTransparentBackColor, true);
            _url = url;
            Text = title;
            Font = Theme.FontSmall;
            ForeColor = Theme.TextDim;
            BackColor = Color.Transparent;
            AutoSize = false;
            Width = 150;
            Height = 24;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Clicked != null) Clicked(_url);
            base.OnMouseClick(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Middle && RemoveRequested != null) RemoveRequested(_url);
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            if (_hover)
            {
                using (GraphicsPath p = Draw.Round(new Rectangle(0, 0, Width - 1, Height - 1), 6))
                using (SolidBrush b = new SolidBrush(Theme.Surface2))
                    g.FillPath(b, p);
            }
            Ico.Paint(g, "star", new Rectangle(6, (Height - 12) / 2, 12, 12), Theme.TextDim, DeviceDpi);
            Rectangle tr = new Rectangle(22, 0, Width - 26, Height);
            TextRenderer.DrawText(g, Text, Font, tr, _hover ? Theme.Text : Theme.TextDim,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
