// ============================================================================
// Program.cs - 命令行入口（阶段 1：先跑通压缩/还原核心，UI 后续接入）
//
// 用法:
//   S44_PakCompressor.exe /mode=compress [/dir=<任意一层游戏目录>] [/jobs=2] [/backup=0|1]
//   S44_PakCompressor.exe /mode=compressrestore [/dir=...]
//   S44_PakCompressor.exe /mode=selftest      （只解出工具链并校验，不动游戏文件）
//
// 退出码: 0 成功 / 1 有失败项 / 2 参数错误 / 3 找不到游戏目录 / 4 游戏正在运行 / 5 工具链异常
// ============================================================================
using System;
using System.IO;
using System.Text;
#if UI
using System.Windows.Forms;
#endif

namespace S44PakCompressor
{
    static class Program
    {
        public const string AppName = "S44 Pak Compressor";
        public const string AppVersion = "1.0.0";

        [STAThread]
        static int Main(string[] args)
        {
            try { Console.OutputEncoding = Encoding.UTF8; } catch { }

            string mode = null;
            string dir = null;
            string lang = null;
            string to = null;
            int jobs = 2;
            bool backup = true;
            bool help = false;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                string key = a;
                string val = null;
                int eq = a.IndexOf('=');
                if (eq > 0)
                {
                    key = a.Substring(0, eq);
                    val = a.Substring(eq + 1);
                }

                switch (key.ToLowerInvariant())
                {
                    case "/mode":
                    case "--mode":
                    case "-m":
                        mode = val ?? NextArg(args, ref i);
                        break;
                    case "/dir":
                    case "--dir":
                    case "-d":
                        dir = val ?? NextArg(args, ref i);
                        break;
                    case "/lang":
                    case "--lang":
                        lang = val ?? NextArg(args, ref i);
                        break;
                    case "/to":
                    case "--to":
                        to = val ?? NextArg(args, ref i);
                        break;
                    case "/jobs":
                    case "--jobs":
                        jobs = ParseInt(val ?? NextArg(args, ref i), 2);
                        break;
                    case "/backup":
                    case "--backup":
                        backup = ParseBool(val ?? NextArg(args, ref i), true);
                        break;
                    case "/?":
                    case "/help":
                    case "--help":
                    case "-h":
                        help = true;
                        break;
                    default:
                        // 允许直接传目录: S44_PakCompressor.exe "D:\..." /mode=compress
                        if (!a.StartsWith("/") && !a.StartsWith("-") && dir == null) dir = a;
                        else
                        {
                            Console.Error.WriteLine("未知参数: " + a);
                            PrintHelp();
                            return 2;
                        }
                        break;
                }
            }

            if (help)
            {
                PrintHelp();
                return 0;
            }
#if UI
            if (args.Length == 0)
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                L.SetLang(null);
                Application.Run(new MainForm());
                return 0;
            }
#else
            if (args.Length == 0)
            {
                PrintHelp();
                return 0;
            }
#endif
            if (string.IsNullOrEmpty(mode))
            {
                Console.Error.WriteLine("缺少 /mode 参数。");
                PrintHelp();
                return 2;
            }

