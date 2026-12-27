using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Vortex
{
    // ============================================================
    //  هوية VORTEX: الألوان والخطوط والمقاسات
    //  فيه وضعين (غامق وفاتح) وبنبدل بينهم من الإعدادات
    // ============================================================
    internal static class Theme
    {
        public static bool Dark = true;

        public static Color Bg;
        public static Color Surface;
        public static Color Surface2;
        public static Color Surface3;
        public static Color Border;
        public static Color Text;
        public static Color TextDim;
        public static Color TextDim2;
        public static Color Accent;
        public static Color Accent2;
        public static Color Danger;
        public static Color Shadow;

        // الخطوط بالنقط، فبتفضل حادة على أي تكبير شاشة
        public static readonly Font FontUi = new Font("Segoe UI", 9.75f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontBold = new Font("Segoe UI", 9.75f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FontTab = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontTabActive = new Font("Segoe UI", 9f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font FontSmall = new Font("Segoe UI", 8.25f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontAddr = new Font("Segoe UI", 10.25f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font FontMenu = new Font("Segoe UI", 9.75f, FontStyle.Regular, GraphicsUnit.Point);

        static Theme() { Apply(true); }

        // تبديل الوضع
        public static void Apply(bool dark)
        {
            Dark = dark;
            if (dark)
            {
                Bg = Color.FromArgb(10, 10, 14);
                Surface = Color.FromArgb(14, 15, 22);
                Surface2 = Color.FromArgb(20, 22, 31);
                Surface3 = Color.FromArgb(30, 33, 46);
                Border = Color.FromArgb(36, 39, 50);
                Text = Color.FromArgb(238, 240, 247);
                TextDim = Color.FromArgb(141, 149, 168);
                TextDim2 = Color.FromArgb(96, 103, 119);
                Accent = Color.FromArgb(10, 132, 255);
                Accent2 = Color.FromArgb(56, 182, 255);
                Danger = Color.FromArgb(255, 90, 103);
                Shadow = Color.FromArgb(0, 0, 0);
            }
            else
            {
                Bg = Color.FromArgb(247, 248, 252);
                Surface = Color.FromArgb(255, 255, 255);
                Surface2 = Color.FromArgb(240, 242, 248);
                Surface3 = Color.FromArgb(228, 232, 241);
                Border = Color.FromArgb(219, 224, 234);
                Text = Color.FromArgb(20, 22, 28);
                TextDim = Color.FromArgb(104, 112, 128);
                TextDim2 = Color.FromArgb(140, 148, 164);
                Accent = Color.FromArgb(10, 108, 255);
                Accent2 = Color.FromArgb(0, 140, 235);
                Danger = Color.FromArgb(214, 48, 60);
                Shadow = Color.FromArgb(120, 130, 150);
            }
        }
    }

    // ============================================================
    //  القوايم باللون بتاع الثيم
    // ============================================================
    internal class VortexMenuRenderer : ToolStripProfessionalRenderer
    {
        public VortexMenuRenderer() : base(new VortexColorTable()) { }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Theme.Text : Theme.TextDim2;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen p = new Pen(Theme.Border))
                e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }
    }

    internal class VortexColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Theme.Surface; } }
        public override Color ImageMarginGradientBegin { get { return Theme.Surface; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.Surface; } }
        public override Color ImageMarginGradientEnd { get { return Theme.Surface; } }
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color MenuItemBorder { get { return Theme.Accent; } }
        public override Color MenuItemSelected { get { return Theme.Surface3; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.Surface3; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.Surface3; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.Border; } }
    }

    // ============================================================
    //  أدوات رسم صغيرة
    // ============================================================
    internal static class Draw
    {
        public static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = Math.Max(0, radius * 2);
            if (d == 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // مستطيل بزوايا عليا دائرية (شكل التبويب)
        public static GraphicsPath TopRound(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = Math.Max(0, radius * 2);
            if (d == 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            p.CloseFigure();
            return p;
        }
    }
}
