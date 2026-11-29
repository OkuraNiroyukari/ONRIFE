using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace OnRifeUninstall
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            bool silent = false;
            for (int i = 0; i < args.Length; i++) if (args[i] == "/S") silent = true;

            if (!silent)
            {
                DialogResult r = MessageBox.Show(
                    "确定要卸载 ONRIFE 吗？\r\n\r\n安装目录：" + dir + "\r\n（引擎与模型约 470 MB，将一并删除）",
                    "卸载 ONRIFE", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return;
            }

            try
            {
                Process[] ps = Process.GetProcessesByName("ONRIFE");
                for (int i = 0; i < ps.Length; i++) { try { ps[i].Kill(); ps[i].WaitForExit(3000); } catch { } }
            }
            catch { }

            try
            {
                string desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "ONRIFE.lnk");
                if (File.Exists(desktop)) File.Delete(desktop);
            }
            catch { }

            try
            {
                string sm = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "ONRIFE");
                if (Directory.Exists(sm)) Directory.Delete(sm, true);
            }
            catch { }

            try
            {
                Registry.LocalMachine.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\ONRIFE", false);
            }
            catch { }

            try
            {
                string cmd = "/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"" + dir + "\"";
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", cmd);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                Process.Start(psi);
            }
            catch { }

            if (!silent)
            {
                MessageBox.Show("ONRIFE 已卸载。", "卸载完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
