using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace OnRife
{
    internal static class Diag
    {
        public static void Attach(Form form)
        {
            if (Environment.GetEnvironmentVariable("ONRIFE_CYCLE") == "1")
            {
                MainForm mf = form as MainForm;
                if (mf != null)
                {
                    int[] seq = new int[] { 1, 2, 3, 4, 5, 0, 2 };
                    int i = 0;
                    Timer c = new Timer();
                    c.Interval = 350;
                    c.Tick += delegate
                    {
                        if (i >= seq.Length) { c.Stop(); c.Dispose(); return; }
                        mf.ShowPage(seq[i]);
                        i++;
                    };
                    c.Start();
                }
            }
            Timer t = new Timer();
            t.Interval = 1200;
            t.Tick += delegate
            {
                t.Stop();
                t.Dispose();
                try { Dump(form, Path.Combine(Path.GetTempPath(), "onrife-controls.txt")); }
                catch { }
            };
            t.Start();
        }

        private static void Dump(Form f, string path)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("form " + f.ClientSize.Width + "x" + f.ClientSize.Height);
            foreach (Control c in f.Controls) Walk(c, 1, sb);
            File.WriteAllText(path, sb.ToString());
        }

        private static void Walk(Control c, int depth, StringBuilder sb)
        {
            sb.Append(new string(' ', depth * 2));
            sb.Append(c.GetType().Name);
            sb.Append(" @").Append(c.Left).Append(',').Append(c.Top);
            sb.Append(' ').Append(c.Width).Append('x').Append(c.Height);
            sb.Append(c.Visible ? " vis" : " hid");
            string txt = c.Text == null ? "" : c.Text.Replace("\r", " ").Replace("\n", " ");
            if (txt.Length > 24) txt = txt.Substring(0, 24);
            if (txt.Length > 0) sb.Append(" \"").Append(txt).Append('"');
            sb.AppendLine();
            foreach (Control ch in c.Controls) Walk(ch, depth + 1, sb);
        }
    }
}