            try
            {
                if (string.Equals(mode, "selftest", StringComparison.OrdinalIgnoreCase))
                    return SelfTest();

                if (string.Equals(mode, "i18ncheck", StringComparison.OrdinalIgnoreCase))
                    return I18nCheck();
#if UI
                if (string.Equals(mode, "uitest", StringComparison.OrdinalIgnoreCase))
                    return UiTest(lang, to);
#endif

                string paks = GameLocator.FindPaksDir(dir);
                if (paks == null)
                {
                    Console.Error.WriteLine("找不到 Squad 44 的 Paks 目录。请用 /dir= 指定游戏根目录、PostScriptum、Content 或 Paks 任一层。");
                    return 3;
                }
                Console.WriteLine("Paks: " + paks);

                if (GameLocator.IsGameRunning())
                {
                    Console.Error.WriteLine("检测到游戏正在运行，请先退出游戏。");
                    return 4;
                }

                WorkPaths.Migrate(paks);
                string work = WorkPaths.WorkRoot(paks);
                string log = WorkPaths.LogPath(paks);

                var eng = new CompressEngine();
                eng.PaksDir = paks;
                eng.WorkRoot = work;
                eng.BackupDir = WorkPaths.BackupDir(paks);
                eng.WithBackup = backup;
                eng.Jobs = jobs;
                eng.RunLogPath = log;
                eng.Line += delegate(string s) { Console.WriteLine(s); };
                eng.Tick += delegate(int done, int total, string tail)
                {
                    Console.WriteLine("[" + done + "/" + total + "] " + tail);
                };
                eng.Stage += delegate(int pct, string stage)
                {
                    // CLI 下不逐百分比刷屏，只保留阶段变化
                };

                if (string.Equals(mode, "compress", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("工作区: " + work + "  备份: " + (backup ? "开" : "关"));
                    eng.RunSync();
                    WriteSummary(eng, log);
                    return eng.FailedCount > 0 ? 1 : 0;
                }

                if (string.Equals(mode, "compressrestore", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(mode, "restore", StringComparison.OrdinalIgnoreCase))
                {
                    eng.RestoreSync();
                    Console.WriteLine("还原流程结束。");
                    return 0;
                }

                Console.Error.WriteLine("未知模式: " + mode);
                PrintHelp();
                return 2;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("异常: " + ex);
                return 1;
            }
        }

        static void WriteSummary(CompressEngine eng, string logPath)
        {
            string sum = eng.BuildSummary();
            Console.WriteLine();
            Console.WriteLine(sum);
            Console.WriteLine("本次节省: " + (eng.TotalSavedBytes / 1048576.0).ToString("F1") + " MB");
            if (!string.IsNullOrEmpty(logPath))
            {
                try
                {
                    File.AppendAllText(logPath,
                        "\r\n===== summary =====\r\n" + sum + "\r\nsaved=" + eng.TotalSavedBytes + "\r\n",
                        new UTF8Encoding(false));
                }
                catch { }
            }
        }

#if UI
        static int UiTest(string lang, string to)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (!string.IsNullOrEmpty(lang)) MainForm.ForceLang = lang;
            var f = new MainForm();
            f.Show();
            Application.DoEvents();
            if (!string.IsNullOrEmpty(to)) { f.SetLanguage(to); Application.DoEvents(); }
            string name = "ui_test_" + (string.IsNullOrEmpty(lang) ? "auto" : lang)
                + (string.IsNullOrEmpty(to) ? "" : "_to_" + to) + ".png";
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name);
            using (var bmp = new System.Drawing.Bitmap(f.Width, f.Height))
            {
                f.DrawToBitmap(bmp, new System.Drawing.Rectangle(0, 0, f.Width, f.Height));
                bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
            f.Close();
            f.Dispose();
            return 0;
        }
#endif

        static int I18nCheck()
        {
            string[] master = L.MasterKeys();
            Console.WriteLine("master keys: " + master.Length);
            int totalMiss = 0, totalBad = 0;
            foreach (string code in L.Codes)
            {
                if (code == L.ZhHans) continue;
                int miss, bad;
                string[] keys;
                L.Check(code, out miss, out bad, out keys);
                totalMiss += miss;
                totalBad += bad;
                Console.WriteLine(string.Format("{0,-8} missing={1,-4} placeholders={2}", code, miss, bad));
                for (int i = 0; i < keys.Length && i < 5; i++) Console.WriteLine("    missing: " + keys[i]);
            }
            bool pass = totalMiss == 0 && totalBad == 0;
            Console.WriteLine(pass ? "i18n PASS" : "i18n FAIL");
            return pass ? 0 : 1;
        }

