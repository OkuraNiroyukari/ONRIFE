using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace OnRife
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            int startPage = 0;
            bool demo = false;
            bool switchTheme = false;
            string autoImage = "";
            string themeArg = "";
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--page" && i + 1 < args.Length) int.TryParse(args[i + 1], out startPage);
                if (args[i] == "--section" && i + 1 < args.Length) int.TryParse(args[i + 1], out SettingsPage.InitialSection);
                if (args[i] == "--demo") demo = true;
                if (args[i] == "--autoimage" && i + 1 < args.Length) autoImage = args[i + 1];
                if (args[i] == "--switchtheme") switchTheme = true;
                if (args[i] == "--theme" && i + 1 < args.Length) themeArg = args[i + 1];
            }
            try { Native.SetProcessDPIAware(); }
            catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
            {
                MessageBox.Show("程序出现异常：\r\n" + e.Exception.Message, "ONRIFE", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                Exception ex = e.ExceptionObject as Exception;
                if (ex != null)
                {
                    MessageBox.Show("程序出现异常：\r\n" + ex.Message, "ONRIFE", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            try
            {
                Prefs.Load();
                if (themeArg == "dark" || themeArg == "light") Prefs.Theme = themeArg;
                T.Apply(Prefs.Theme != "dark");
                if (args.Length > 1 && args[0] == "--cli")
                {
                    Environment.ExitCode = RunCli(args);
                    return;
                }
                MainForm mf = new MainForm(startPage, demo, autoImage, switchTheme);
            if (Environment.GetEnvironmentVariable("ONRIFE_DUMP") == "1") Diag.Attach(mf);
            Application.Run(mf);
            }
            catch (Exception ex)
            {
                MessageBox.Show("启动失败：\r\n" + ex, "ONRIFE", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private static int RunCli(string[] args)
        {
            Engines.Reload();
            Job job = new Job();
            job.Id = "cli";
            job.Opt = new JobOptions();
            job.Opt.Preset = "medium";
            job.Opt.Crf = 20;
            job.Opt.KeepAudio = true;
            job.Opt.GpuId = "auto";
            string mode = args[1];
            try
            {
                if (mode == "gpulist")
                {
                    Engines.Reload();
                    List<GpuDevice> devs = GpuProbe.Detect();
                    Engines.I.VulkanDevices = devs;
                    StringBuilder sb2 = new StringBuilder();
                    for (int i = 0; i < devs.Count; i++)
                        sb2.AppendLine("DEV " + devs[i].Index + " | " + devs[i].KindText + " | " + devs[i].Name);
                    List<GpuOption> opts = GpuOptions.Build();
                    for (int i = 0; i < opts.Count; i++) sb2.AppendLine("OPT " + opts[i].Text + " => -g " + opts[i].Value);
                    sb2.AppendLine("HINT " + GpuOptions.Hint());
                    File.WriteAllText(Path.Combine(Path.GetTempPath(), "onrife_gpu.txt"), sb2.ToString());
                    Console.Write(sb2.ToString());
                    return 0;
                }
                if (mode == "image" && args.Length >= 5)
                {
                    job.Kind = JobKind.ImageSr;
                    job.Opt.InputPath = args[2];
                    job.Opt.OutputPath = args[3];
                    job.Opt.Scale = int.Parse(args[4]);
                    job.Opt.ImageEngine = "waifu2x";
                    job.Opt.ImageModel = "models-cunet";
                    job.Opt.ImageFormat = "png";
                    job.Opt.Denoise = 1;
                }
                else if (mode == "sr" && args.Length >= 6)
                {
                    job.Kind = JobKind.VideoSr;
                    job.Opt.InputPath = args[2];
                    job.Opt.OutputPath = args[3];
                    job.Opt.TargetWidth = int.Parse(args[4]);
                    job.Opt.TargetHeight = int.Parse(args[5]);
                    job.Opt.EsrganModel = "realesrgan-x4plus-anime";
                    job.Opt.Encoder = "libx264";
                    job.Opt.Crf = 22;
                }
                else if (mode == "fi" && args.Length >= 5)
                {
                    job.Kind = JobKind.FrameInterp;
                    job.Opt.InputPath = args[2];
                    job.Opt.OutputPath = args[3];
                    job.Opt.TargetFps = double.Parse(args[4]);
                    job.Opt.RifeModel = "rife-v4.6";
                    job.Opt.Encoder = "libx264";
                    job.Opt.Crf = 22;
                }
                else
                {
                    Console.WriteLine("usage: --cli image|sr|fi ...");
                    return 2;
                }
                job.Input = job.Opt.InputPath;
                job.Output = job.Opt.OutputPath;
                job.State = JobState.Running;
                Pipeline.Run(job, CancellationToken.None);
                job.State = JobState.Done;
                DumpLog(job);
                return 0;
            }
            catch (Exception ex)
            {
                job.State = JobState.Failed;
                job.Say("FAILED: " + ex.Message, LogLevel.Error);
                DumpLog(job);
                return 1;
            }
        }

        private static void DumpLog(Job job)
        {
            StringBuilder sb = new StringBuilder();
            lock (job.Log)
            {
                for (int i = 0; i < job.Log.Count; i++)
                {
                    sb.AppendLine(job.Log[i].Time.ToString("HH:mm:ss") + " [" + job.Log[i].Level + "] " + job.Log[i].Text);
                }
            }
            try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "onrife_cli.log"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
        }
    }
}
