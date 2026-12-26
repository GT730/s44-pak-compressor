// ============================================================================
// GameLocator.cs - Squad 44 安装目录定位
//
// 来源：安装器 v5.0 的 Sql.FindPaksDir / TryPaks / NormalizeToPaks 与进程检测，
//       抽成独立类，逻辑保持不变。
// ============================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Win32;

namespace S44PakCompressor
{
    public static class GameLocator
    {
        public const string PakChunk0 = "pakchunk0-WindowsNoEditor.pak";

        /// <summary>
        /// 自动找 Paks 目录；manual 非空时先按 manual 归一化。
        /// 找不到返回 null。
        /// </summary>
        public static string FindPaksDir(string manual)
        {
            if (!string.IsNullOrWhiteSpace(manual))
            {
                string cand = NormalizeToPaks(manual);
                if (cand != null) return cand;
            }

            List<string> roots = new List<string>();
            string steamPath = RegGet(@"SOFTWARE\Valve\Steam", "SteamPath")
                            ?? RegGet(@"SOFTWARE\WOW6432Node\Valve\Steam", "SteamPath");
            if (!string.IsNullOrWhiteSpace(steamPath) && Directory.Exists(steamPath))
                roots.Add(steamPath);

            foreach (string r in roots.ToList())
            {
                string lvf = Path.Combine(r, "steamapps", "libraryfolders.vdf");
                if (!File.Exists(lvf)) continue;
                try
                {
                    foreach (string line in File.ReadAllLines(lvf, Encoding.UTF8))
                    {
                        string t = line.Trim();
                        int i = t.IndexOf('"');
                        if (i < 0) continue;
                        int j = t.IndexOf('"', i + 1);
                        if (j < 0) continue;
                        string key = t.Substring(i + 1, j - i - 1);
                        if (key == "path" || key == "contentstatsid") continue;
                        int k = t.IndexOf('"', j + 1);
                        if (k < 0) continue;
                        int m = t.IndexOf('"', k + 1);
                        if (m < 0) continue;
                        string p = t.Substring(k + 1, m - k - 1).Replace("\\\\", "\\");
                        if (Directory.Exists(p)) roots.Add(p);
                    }
                }
                catch { }
            }

            string[] subs = new[] {
                "steamapps\\common\\Squad 44",
                "steamapps\\common\\Squad44",
                "steamapps\\common\\squad44_client",
                "steamapps\\common\\Post Scriptum",
                "steamapps\\common\\PostScriptum"
            };

            foreach (string r in roots.Distinct())
            {
                foreach (string sub in subs)
                {
                    string cand = TryPaks(Path.Combine(r, sub));
                    if (cand != null) return cand;
                }
            }

            foreach (string drive in new[] { "C:\\", "D:\\", "E:\\", "F:\\", "G:\\" })
            {
                if (!Directory.Exists(drive)) continue;
                foreach (string sub in new[] { "SteamLibrary", "Steam", "Steam Games", "Program Files (x86)\\Steam", "Program Files\\Steam" })
                {
                    string cand = TryPaks(Path.Combine(drive, sub, "steamapps", "common", "Squad 44"));
                    if (cand != null) return cand;
                    cand = TryPaks(Path.Combine(drive, sub, "steamapps", "common", "squad44_client"));
                    if (cand != null) return cand;
                }
            }
            return null;
        }

        /// <summary>接受游戏根目录或 PostScriptum 目录，返回其中存在的 Paks 目录。</summary>
        public static string TryPaks(string gameRoot)
        {
            if (string.IsNullOrWhiteSpace(gameRoot)) return null;
            string paks0 = Path.Combine(gameRoot.Trim(), "PostScriptum", "Content", "Paks");
            if (Directory.Exists(paks0)) return Path.GetFullPath(paks0);
            string paks1 = Path.Combine(gameRoot.Trim(), "Content", "Paks");
            if (Directory.Exists(paks1)) return Path.GetFullPath(paks1);
            return null;
        }

        /// <summary>
        /// 把用户选的任意一层目录（游戏根 / PostScriptum / Content / Paks）归一化成 Paks。
        /// 失败返回 null。
        /// </summary>
        public static string NormalizeToPaks(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            try
            {
                string p = Path.GetFullPath(input.Trim().TrimEnd('\\'));

                if (File.Exists(Path.Combine(p, PakChunk0))) return p;

                string p2 = Path.Combine(p, "Paks");
                if (File.Exists(Path.Combine(p2, PakChunk0))) return p2;

                string p3 = Path.Combine(p, "PostScriptum", "Content", "Paks");
                if (File.Exists(Path.Combine(p3, PakChunk0))) return p3;

                string viaRoot = TryPaks(p);
                if (viaRoot != null) return viaRoot;

                // 目录名就是 Paks 但缺 pakchunk0（残缺安装）也接受
                if (string.Equals(Path.GetFileName(p), "Paks", StringComparison.OrdinalIgnoreCase) && Directory.Exists(p))
                    return p;
            }
            catch { }
            return null;
        }

        /// <summary>游戏进程是否在运行（与安装器一致，只认 PostScriptum）。</summary>
        public static bool IsGameRunning()
        {
            try
            {
                Process[] ps = Process.GetProcessesByName("PostScriptum");
                return ps != null && ps.Length > 0;
            }
            catch { return false; }
        }

        static string RegGet(string sub, string name)
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(sub))
                {
                    if (k != null)
                    {
                        object v = k.GetValue(name);
                        return v as string;
                    }
                }
            }
            catch { }
            return null;
        }
    }
}