        static int SelfTest()
        {
            string tmp = Path.Combine(Path.GetTempPath(), ".s44pk_selftest");
            Console.WriteLine("selftest work root: " + tmp);
            var eng = new CompressEngine();
            eng.PaksDir = tmp;
            eng.WorkRoot = tmp;
            eng.Line += delegate(string s) { Console.WriteLine(s); };
            eng.EnsureTool();
            if (!string.IsNullOrEmpty(eng.ToolError))
            {
                Console.Error.WriteLine("工具链解出失败: " + eng.ToolError);
                return 5;
            }

            string toolDir = Path.Combine(tmp, "u", "p", "t");
            string[] files = new[] {
                "UnrealPak.exe", "UnrealPak.version", "UnrealPak.modules",
                "UnrealPak-Core.dll", "UnrealPak-CoreUObject.dll", "UnrealPak-PakFile.dll",
                "UnrealPak-PakFileUtilities.dll", "UnrealPak-DerivedDataCache.dll", "UnrealPak-RSA.dll",
                "UnrealPak-SSL.dll", "UnrealPak-Projects.dll", "UnrealPak-Analytics.dll",
                "UnrealPak-BuildSettings.dll", "UnrealPak-Json.dll", "UnrealPak-TraceLog.dll"
            };
            int bad = 0;
            foreach (string f in files)
            {
                string p = Path.Combine(toolDir, f);
                bool ok = File.Exists(p) && new FileInfo(p).Length > 0;
                Console.WriteLine((ok ? "  OK  " : "  BAD ") + f + (ok ? ("  " + new FileInfo(p).Length + " B") : ""));
                if (!ok) bad++;
            }
            string ini = Path.Combine(tmp, "Engine", "Programs", "UnrealPak", "Saved", "Config", "Windows", "Engine.ini");
            bool iniOk = File.Exists(ini) && new FileInfo(ini).Length > 0;
            Console.WriteLine((iniOk ? "  OK  " : "  BAD ") + "Engine.ini");
            if (!iniOk) bad++;

            Console.WriteLine(bad == 0 ? "selftest PASS" : "selftest FAIL");
            return bad == 0 ? 0 : 5;
        }

        static string NextArg(string[] args, ref int i)
        {
            if (i + 1 < args.Length) { i++; return args[i]; }
            return null;
        }

        static int ParseInt(string s, int fallback)
        {
            int v;
            return int.TryParse(s, out v) ? v : fallback;
        }

        static bool ParseBool(string s, bool fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            s = s.Trim().ToLowerInvariant();
            if (s == "0" || s == "false" || s == "no" || s == "off") return false;
            if (s == "1" || s == "true" || s == "yes" || s == "on") return true;
            return fallback;
        }

        static void PrintHelp()
        {
            Console.WriteLine(AppName + " v" + AppVersion);
            Console.WriteLine("Squad 44 pak 重压工具（命令行）");
            Console.WriteLine();
            Console.WriteLine("用法:");
            Console.WriteLine("  S44_PakCompressor.exe /mode=compress [/dir=<目录>] [/jobs=2] [/backup=0|1]");
            Console.WriteLine("  S44_PakCompressor.exe /mode=compressrestore [/dir=<目录>]");
            Console.WriteLine("  S44_PakCompressor.exe /mode=selftest");
            Console.WriteLine();
            Console.WriteLine("参数:");
            Console.WriteLine("  /dir     游戏根目录 / PostScriptum / Content / Paks 任一层；省略则自动探测 Steam");
            Console.WriteLine("  /jobs    并行压缩数，默认 2；≥1.5GB 的大包始终串行");
            Console.WriteLine("  /backup  压缩前是否备份原 pak，默认 1（开）");
            Console.WriteLine("  /lang    UI 语言（本阶段仅记录，UI 完成后生效）");
            Console.WriteLine();
            Console.WriteLine("退出码: 0 成功 / 1 有失败 / 2 参数 / 3 找不到目录 / 4 游戏运行中 / 5 工具链异常");
        }
    }
}
