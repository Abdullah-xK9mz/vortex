using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Vortex
{
    // ============================================================
    //  أيقونات VORTEX — مرسومة بالكود (مش خط ولا صور)
    //  خطوط مدوّرة وسمك موحّد، عشان تبقى حادة على أي تكبير شاشة
    //  ومالهاش أي شكل من أيقونات كروم أو إيدج
    // ============================================================
    internal static class Ico
    {
        public static void Paint(Graphics g, string name, Rectangle box, Color color, int dpi)
        {
            float s = box.Width / 24f;                  // بنرسم على شبكة 24
            float pen = Math.Max(1.4f, 1.9f * s * (dpi / 96f));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using (Pen p = new Pen(color, pen))
            using (SolidBrush b = new SolidBrush(color))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;

                float x = box.X;
                float y = box.Y;
                switch (name)
                {
                    case "back":
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + 15*s, y + 5*s), new PointF(x + 8*s, y + 12*s), new PointF(x + 15*s, y + 19*s) });
                        break;
                    case "fwd":
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + 9*s, y + 5*s), new PointF(x + 16*s, y + 12*s), new PointF(x + 9*s, y + 19*s) });
                        break;
                    case "reload":
                        g.DrawArc(p, x + 5*s, y + 5*s, 14*s, 14*s, 40, 290);
                        g.FillPolygon(b, new PointF[] {
                            new PointF(x + 17.5f*s, y + 4.5f*s), new PointF(x + 19.6f*s, y + 10.2f*s), new PointF(x + 13.6f*s, y + 9.2f*s) });
                        break;
                    case "stop":
                        g.DrawLine(p, x + 7*s, y + 7*s, x + 17*s, y + 17*s);
                        g.DrawLine(p, x + 17*s, y + 7*s, x + 7*s, y + 17*s);
                        break;
                    case "home":
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + 4*s, y + 11*s), new PointF(x + 12*s, y + 4*s), new PointF(x + 20*s, y + 11*s) });
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + 6.5f*s, y + 10*s), new PointF(x + 6.5f*s, y + 20*s),
                            new PointF(x + 17.5f*s, y + 20*s), new PointF(x + 17.5f*s, y + 10*s) });
                        break;
                    case "star":
                        g.DrawPolygon(p, Star(x + 12*s, y + 12.5f*s, 8.6f*s, 3.8f*s));
                        break;
                    case "star-filled":
                        g.FillPolygon(b, Star(x + 12*s, y + 12.5f*s, 8.6f*s, 3.8f*s));
                        break;
                    case "downloads":
                        g.DrawLine(p, x + 12*s, y + 4*s, x + 12*s, y + 15*s);
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + 7.5f*s, y + 10.5f*s), new PointF(x + 12*s, y + 15.5f*s), new PointF(x + 16.5f*s, y + 10.5f*s) });
                        g.DrawLine(p, x + 5*s, y + 19.5f*s, x + 19*s, y + 19.5f*s);
                        break;
                    case "menu":
                        g.FillEllipse(b, x + 10.2f*s, y + 4.6f*s, 3.6f*s, 3.6f*s);
                        g.FillEllipse(b, x + 10.2f*s, y + 10.2f*s, 3.6f*s, 3.6f*s);
                        g.FillEllipse(b, x + 10.2f*s, y + 15.8f*s, 3.6f*s, 3.6f*s);
                        break;
                    case "plus":
                        g.DrawLine(p, x + 12*s, y + 5.5f*s, x + 12*s, y + 18.5f*s);
                        g.DrawLine(p, x + 5.5f*s, y + 12*s, x + 18.5f*s, y + 12*s);
                        break;
                    case "close":
                        g.DrawLine(p, x + 7*s, y + 7*s, x + 17*s, y + 17*s);
                        g.DrawLine(p, x + 17*s, y + 7*s, x + 7*s, y + 17*s);
                        break;
                    case "find":
                        g.DrawEllipse(p, x + 4.5f*s, y + 4.5f*s, 11*s, 11*s);
                        g.DrawLine(p, x + 14.5f*s, y + 14.5f*s, x + 19.5f*s, y + 19.5f*s);
                        break;
                    case "shield":
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + 12*s, y + 3.5f*s), new PointF(x + 19*s, y + 6.5f*s),
                            new PointF(x + 19*s, y + 12*s), new PointF(x + 12*s, y + 20.5f*s),
                            new PointF(x + 5*s, y + 12*s), new PointF(x + 5*s, y + 6.5f*s) });
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + 9*s, y + 11.5f*s), new PointF(x + 11.5f*s, y + 14*s), new PointF(x + 15.5f*s, y + 8.5f*s) });
                        break;
                    case "lock":
                        g.DrawRectangle(p, x + 6.5f*s, y + 11*s, 11*s, 8.5f*s);
                        g.DrawArc(p, x + 8.5f*s, y + 5*s, 7*s, 8*s, 180, 180);
                        break;
                    case "globe":
                        g.DrawEllipse(p, x + 4*s, y + 4*s, 16*s, 16*s);
                        g.DrawArc(p, x + 8.5f*s, y + 4*s, 7*s, 16*s, 90, 180);
                        g.DrawArc(p, x + 8.5f*s, y + 4*s, 7*s, 16*s, 270, 180);
                        g.DrawLine(p, x + 4*s, y + 12*s, x + 20*s, y + 12*s);
                        break;
                    case "bookmarks":
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + 7*s, y + 4*s), new PointF(x + 17*s, y + 4*s),
                            new PointF(x + 17*s, y + 20*s), new PointF(x + 12*s, y + 15.5f*s),
                            new PointF(x + 7*s, y + 20*s) });
                        break;
                    case "history":
                        g.DrawArc(p, x + 4*s, y + 4*s, 16*s, 16*s, 40, 320);
                        g.DrawLine(p, x + 12*s, y + 8*s, x + 12*s, y + 12.5f*s);
                        g.DrawLine(p, x + 12*s, y + 12.5f*s, x + 15.5f*s, y + 14.5f*s);
                        break;
                    case "chevron":
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + 7*s, y + 10*s), new PointF(x + 12*s, y + 15*s), new PointF(x + 17*s, y + 10*s) });
                        break;
                    case "up":
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + 7*s, y + 15*s), new PointF(x + 12*s, y + 9*s), new PointF(x + 17*s, y + 15*s) });
                        break;
                    case "down":
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + 7*s, y + 9*s), new PointF(x + 12*s, y + 15*s), new PointF(x + 17*s, y + 9*s) });
                        break;
                    case "print":
                        g.DrawRectangle(p, x + 7*s, y + 4*s, 10*s, 5*s);
                        g.DrawRectangle(p, x + 4.5f*s, y + 9*s, 15*s, 7*s);
                        g.DrawRectangle(p, x + 7*s, y + 15*s, 10*s, 5*s);
                        break;
                    case "expand":
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + 5*s, y + 10*s), new PointF(x + 5*s, y + 5*s), new PointF(x + 10*s, y + 5*s) });
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + 14*s, y + 5*s), new PointF(x + 19*s, y + 5*s), new PointF(x + 19*s, y + 10*s) });
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + 19*s, y + 14*s), new PointF(x + 19*s, y + 19*s), new PointF(x + 14*s, y + 19*s) });
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + 10*s, y + 19*s), new PointF(x + 5*s, y + 19*s), new PointF(x + 5*s, y + 14*s) });
                        break;
                    case "settings":
                        g.DrawEllipse(p, x + 9*s, y + 9*s, 6*s, 6*s);
                        g.DrawEllipse(p, x + 4.5f*s, y + 4.5f*s, 15*s, 15*s);
                        break;
                    case "tab":
                        g.DrawRectangle(p, x + 4*s, y + 6*s, 16*s, 13*s);
                        g.DrawLine(p, x + 4*s, y + 10*s, x + 20*s, y + 10*s);
                        break;
                    case "private":
                        g.DrawEllipse(p, x + 4*s, y + 9*s, 16*s, 11*s);
                        g.DrawLine(p, x + 8*s, y + 9*s, x + 10*s, y + 4*s);
                        g.DrawLine(p, x + 14*s, y + 4*s, x + 16*s, y + 9*s);
                        break;
                    case "zoom":
                        g.DrawEllipse(p, x + 4.5f*s, y + 4.5f*s, 11*s, 11*s);
                        g.DrawLine(p, x + 14.5f*s, y + 14.5f*s, x + 19.5f*s, y + 19.5f*s);
                        g.DrawLine(p, x + 7*s, y + 10*s, x + 13*s, y + 10*s);
                        break;
                    case "check":
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + 6*s, y + 12.5f*s), new PointF(x + 10.5f*s, y + 17*s), new PointF(x + 18*s, y + 7.5f*s) });
                        break;
                }
            }
        }

        // نجمة خمسة أطراف
        private static PointF[] Star(float cx, float cy, float outer, float inner)
        {
            PointF[] pts = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double ang = -Math.PI / 2 + i * Math.PI / 5;
                float r = (i % 2 == 0) ? outer : inner;
                pts[i] = new PointF((float)(cx + Math.Cos(ang) * r), (float)(cy + Math.Sin(ang) * r));
            }
            return pts;
        }
    }
}
