using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OnRife
{
    internal static class T
    {

        public static bool IsLight = true;
        public static Color Bg = Color.FromArgb(244, 246, 251);
        public static Color Side = Color.FromArgb(255, 255, 255);
        public static Color Card = Color.FromArgb(255, 255, 255);
        public static Color CardHi = Color.FromArgb(239, 243, 250);
        public static Color Border = Color.FromArgb(224, 231, 242);
        public static Color BorderHi = Color.FromArgb(184, 197, 219);
        public static Color Text = Color.FromArgb(24, 32, 52);
        public static Color Muted = Color.FromArgb(93, 104, 128);
        public static Color Faint = Color.FromArgb(138, 148, 168);
        public static Color Accent = Color.FromArgb(37, 99, 235);
        public static Color Accent2 = Color.FromArgb(59, 130, 246);
        public static Color Accent3 = Color.FromArgb(96, 165, 250);
        public static Color OnAccent = Color.White;
        public static Color Ok = Color.FromArgb(21, 128, 61);
        public static Color Warn = Color.FromArgb(180, 83, 9);
        public static Color Err = Color.FromArgb(220, 38, 38);
        public static Color Tint = Color.Black;
        public static Color Track = Color.FromArgb(230, 235, 244);
        public static Color Surface = Color.FromArgb(246, 249, 254);
        public static Color HeroA = Color.FromArgb(232, 240, 255);
        public static Color HeroB = Color.FromArgb(255, 255, 255);
        public static Color LogBg = Color.FromArgb(250, 251, 254);

        public static void Apply(bool light)
        {
            IsLight = light;
            if (light)
            {
                Bg = Color.FromArgb(244, 246, 251);
                Side = Color.FromArgb(255, 255, 255);
                Card = Color.FromArgb(255, 255, 255);
                CardHi = Color.FromArgb(239, 243, 250);
                Border = Color.FromArgb(224, 231, 242);
                BorderHi = Color.FromArgb(184, 197, 219);
                Text = Color.FromArgb(24, 32, 52);
                Muted = Color.FromArgb(93, 104, 128);
                Faint = Color.FromArgb(138, 148, 168);
                Accent = Color.FromArgb(37, 99, 235);
                Accent2 = Color.FromArgb(59, 130, 246);
                Accent3 = Color.FromArgb(96, 165, 250);
                OnAccent = Color.White;
                Ok = Color.FromArgb(21, 128, 61);
                Warn = Color.FromArgb(180, 83, 9);
                Err = Color.FromArgb(220, 38, 38);
                Tint = Color.Black;
                Track = Color.FromArgb(228, 234, 244);
                Surface = Color.FromArgb(246, 249, 254);
                HeroA = Color.FromArgb(230, 239, 255);
                HeroB = Color.FromArgb(255, 255, 255);
                LogBg = Color.FromArgb(250, 251, 254);
            }
            else
            {
                Bg = Color.FromArgb(16, 14, 22);
                Side = Color.FromArgb(21, 18, 29);
                Card = Color.FromArgb(29, 25, 40);
                CardHi = Color.FromArgb(39, 34, 53);
                Border = Color.FromArgb(58, 50, 78);
                BorderHi = Color.FromArgb(91, 78, 124);
                Text = Color.FromArgb(238, 235, 247);
                Muted = Color.FromArgb(150, 142, 172);
                Faint = Color.FromArgb(104, 97, 124);
                Accent = Color.FromArgb(96, 165, 250);
                Accent2 = Color.FromArgb(129, 140, 248);
                Accent3 = Color.FromArgb(147, 197, 253);
                OnAccent = Color.FromArgb(24, 18, 34);
                Ok = Color.FromArgb(74, 222, 128);
                Warn = Color.FromArgb(251, 191, 36);
                Err = Color.FromArgb(248, 113, 113);
                Tint = Color.White;
                Track = Color.FromArgb(40, 34, 55);
                Surface = Color.FromArgb(35, 30, 48);
                HeroA = Color.FromArgb(44, 34, 68);
                HeroB = Color.FromArgb(23, 19, 33);
                LogBg = Color.FromArgb(18, 15, 25);
            }
        }

        public static Font UI(float size)
        {
            return new Font("Microsoft YaHei UI", size, FontStyle.Regular, GraphicsUnit.Point);
        }

        public static Font UIB(float size)
        {
            return new Font("Microsoft YaHei UI", size, FontStyle.Bold, GraphicsUnit.Point);
        }

        public static Font Mono(float size)
        {
            return new Font("Consolas", size, FontStyle.Regular, GraphicsUnit.Point);
        }

        public static GraphicsPath RRect(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (radius <= 0)
            {
                p.AddRectangle(r);
                return p;
            }
            int d = radius * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Rectangle r, int radius, Color c)
        {
            using (GraphicsPath p = RRect(r, radius))
            using (SolidBrush b = new SolidBrush(c))
            {
                g.FillPath(b, p);
            }
        }

        public static void StrokeRound(Graphics g, Rectangle r, int radius, Color c)
        {
            using (GraphicsPath p = RRect(r, radius))
            using (Pen pen = new Pen(c))
            {
                g.DrawPath(pen, p);
            }
        }

        public static void FillGrad(Graphics g, Rectangle r, int radius, Color a, Color b, float angle)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (GraphicsPath p = RRect(r, radius))
            using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4), a, b, angle))
            {
                g.FillPath(br, p);
            }
        }

        public static Color Blend(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static Color Alpha(Color c, int alpha)
        {
            if (alpha < 0) alpha = 0;
            if (alpha > 255) alpha = 255;
            return Color.FromArgb(alpha, c.R, c.G, c.B);
        }

        public static Color Hover(int alpha)
        {
            return Alpha(Tint, alpha);
        }

        public static string Bytes(long b)
        {
            if (b > 1024L * 1024L * 1024L) return string.Format("{0:N2} GB", b / 1073741824.0);
            if (b > 1024L * 1024L) return string.Format("{0:N1} MB", b / 1048576.0);
            if (b > 1024L) return string.Format("{0:N0} KB", b / 1024.0);
            return b + " B";
        }
    }
}
