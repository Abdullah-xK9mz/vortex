using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Vortex
{
    // ============================================================
    //  شريط التبويبات: أيقونة الموقع + الاسم + قفل
    //  سحب وإفلات لإعادة الترتيب، وقائمة كليك يمين، وزرار للزيادة
    // ============================================================
    public class TabStrip : Control
    {
        private readonly List<BrowserTab> _tabs;
        public int ActiveIndex = -1;

        public event EventHandler NewTabClicked;
        public event EventHandler SelectionChanged;      // اللي بيتبعت هو رقم التبويب
        public event EventHandler CloseClicked;          // اللي بيتبعت هو رقم التبويب
        public Action<int, Point> TabContextRequested;   // (رقم التبويب، مكان الماوس)
        public event EventHandler Reordered;

        private readonly List<Rectangle> _tabRects = new List<Rectangle>();
        private readonly List<Rectangle> _closeRects = new List<Rectangle>();
        private readonly List<int> _visible = new List<int>();
        private Rectangle _plusRect;
        private Rectangle _overflowRect;
        private int _hoverTab = -1;
        private int _hoverClose = -1;
        private bool _hoverPlus;
        private bool _hoverOverflow;

        private int _dragFrom = -1;
        private int _dragTo = -1;
        private bool _dragging;
        private Point _dragStart;
        private int _mouseDownIndex = -1;

        private bool _hasOverflow;
        private readonly ToolTip _tip = new ToolTip();

        public TabStrip(List<BrowserTab> tabs)
        {
            _tabs = tabs;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Height = 42;
            _tip.InitialDelay = 700;
        }

        private int S(int v) { return (int)Math.Round(v * DeviceDpi / 96.0); }

        // ============================================================
        //  الحساب: كل تبويب بياخد كام، ومين اللي بيتشال للزيادة
        // ============================================================
        private void Measure()
        {
            _tabRects.Clear();
            _closeRects.Clear();
            _visible.Clear();

            int n = _tabs.Count;
            int pad = S(6);
            int plusW = S(30);
            int overflowW = S(26);
            int avail = Width - pad * 2 - plusW;
            int minW = S(96);
            int maxW = S(220);

            _hasOverflow = false;
            int count = n;
            int w = minW;

            if (n > 0)
            {
                w = (avail - overflowW) / n;
                if (w > maxW) w = maxW;
                if (w < minW)
                {
                    w = minW;
                    _hasOverflow = true;
                    count = avail - overflowW;
                    count = Math.Max(1, count / minW);
                    if (count >= n) { _hasOverflow = false; count = n; }
                }
            }

            // لو التبويب النشط برّه اللي بيظهر، بنبدّل آخر واحد بيه
            for (int i = 0; i < count && i < n; i++) _visible.Add(i);
            if (_hasOverflow && ActiveIndex >= 0 && ActiveIndex < n && !_visible.Contains(ActiveIndex))
            {
                if (_visible.Count > 0) _visible[_visible.Count - 1] = ActiveIndex;
            }

            int x = pad;
            for (int i = 0; i < _visible.Count; i++)
            {
                Rectangle r = new Rectangle(x, S(6), w - S(3), Height - S(10));
                _tabRects.Add(r);
                _closeRects.Add(new Rectangle(r.Right - S(22), r.Y + (r.Height - S(16)) / 2, S(16), S(16)));
                x += w - S(3);
            }
            _plusRect = new Rectangle(x + S(2), S(7), S(26), Height - S(14));
            _overflowRect = _hasOverflow ? new Rectangle(Width - pad - overflowW + S(2), S(7), overflowW - S(4), Height - S(14)) : Rectangle.Empty;
        }

        // ============================================================
        //  الرسم
        // ============================================================
        private static bool _paintLogged;

        protected override void OnPaint(PaintEventArgs e)
        {
            try { PaintCore(e); }
            catch (Exception ex)
            {
                if (!_paintLogged) { _paintLogged = true; Log.Error("TabStrip.OnPaint", ex); }
            }
        }

        private void PaintCore(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);
            Measure();

            for (int slot = 0; slot < _tabRects.Count; slot++)
            {
                int index = _visible[slot];
                if (index < 0 || index >= _tabs.Count) continue;
                Rectangle r = _tabRects[slot];
                bool active = (index == ActiveIndex);
                bool hover = (index == _hoverTab) || (_dragging && index == _dragTo);

                Color fill = active ? Theme.Surface2 : (hover ? Theme.Surface : Theme.Bg);
                using (GraphicsPath p = Draw.TopRound(r, S(10)))
                using (SolidBrush b = new SolidBrush(fill))
                    g.FillPath(b, p);

                if (active)
                {
                    using (Pen pen = new Pen(Theme.Accent, Math.Max(1.6f, 2f * DeviceDpi / 96f)))
                        g.DrawLine(pen, r.X + S(12), r.Y + 1, r.Right - S(12), r.Y + 1);
                }

                // أيقونة الموقع
                int icon = S(15);
                Rectangle iconBox = new Rectangle(r.X + S(9), r.Y + (r.Height - icon) / 2, icon, icon);
                BrowserTab tab = _tabs[index];
                if (tab.Favicon != null)
                {
                    try { g.DrawImage(tab.Favicon, iconBox); }
                    catch { Monogram(g, tab, iconBox); }
                }
                else
                {
                    Monogram(g, tab, iconBox);
                }

                // الاسم
                int closeW = (active || index == _hoverTab) ? S(26) : S(6);
                Rectangle textRect = new Rectangle(iconBox.Right + S(7), r.Y, r.Width - iconBox.Width - closeW - S(16), r.Height);
                Color fg = active ? Theme.Text : Theme.TextDim;
                TextRenderer.DrawText(g, tab.Title, active ? Theme.FontTabActive : Theme.FontTab, textRect, fg,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

                // قفل التبويب
                if (active || index == _hoverTab)
                {
                    Rectangle cr = _closeRects[slot];
                    if (index == _hoverClose)
                    {
                        using (SolidBrush b = new SolidBrush(Theme.Surface3))
                        using (GraphicsPath p = Draw.Round(cr, S(5)))
                            g.FillPath(b, p);
                    }
                    Ico.Paint(g, "close", cr, index == _hoverClose ? Theme.Text : Theme.TextDim, DeviceDpi);
                }
            }

            // زرار تبويب جديد
            if (_hoverPlus)
            {
                using (SolidBrush b = new SolidBrush(Theme.Surface2))
                using (GraphicsPath p = Draw.Round(_plusRect, S(7)))
                    g.FillPath(b, p);
            }
            Ico.Paint(g, "plus", _plusRect, Theme.TextDim, DeviceDpi);

            // زرار التبويبات الزيادة
            if (_hasOverflow)
            {
                if (_hoverOverflow)
                {
                    using (SolidBrush b = new SolidBrush(Theme.Surface2))
                    using (GraphicsPath p = Draw.Round(_overflowRect, S(7)))
                        g.FillPath(b, p);
                }
                Ico.Paint(g, "chevron", _overflowRect, Theme.TextDim, DeviceDpi);
            }

            // خط فاصل
            using (Pen pen = new Pen(Theme.Border))
                g.DrawLine(pen, 0, Height - 1, Width, Height - 1);

            // التبويب اللي بيتم سحبه
            if (_dragging && _dragTo >= 0 && _dragTo < _tabRects.Count)
            {
                Rectangle marker = new Rectangle(_tabRects[_dragTo].X, S(6), S(2), Height - S(12));
                using (SolidBrush b = new SolidBrush(Theme.Accent))
                    g.FillRectangle(b, marker);
            }
        }

        // حرف أول الموقع في مربع ملوّن (لما مايكونش فيه أيقونة)
        private void Monogram(Graphics g, BrowserTab tab, Rectangle box)
        {
            string host = UrlUtil.HostOf(tab.Url);
            string letter = "?";
            if (!string.IsNullOrEmpty(host))
                letter = host.Substring(0, 1).ToUpperInvariant();
            int hash = 0;
            for (int i = 0; i < host.Length; i++) hash = (hash * 31 + host[i]) & 0x7fffffff;
            Color[] palette = new Color[] {
                Color.FromArgb(0,122,255), Color.FromArgb(0,170,190), Color.FromArgb(120,90,220),
                Color.FromArgb(230,110,60), Color.FromArgb(20,160,120), Color.FromArgb(200,70,120) };
            Color c = palette[hash % palette.Length];

            using (GraphicsPath p = Draw.Round(box, S(4)))
            using (SolidBrush b = new SolidBrush(c))
                g.FillPath(b, p);
            using (Font f = new Font("Segoe UI", Math.Max(6.5f, 8f * DeviceDpi / 96f), FontStyle.Bold, GraphicsUnit.Point))
            using (SolidBrush tb = new SolidBrush(Color.White))
            {
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(letter, f, tb, box, sf);
                sf.Dispose();
            }
        }

        // ============================================================
        //  الماوس
        // ============================================================
        private int HitTab(Point p)
        {
            for (int slot = 0; slot < _tabRects.Count; slot++)
                if (_tabRects[slot].Contains(p)) return slot;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int slot = HitTab(e.Location);
            int close = -1;
            if (slot >= 0 && _closeRects[slot].Contains(e.Location) && (_visible[slot] == ActiveIndex || _visible[slot] == _hoverTab))
                close = slot;

            int hoverIndex = slot >= 0 ? _visible[slot] : -1;
            bool plus = _plusRect.Contains(e.Location);
            bool over = _hasOverflow && _overflowRect.Contains(e.Location);

            if (hoverIndex != _hoverTab || close != _hoverClose || plus != _hoverPlus || over != _hoverOverflow)
            {
                _hoverTab = hoverIndex;
                _hoverClose = close;
                _hoverPlus = plus;
                _hoverOverflow = over;
                Cursor = (close >= 0 || plus || over) ? Cursors.Hand : Cursors.Default;
                if (hoverIndex >= 0) _tip.SetToolTip(this, _tabs[hoverIndex].Title);
                else _tip.SetToolTip(this, "");
                Invalidate();
            }

            // السحب
            if (_mouseDownIndex >= 0 && (e.Button & MouseButtons.Left) == MouseButtons.Left)
            {
                if (!_dragging && Math.Abs(e.X - _dragStart.X) > S(6)) _dragging = true;
                if (_dragging)
                {
                    _dragFrom = _mouseDownIndex;
                    _dragTo = -1;
                    for (int s = 0; s < _tabRects.Count; s++)
                    {
                        if (e.X >= _tabRects[s].X && e.X <= _tabRects[s].Right) { _dragTo = s; break; }
                    }
                    if (_dragTo < 0 && _tabRects.Count > 0)
                        _dragTo = e.X < _tabRects[0].X ? 0 : _tabRects.Count - 1;
                    Invalidate();
                }
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hoverTab = -1; _hoverClose = -1; _hoverPlus = false; _hoverOverflow = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Measure();
            if (e.Button == MouseButtons.Left)
            {
                _mouseDownIndex = -1;
                if (_plusRect.Contains(e.Location))
                {
                    if (NewTabClicked != null) NewTabClicked(this, EventArgs.Empty);
                    return;
                }
                if (_hasOverflow && _overflowRect.Contains(e.Location))
                {
                    ShowOverflow();
                    return;
                }
                int slot = HitTab(e.Location);
                if (slot >= 0)
                {
                    int index = _visible[slot];
                    if (_closeRects[slot].Contains(e.Location) && (index == ActiveIndex || index == _hoverTab))
                    {
                        if (CloseClicked != null) CloseClicked(index, EventArgs.Empty);
                        return;
                    }
                    _mouseDownIndex = index;
                    _dragStart = e.Location;
                    if (index != ActiveIndex && SelectionChanged != null) SelectionChanged(index, EventArgs.Empty);
                }
            }
            else if (e.Button == MouseButtons.Right)
            {
                int slot = HitTab(e.Location);
                if (slot >= 0 && TabContextRequested != null)
                    TabContextRequested(_visible[slot], PointToScreen(e.Location));
            }
            else if (e.Button == MouseButtons.Middle)
            {
                int slot = HitTab(e.Location);
                if (slot >= 0 && CloseClicked != null) CloseClicked(_visible[slot], EventArgs.Empty);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_dragging && _dragFrom >= 0 && _dragTo >= 0 && _dragTo < _visible.Count)
            {
                int target = _visible[_dragTo];
                if (target != _dragFrom && _dragFrom < _tabs.Count && target < _tabs.Count)
                {
                    BrowserTab moved = _tabs[_dragFrom];
                    _tabs.RemoveAt(_dragFrom);
                    if (target > _dragFrom) target--;
                    if (target < 0) target = 0;
                    if (target > _tabs.Count) target = _tabs.Count;
                    _tabs.Insert(target, moved);
                    ActiveIndex = target;
                    if (Reordered != null) Reordered(this, EventArgs.Empty);
                }
            }
            _dragging = false;
            _dragFrom = -1;
            _dragTo = -1;
            _mouseDownIndex = -1;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && HitTab(e.Location) < 0 && !_plusRect.Contains(e.Location))
                if (NewTabClicked != null) NewTabClicked(this, EventArgs.Empty);
            base.OnMouseDoubleClick(e);
        }

        // قائمة التبويبات اللي مش ظاهرة
        private void ShowOverflow()
        {
            ContextMenuStrip m = new ContextMenuStrip();
            m.Renderer = new VortexMenuRenderer();
            m.BackColor = Theme.Surface;
            m.ForeColor = Theme.Text;
            m.ShowImageMargin = false;
            m.Font = Theme.FontMenu;
            m.RightToLeft = RightToLeft.Yes;

            for (int i = 0; i < _tabs.Count; i++)
            {
                if (_visible.Contains(i)) continue;
                int index = i;
                ToolStripMenuItem it = new ToolStripMenuItem(_tabs[i].Title);
                it.Click += delegate
                {
                    if (SelectionChanged != null) SelectionChanged(index, EventArgs.Empty);
                };
                m.Items.Add(it);
            }
            if (m.Items.Count == 0) return;
            m.Show(this, new Point(_overflowRect.Left, _overflowRect.Bottom + S(2)));
        }
    }
}
