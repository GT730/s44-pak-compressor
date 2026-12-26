// ============================================================================
// Settings.cs - 用户设置（%LOCALAPPDATA%\S44PakCompressor\settings.ini）
//   lang=zh-Hans|en|...   空 = 跟随系统
//   backup=1|0
//   lastdir=<Paks 目录>
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace S44PakCompressor
{
    public static class Settings
    {
        static string Dir
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "S44PakCompressor");
                return d;
            }
        }

        static string FilePath { get { return Path.Combine(Dir, "settings.ini"); } }

        public static string Language = "";
        public static bool Backup = false;
        public static string LastDir = "";

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string v = line.Substring(eq + 1).Trim();
                    if (k == "lang") Language = v;
                    else if (k == "backup") Backup = v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
                    else if (k == "lastdir") LastDir = v;
                }
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var sb = new StringBuilder();
                sb.AppendLine("lang=" + (Language ?? ""));
                sb.AppendLine("backup=" + (Backup ? "1" : "0"));
                sb.AppendLine("lastdir=" + (LastDir ?? ""));
                File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }
    }
}
