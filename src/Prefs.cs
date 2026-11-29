using System;
using System.Collections.Generic;
using System.IO;

namespace OnRife
{
    internal static class Prefs
    {
        public static string OutputDir = "";
        public static string ImageOutputDir = "";
        public static string Encoder = "libx264";
        public static int Crf = 18;
        public static bool KeepAudio = true;
        public static string Gpu = "auto";
        public static int Tile = 0;
        public static string VideoModel = "realesrgan-x4plus-anime";
        public static string RifeModel = "rife-v4.6";
        public static bool RifeUhd = false;
        public static int LastTargetHeight = 2160;
        public static int LastFps = 60;
        public static string Theme = "light";

        public static void Load()
        {
            Dictionary<string, string> m = Store.Load();
            string defVideos = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "ONRIFE");
            string defPics = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "ONRIFE");
            OutputDir = Store.Get(m, "output", defVideos);
            ImageOutputDir = Store.Get(m, "image_output", defPics);
            Encoder = Store.Get(m, "encoder", "libx264");
            Crf = Store.GetInt(m, "crf", 18);
            KeepAudio = Store.GetBool(m, "audio", true);
            Gpu = Store.Get(m, "gpu", "auto");
            Tile = Store.GetInt(m, "tile", 0);
            VideoModel = Store.Get(m, "video_model", "realesrgan-x4plus-anime");
            RifeModel = Store.Get(m, "rife_model", "rife-v4.6");
            RifeUhd = Store.GetBool(m, "rife_uhd", false);
            LastTargetHeight = Store.GetInt(m, "last_height", 2160);
            LastFps = Store.GetInt(m, "last_fps", 60);
            Theme = Store.Get(m, "theme", "light");
        }

        public static void Save()
        {
            Dictionary<string, string> m = new Dictionary<string, string>();
            m["output"] = OutputDir;
            m["image_output"] = ImageOutputDir;
            m["encoder"] = Encoder;
            m["crf"] = Crf.ToString();
            m["audio"] = KeepAudio ? "1" : "0";
            m["gpu"] = Gpu;
            m["tile"] = Tile.ToString();
            m["video_model"] = VideoModel;
            m["rife_model"] = RifeModel;
            m["rife_uhd"] = RifeUhd ? "1" : "0";
            m["last_height"] = LastTargetHeight.ToString();
            m["last_fps"] = LastFps.ToString();
            m["theme"] = Theme;
            Store.Save(m);
        }
    }
}
