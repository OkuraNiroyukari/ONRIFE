using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace OnRife
{
    internal abstract class PageBase : UserControl
    {
        protected Panel Canvas;
        private Label _title;
        private Label _sub;
        public event Action<string, bool> Toast;
        private static readonly List<PageBase> _all = new List<PageBase>();

        public PageBase(string title, string subtitle, int contentHeight)
        {
            Dock = DockStyle.Fill;
            BackColor = T.Bg;
            AutoScroll = false;

            _title = Ui.L(title, 19f, T.Text, true);
            _title.Location = new Point(0, 2);
            Controls.Add(_title);

            if (!string.IsNullOrEmpty(subtitle))
            {
                _sub = Ui.L(subtitle, 9f, T.Muted);
                _sub.Location = new Point(2, 38);
                Controls.Add(_sub);
            }

            Canvas = new Panel();
            Canvas.BackColor = T.Bg;
            Canvas.Location = new Point(0, string.IsNullOrEmpty(subtitle) ? 52 : 74);
            Canvas.Width = 1040;
            Canvas.Height = contentHeight;
            Controls.Add(Canvas);

            _all.Add(this);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _all.Remove(this);
            base.Dispose(disposing);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.SetWindowTheme(Handle, "DarkMode_Explorer", null);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Canvas == null) return;
            Canvas.Width = Math.Max(320, Math.Min(1600, Width - 8));
            int x = Math.Max(0, (Width - Canvas.Width) / 2);
            Canvas.Left = x;
            if (_title != null) _title.Left = x;
            if (_sub != null) _sub.Left = x + 2;
            try { OnContentResize(Canvas.Width); } catch { }
        }

        protected void Say(string message)
        {
            if (Toast != null) Toast(message, false);
        }

        protected void SayError(string message)
        {
            if (Toast != null) Toast(message, true);
        }

        private int _targetTop = -1;
        private Timer _anim;

        public void PlayEntrance()
        {
            if (Canvas == null || _animating) return;
            _animating = true;
            int top = Canvas.Top;
            Canvas.Top = top + 12;
            int steps = 0;
            Timer t = new Timer();
            t.Interval = 16;
            t.Tick += delegate
            {
                steps++;
                Canvas.Top = top + Math.Max(0, 12 - steps * 4);
                if (steps >= 3)
                {
                    t.Stop();
                    t.Dispose();
                    Canvas.Top = top;
                    _animating = false;
                }
            };
            t.Start();
        }

        private bool _animating;

        public static void RefreshAllEngines()
        {
            for (int i = 0; i < _all.Count; i++)
            {
                try { _all[i].OnEnginesChanged(); } catch { }
            }
        }

        protected virtual void OnEnginesChanged() { }

        protected virtual void OnContentResize(int width) { }

        protected static System.Windows.Forms.Label AddText(Control parent, string text, int x, int y, Color color, float size, bool bold)
        {
            System.Windows.Forms.Label l = Ui.L(text, size, color, bold);
            l.Parent = parent;
            l.Location = new Point(x, y);
            return l;
        }

        protected static System.Windows.Forms.Label AddText(Control parent, string text, int x, int y)
        {
            return AddText(parent, text, x, y, T.Muted, 8.5f, false);
        }
    }
}
