using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Vortex
{
    // ============================================================
    //  زر أيقونة بشكل VORTEX
    //  بيتحرك بنعومة لما تقف عليه (حركة بسيطة مش مؤثرات)
    // ============================================================
    public class FlatButton : Control
    {
        public string Glyph = "";
        public bool IsActive;
        public bool AccentFill;
        public int IconSize = 18;

        private bool _hover;
        private bool _down;
        private int _hoverStep;          // 0..3 حركة الـ hover

        public FlatButton(string glyph)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            Glyph = glyph;
            Size = new Size(32, 32);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
            ForeColor = Theme.Text;
        }

        private int S(int v) { return (int)Math.Round(v * DeviceDpi / 96.0); }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true; _hoverStep = 1; Invalidate(); base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false; _hoverStep = 0; _down = false; Invalidate(); base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            _down = true; Invalidate(); base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _down = false; Invalidate(); base.OnMouseUp(e);
        }

        private static bool _paintLogged;

        protected override void OnPaint(PaintEventArgs e)
        {
            try { PaintCore(e); }
            catch (Exception ex)
            {
                if (!_paintLogged) { _paintLogged = true; Log.Error("FlatButton.OnPaint", ex); }
            }
        }

        private void PaintCore(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Surface);

            Rectangle r = new Rectangle(S(1), S(1), Width - S(2), Height - S(2));
            int radius = S(8);

            if (_down || _hover || IsActive)
            {
                Color fill;
                if (AccentFill) fill = Theme.Accent;
                else if (_down) fill = Theme.Surface3;
                else if (IsActive) fill = Theme.Surface3;
                else fill = _hoverStep > 0 ? Theme.Surface2 : Color.Empty;

                if (fill != Color.Empty)
                {
                    using (GraphicsPath p = Draw.Round(r, radius))
                    using (SolidBrush b = new SolidBrush(fill))
                        g.FillPath(b, p);
                }
            }

            Color fg = AccentFill ? Color.White : (Enabled ? ForeColor : Theme.TextDim2);
            int icon = S(IconSize);
            Rectangle box = new Rectangle((Width - icon) / 2, (Height - icon) / 2, icon, icon);
            Ico.Paint(g, Glyph, box, fg, DeviceDpi);
        }
    }
}
