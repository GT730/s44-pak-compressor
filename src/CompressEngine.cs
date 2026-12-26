// ============================================================================
// CompressEngine.cs - Squad44 仓库压缩引擎 (v5.0)
//   流程: -Info -> -List -> -Extract -> resp -> -Create(Zlib) -> -Verify -> 备份/替换
//   跳过: pakchunk0 / 600optional / 998 / 999 / 已全压 / 索引加密 / 数据加密
//   v5.0: 空间预检硬拦截、残留清理、大包串行、可取消、完整日志、替换可回滚
// ============================================================================
using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading;

namespace S44PakCompressor
{
    public class PakItem
    {
        public string Name;         // pakchunk12-WindowsNoEditor.pak
        public long OrigSize;
        public string State = "pending";   // pending/working/done/failed/skipped
        public string Why = "";
        public long NewSize;
        public long Saved;
        public string Mount = "../../../";
    }

    public class CompressEngine
    {
        public string PaksDir;
        public string WorkRoot;      // <Paks 上级>\.s44c（名字短，给 pak 内超长路径留余量）
        public string BackupDir;     // X:\...\Paks\_original_uncompressed
        public bool WithBackup = true;
        public int Jobs = 2;
        public volatile bool Abort;
        public string RunLogPath;    // 全量运行日志（可空）
        public string ToolError = "";

        public event Action<string> Line;                 // 日志行
        public event Action<int, int, string> Tick;       // 完成数, 总数, 附加文案
        public event Action<int, string> Stage;           // 当前包进度(0-100), 阶段名

        const double EstRatio = 0.5;      // 经验压缩率(压缩后/原始)
        const double PeakFactor = 1.45;   // 单包峰值 ≈ 原大小 + 新包

        string ToolDir { get { return Path.Combine(WorkRoot, "u", "p", "t"); } }
        string UpExe { get { return Path.Combine(ToolDir, "UnrealPak.exe"); } }
        string StateFile { get { return Path.Combine(WorkRoot, "state.txt"); } }
        object _lock = new object();
        object _logLock = new object();
        Dictionary<string, PakItem> _items = new Dictionary<string, PakItem>();
        int _doneCnt; int _totalCnt;
        int _runDone, _runFail, _runSkip;
        long _runSaved;
        DateTime _runStart = DateTime.Now;

        // ---------- 工具内嵌资源解出 ----------
        public void EnsureTool()
        {
            ToolError = "";
            try { Directory.CreateDirectory(ToolDir); }
            catch (Exception ex) { ToolError += "建目录失败: " + ex.Message + "; "; return; }

            string[] files = new[] {
                "UnrealPak.exe", "UnrealPak.version", "UnrealPak.modules",
                "UnrealPak-Core.dll", "UnrealPak-CoreUObject.dll", "UnrealPak-PakFile.dll",
                "UnrealPak-PakFileUtilities.dll", "UnrealPak-DerivedDataCache.dll", "UnrealPak-RSA.dll",
                "UnrealPak-SSL.dll", "UnrealPak-Projects.dll", "UnrealPak-Analytics.dll",
                "UnrealPak-BuildSettings.dll", "UnrealPak-Json.dll", "UnrealPak-TraceLog.dll"
            };
            foreach (var f in files)
            {
                string dst = Path.Combine(ToolDir, f);
                try
                {
                    // 0 字节视为上次写坏，重写
                    if (File.Exists(dst) && new FileInfo(dst).Length > 0) continue;
                    File.WriteAllBytes(dst, ResourceStore.Get(f));
                }
                catch (Exception ex) { ToolError += f + ": " + ex.Message + "; "; }
            }
            try
            {
                string iniDir = Path.Combine(WorkRoot, "Engine", "Programs", "UnrealPak", "Saved", "Config", "Windows");
                Directory.CreateDirectory(iniDir);
                string ini = Path.Combine(iniDir, "Engine.ini");
                if (!File.Exists(ini) || new FileInfo(ini).Length == 0)
                    File.WriteAllText(ini, Encoding.UTF8.GetString(ResourceStore.Get("ddc_engine.ini")), new UTF8Encoding(false));
            }
            catch (Exception ex) { ToolError += "ddc_engine.ini: " + ex.Message + "; "; }
        }

        bool ToolReady
        {
            get
            {
                return File.Exists(UpExe) &&
                    File.Exists(Path.Combine(WorkRoot, "Engine", "Programs", "UnrealPak", "Saved", "Config", "Windows", "Engine.ini"));
            }
        }

        // ---------- 日志 ----------
        void Log(string s)
        {
            s = L.T(s);
            if (Line != null) { try { Line(s); } catch { } }
            if (string.IsNullOrEmpty(RunLogPath)) return;
            try
            {
                lock (_logLock)
                {
                    File.AppendAllText(RunLogPath, "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s + "\r\n", new UTF8Encoding(false));
                }
            }
            catch { }
        }

        void Text(string title, string body)
        {
            title = L.T(title);
            if (string.IsNullOrEmpty(RunLogPath) || string.IsNullOrEmpty(body)) return;
            try
            {
                lock (_logLock)
                {
                    File.AppendAllText(RunLogPath, "\r\n===== " + title + " =====\r\n" + body + "\r\n", new UTF8Encoding(false));
                }
            }
            catch { }
        }

        // ---------- 进程执行 ----------
        int TimeoutFor(long size, bool create)
        {
            double gb = size / 1073741824.0;
            // 解包: 最少 2h, 每 GB +30min;  压缩: 最少 4h, 每 GB +60min
            double ms = create ? (4.0 * 3600 + gb * 3600) * 1000.0
                               : (2.0 * 3600 + gb * 1800) * 1000.0;
            if (ms < 600000) ms = 600000;
            if (ms > int.MaxValue) ms = int.MaxValue;
            return (int)ms;
        }

        string RunProc(string args, string cwd, string logFile, int timeoutMs, Action<string> onLine = null)
        {
            var psi = new ProcessStartInfo(UpExe, args)
            {
                WorkingDirectory = cwd,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            var sb = new StringBuilder();
            using (var p = new Process { StartInfo = psi })
            {
                p.OutputDataReceived += (s, e) =>
                {
                    if (e.Data == null) return;
                    lock (sb) sb.AppendLine(e.Data);
                    if (onLine != null) { try { onLine(e.Data); } catch { } }
                };
                p.ErrorDataReceived += (s, e) =>
                {
                    if (e.Data == null) return;
                    lock (sb) sb.AppendLine(e.Data);
                    if (onLine != null) { try { onLine(e.Data); } catch { } }
                };
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                if (!p.WaitForExit(timeoutMs))
                {
                    try { p.Kill(); } catch { }
                    lock (sb) sb.AppendLine("Fatal error: timeout after " + timeoutMs + "ms (size-based limit)");
                }
                else
                {
                    // 补这一句，否则异步输出可能被截断（Verify 的 healthy 会丢）
                    try { p.WaitForExit(); } catch { }
                }
            }
            string outp;
            lock (sb) outp = sb.ToString();
            try
            {
                if (!string.IsNullOrEmpty(logFile)) File.WriteAllText(logFile, outp, new UTF8Encoding(false));
            }
            catch { }
            return outp;
        }

        bool HasError(string outp)
        {
            return outp.IndexOf("LogPakFile: Error", StringComparison.OrdinalIgnoreCase) >= 0
                || outp.IndexOf("Fatal error", StringComparison.OrdinalIgnoreCase) >= 0
                || outp.IndexOf("Critical error", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // ---------- 扫描 ----------
        public List<PakItem> ScanCandidates()
        {
            var list = new List<PakItem>();
            try
            {
                if (!Directory.Exists(PaksDir)) return list;
                foreach (var f in Directory.GetFiles(PaksDir, "pakchunk*.pak"))
                {
                    try { list.Add(new PakItem { Name = Path.GetFileName(f), OrigSize = new FileInfo(f).Length }); }
                    catch { }
                }
                list.Sort(delegate (PakItem a, PakItem b) { return b.OrigSize.CompareTo(a.OrigSize); });
            }
            catch { }
            return list;
        }

        static string SkipReason(string name)
        {
            if (name.Equals("pakchunk0-WindowsNoEditor.pak", StringComparison.OrdinalIgnoreCase))
                return "基础主包, 保持不动";
            if (name.StartsWith("pakchunk600optional", StringComparison.OrdinalIgnoreCase))
                return "可选包, 保持不动";
            if (name.Equals("pakchunk998-WindowsNoEditor.pak", StringComparison.OrdinalIgnoreCase))
                return "汉化字体包, 保持不动";
            if (name.Equals("pakchunk999-WindowsNoEditor.pak", StringComparison.OrdinalIgnoreCase))
                return "汉化补丁包, 保持不动";
            return null;
        }

        // ---------- 残留清理 ----------
        public long CleanupStale()
        {
            long freed = 0;
            try
            {
                string exRoot = Path.Combine(WorkRoot, "ex");
                if (Directory.Exists(exRoot))
                {
                    foreach (var d in Directory.GetDirectories(exRoot))
                    {
                        long sz = 0;
                        try { sz = DirSize(d); } catch { }
                        try { Directory.Delete(d, true); freed += sz; } catch { }
                    }
                }
            }
            catch { }
            try
            {
                foreach (var f in Directory.GetFiles(WorkRoot, "*.new.pak"))
                {
                    long sz = 0;
                    try { sz = new FileInfo(f).Length; } catch { }
                    try { File.Delete(f); freed += sz; } catch { }
                }
            }
            catch { }
            try
            {
                // 上次硬崩在替换中间时，.trash 里是原 pak，必须还回去
                foreach (var f in Directory.GetFiles(PaksDir, "*.pak.trash"))
                {
                    try
                    {
                        string orig = f.Substring(0, f.Length - 6);   // 去掉 .trash
                        if (!File.Exists(orig)) File.Move(f, orig);
                        else File.Delete(f);
                    }
                    catch { }
                }
            }
            catch { }
            try
            {
                string respRoot = Path.Combine(WorkRoot, "resp");
                if (Directory.Exists(respRoot))
                    foreach (var f in Directory.GetFiles(respRoot, "*.txt"))
                    { try { File.Delete(f); } catch { } }
            }
            catch { }
            return freed;
        }

        static long DirSize(string dir)
        {
            long n = 0;
            try
            {
                foreach (var f in Directory.GetFiles(dir)) { try { n += new FileInfo(f).Length; } catch { } }
                foreach (var d in Directory.GetDirectories(dir)) n += DirSize(d);
            }
            catch { }
            return n;
        }

        // 只统计上次残留占了多少（不删除），供预检把"能回收的空间"算进去
        public long StaleBytes()
        {
            long n = 0;
            try
            {
                string exRoot = Path.Combine(WorkRoot, "ex");
                if (Directory.Exists(exRoot))
                    foreach (var d in Directory.GetDirectories(exRoot)) { try { n += DirSize(d); } catch { } }
            }
            catch { }
            try
            {
                foreach (var f in Directory.GetFiles(WorkRoot, "*.new.pak"))
                { try { n += new FileInfo(f).Length; } catch { } }
            }
            catch { }
            return n;
        }

        long FreeBytes()
        {
            try
            {
                string root = Path.GetPathRoot(PaksDir ?? "C:\\");
                if (string.IsNullOrEmpty(root)) return -1;
                return new DriveInfo(root).AvailableFreeSpace;
            }
            catch { return -1; }   // 网络盘/无盘符不再抛异常炸掉整个流程
        }

        // ---------- 磁盘空间预检 ----------
        public bool DiskPlan(out string msg, out long needBytes)
        {
            needBytes = 0;
            if (_items.Count == 0) LoadState();

            long origTotal = 0;
            var eff = new List<PakItem>();
            foreach (var it in ScanCandidates())
            {
                if (SkipReason(it.Name) != null) continue;
                PakItem old;
                if (_items.TryGetValue(it.Name, out old) && old.State == "done") continue;   // 已压过不重复计
                origTotal += it.OrigSize;
                eff.Add(it);
            }
            eff.Sort(delegate (PakItem a, PakItem b) { return b.OrigSize.CompareTo(a.OrigSize); });

            long estNew = (long)(origTotal * EstRatio);
            int jobs = Jobs < 1 ? 1 : Jobs;
            int bigCnt = 0;
            for (int i = 0; i < eff.Count; i++) if (eff[i].OrigSize >= BigPakBytes) bigCnt++;
            int smallCnt = eff.Count - bigCnt;

            // 大包串行：峰值 = 最大包 +（第二大的不是大包时才叠加）
            long peak = 0;
            if (eff.Count > 0)
            {
                peak += (long)(eff[0].OrigSize * PeakFactor);
                if (eff.Count > 1 && eff[1].OrigSize < BigPakBytes)
                    peak += (long)(eff[1].OrigSize * PeakFactor);
            }
            long extra = WithBackup ? estNew : 0;      // 备份是 Move: 额外占用 = 压缩后总大小
            needBytes = extra + peak;

            long free = FreeBytes();
            long reclaim = StaleBytes();
            long freeEff = free < 0 ? -1 : free + reclaim;
            bool ok = freeEff < 0 || freeEff > needBytes;
            string freeTxt = free < 0 ? L.T("无法读取（网络盘？）")
                                      : (free / 1073741824.0).ToString("F1") + " GB";
            string reclaimTxt = reclaim > 0
                ? L.F("\n  · 其中 {0:F1} GB 是上次中断残留，开始时会自动清理", reclaim / 1073741824.0)
                : "";
            string planTxt = L.F("大包(≥1.5 GB) {0} 个串行处理，其余 {1} 个并行 {2} 路", bigCnt, smallCnt, jobs);

            msg = L.F(
                "待压缩 pak：{0} 个，原始 {1:F1} GB\n" +
                "压缩后预计：{2:F1} GB（按 {3:P0} 估）\n" +
                "处理方式：{4}\n\n" +
                "运行期间额外占用：\n" +
                "  · 备份保留（同盘移动）：{5:F1} GB{6}\n" +
                "  · 解包 + 重建峰值：{7:F1} GB\n" +
                "  · 合计需要空闲：{8:F1} GB\n\n" +
                "当前盘剩余：{9}{10}{11}",
                eff.Count, origTotal / 1073741824.0,
                estNew / 1073741824.0, EstRatio,
                planTxt,
                (extra / 1073741824.0), WithBackup ? "" : L.T("（未开启备份，不需要）"),
                peak / 1073741824.0,
                needBytes / 1073741824.0,
                freeTxt, reclaimTxt,
                ok ? "" : L.T("\n\n⚠ 空间不足：现在开跑会在中途失败，只压得完一部分。"));
            return ok;
        }

        // ---------- 准备 ----------
        public bool Prepare()
        {
            _runStart = DateTime.Now;
            EnsureTool();
            LoadState();
            long freed = CleanupStale();
            if (freed > 0)
                Log(L.F("清理上次中断残留：释放 {0:F1} GB", freed / 1073741824.0));
            if (!ToolReady)
            {
                Log(L.F("错误: 压缩工具未就绪（内嵌资源缺失或被拦截）。{0}", ToolError.Length > 0 ? L.F("原因: {0}", ToolError) : ""));
                return false;
            }
            if (ToolError.Length > 0) Log(L.F("提示: 部分工具文件解出异常 —— {0}", ToolError));
            return true;
        }

        // ---------- 单包处理 ----------
        void WorkItem(PakItem it, string exDir, string respFile, string logBase)
        {
            string pak = Path.Combine(PaksDir, it.Name);
            string newPak = Path.Combine(WorkRoot, it.Name + ".new.pak");

            string why = SkipReason(it.Name);
            if (why != null) { it.State = "skipped"; it.Why = why; Log(L.F("跳过 {0}（{1}）", it.Name, L.T(why))); return; }

            if (!File.Exists(pak)) { it.State = "failed"; it.Why = "pak 不存在"; return; }

            // -Info: 压缩状态 / 加密
            string info = RunProc("\"" + pak + "\" -Info", ToolDir, logBase + ".info.txt", 300000);

            bool anyCompressed = info.IndexOf("Zlib", StringComparison.OrdinalIgnoreCase) >= 0
                || info.IndexOf("Oodle", StringComparison.OrdinalIgnoreCase) >= 0
                || info.IndexOf("Gzip", StringComparison.OrdinalIgnoreCase) >= 0
                || info.IndexOf("Brotli", StringComparison.OrdinalIgnoreCase) >= 0
                || info.IndexOf("LZ4", StringComparison.OrdinalIgnoreCase) >= 0;

            // 方法表里有 None 说明仍有未压缩条目 -> 可压
            if (anyCompressed && !InfoHasNone(info))
            { it.State = "skipped"; it.Why = "已经完全压缩过"; Log(L.F("跳过 {0}（{1}）", it.Name, L.T("已经完全压缩过"))); return; }

            if (info.IndexOf("bEncryptedIndex: 1", StringComparison.OrdinalIgnoreCase) >= 0)
            { it.State = "skipped"; it.Why = "索引加密"; Log(L.F("跳过 {0}（{1}）", it.Name, L.T("索引加密"))); return; }

            int gi = info.IndexOf("EncryptionKeyGuid", StringComparison.OrdinalIgnoreCase);
            if (gi >= 0)
            {
                string tail = info.Substring(gi);
                tail = tail.Replace("EncryptionKeyGuid", "").TrimStart(':', ' ');
                string first = tail.Split('\r', '\n')[0].Trim();
                if (first != "00000000000000000000000000000000" && first != "0" && first != "")
                { it.State = "skipped"; it.Why = "数据加密"; Log(L.F("跳过 {0}（{1}）", it.Name, L.T("数据加密"))); return; }
            }

            if (Abort) { it.State = "pending"; it.Why = "已取消"; return; }

            string listOut = RunProc("\"" + pak + "\" -List", ToolDir, logBase + ".list.txt", 600000);

            int compTotal = 0, compNone = 0;
            foreach (var cl in listOut.Split('\n'))
            {
                int ci = cl.IndexOf("compression:", StringComparison.OrdinalIgnoreCase);
                if (ci < 0) continue;
                compTotal++;
                string cp = cl.Substring(ci + 12).Trim();
                if (cp.StartsWith("None", StringComparison.OrdinalIgnoreCase)) compNone++;
            }
            if (compTotal > 0 && compNone == 0)
            { it.State = "skipped"; it.Why = "条目全是压缩态"; Log(L.F("跳过 {0}（{1}）", it.Name, L.T("条目全是压缩态"))); return; }

            int mi = listOut.IndexOf("Mount point", StringComparison.OrdinalIgnoreCase);
            if (mi >= 0)
            {
                string ml = listOut.Substring(mi).Split('\r', '\n')[0];
                string mount = ml.Substring(ml.IndexOf("Mount point", StringComparison.OrdinalIgnoreCase) + 11).Trim();
                if (!string.IsNullOrEmpty(mount)) it.Mount = mount;
            }

            // 预检：解包路径 = 工作区前缀 + pak 内相对路径，>260 时 UnrealPak 会 "Unable to create file"
            int maxRel = 0;
            foreach (var ln in listOut.Split('\n'))
            {
                int q1 = ln.IndexOf('"');
                if (q1 < 0) continue;
                int q2 = ln.IndexOf('"', q1 + 1);
                if (q2 <= q1) continue;
                int len = q2 - q1 - 1;
                if (len > maxRel) maxRel = len;
            }
            int fullLen = exDir.Length + 1 + maxRel;
            if (fullLen > 255 && LongPathState() != 1)
            {
                it.State = "skipped";
                it.Why = L.F("包内路径过长({0}字符)，需开启 Windows 长路径支持", fullLen);
                Log(L.F("跳过 {0}（{1}）", it.Name, it.Why));
                return;
            }

            // 断点标记放 ex 目录的**同级**，避免被打进包里
            string doneFlag = exDir + ".done";
            bool resumed = false;
            if (File.Exists(doneFlag) && Directory.Exists(exDir))
            {
                try { resumed = Directory.GetFiles(exDir, "*", SearchOption.AllDirectories).Length > 0; }
                catch { resumed = false; }
            }

            if (resumed)
            {
                Log(L.F("复用上次解包结果 {0}（跳过解包）", it.Name));
            }
            else
            {
                if (Directory.Exists(exDir)) { try { Directory.Delete(exDir, true); } catch { } }
                if (File.Exists(doneFlag)) { try { File.Delete(doneFlag); } catch { } }

                Log(L.F("解包 {0}（{1} MB）", it.Name, it.OrigSize / 1048576));
                if (Stage != null) Stage(0, "解包");
                long pakTotal = it.OrigSize;
                string exOut = RunProc("\"" + pak + "\" -Extract \"" + exDir + "\"", ToolDir, logBase + ".extract.txt",
                                       TimeoutFor(it.OrigSize, false),
                                       delegate (string line)
                                       {
                                           // "Extracted "x" to "y" Offset 12345." —— 用源偏移算进度
                                           int oi = line.LastIndexOf("Offset ", StringComparison.Ordinal);
                                           if (oi < 0) return;
                                           long off;
                                           string num = line.Substring(oi + 7).Trim().TrimEnd('.');
                                           if (!long.TryParse(num, out off) || off <= 0) return;
                                           int pct = (int)(off * 100L / (pakTotal <= 0 ? 1L : pakTotal));
                                           if (pct > 99) pct = 99;
                                           var ev = Stage;
                                           if (ev != null) ev(pct, "解包");
                                       });
                if (HasError(exOut) || !Directory.Exists(exDir))
                { it.State = "failed"; it.Why = L.F("解包失败{0}", Brief(exOut)); return; }
                try { File.WriteAllText(doneFlag, DateTime.Now.ToString("s")); } catch { }
            }

            if (File.Exists(respFile)) { try { File.Delete(respFile); } catch { } }
            if (File.Exists(newPak)) { try { File.Delete(newPak); } catch { } }

            if (Abort) { it.State = "pending"; it.Why = "已取消"; return; }

            var sb = new StringBuilder();
            int cnt = 0;
            try
            {
                foreach (var f in Directory.GetFiles(exDir, "*", SearchOption.AllDirectories))
                {
                    string rel = Path.GetDirectoryName(f).Substring(exDir.Length).Replace('\\', '/') + "/" + Path.GetFileName(f);
                    rel = rel.TrimStart('/');
                    string full = f.Replace("\\", "/");
                    string dstpath = (it.Mount.TrimEnd('/') + "/" + rel).Replace("//", "/");
                    sb.AppendLine("\"" + full + "\" \"" + dstpath + "\"");
                    cnt++;
                }
                if (cnt == 0) { it.State = "failed"; it.Why = "解包为空"; return; }
                Directory.CreateDirectory(Path.GetDirectoryName(respFile));
                File.WriteAllText(respFile, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                // 生成清单这一步最容易静默失败：以前异常只进界面，日志里一片空白
                try { File.WriteAllText(logBase + ".error.txt", "生成清单失败\r\n" + ex, new UTF8Encoding(false)); } catch { }
                it.State = "failed"; it.Why = L.F("生成清单失败: {0}", ex.Message); return;
            }

            Log(L.F("压缩 {0}（{1} 文件）", it.Name, cnt));

            // -Create 阶段 UnrealPak 不打印任何进度，只能盯新包体积估算
            var stopFlag = new int[1];               // 并行跑时必须是局部变量，不能共用字段
            long estOut = (long)(it.OrigSize * 0.40);
            var watcher = new Thread(delegate ()
            {
                while (Thread.VolatileRead(ref stopFlag[0]) == 0)
                {
                    try
                    {
                        if (File.Exists(newPak))
                        {
                            long cur = new FileInfo(newPak).Length;
                            int pct = estOut <= 0 ? 0 : (int)(cur * 100L / estOut);
                            if (pct > 99) pct = 99;
                            if (pct < 1) pct = 1;
                            var ev = Stage;
                            if (ev != null) ev(pct, "压缩");
                        }
                    }
                    catch { }
                    Thread.Sleep(800);
                }
            });
            watcher.IsBackground = true;
            watcher.Start();

            string crOut;
            try
            {
                crOut = RunProc("\"" + newPak + "\" -Create=\"" + respFile + "\" -compress -compressionformats=Zlib -blocksize=65536",
                                ToolDir, logBase + ".create.txt", TimeoutFor(it.OrigSize, true));
            }
            finally { Thread.VolatileWrite(ref stopFlag[0], 1); }
            if (HasError(crOut) || !File.Exists(newPak) || new FileInfo(newPak).Length < 1024)
            { it.State = "failed"; it.Why = L.F("压缩失败{0}", Brief(crOut)); return; }

            string tOut = RunProc("\"" + newPak + "\" -Verify", ToolDir, logBase + ".verify.txt",
                                  (int)Math.Max(600000, TimeoutFor(it.OrigSize, false) / 2));
            if (HasError(tOut) || tOut.IndexOf("healthy", StringComparison.OrdinalIgnoreCase) < 0)
            { it.State = "failed"; it.Why = "新包校验失败"; return; }

            long newLen = new FileInfo(newPak).Length;
            if (newLen >= it.OrigSize)
            { it.State = "failed"; it.Why = "压缩未变小(放弃替换)"; return; }

            if (Abort) { it.State = "pending"; it.Why = "已取消"; return; }

            // 关备份也不先删原包：改名 .trash 兜底，换入成功才删，失败可回滚
            string trash = null;
            string bakFile = null;
            bool movedOut = false;
            try
            {
                if (WithBackup)
                {
                    Directory.CreateDirectory(BackupDir);
                    bakFile = Path.Combine(BackupDir, it.Name);
                    if (File.Exists(bakFile)) File.Delete(bakFile);
                    File.Move(pak, bakFile);
                    movedOut = true;
                }
                else
                {
                    trash = pak + ".trash";
                    if (File.Exists(trash)) File.Delete(trash);
                    File.Move(pak, trash);
                    movedOut = true;
                }
                File.Move(newPak, pak);
                if (trash != null) { try { File.Delete(trash); } catch { } }
            }
            catch (Exception ex)
            {
                try
                {
                    if (movedOut && !File.Exists(pak))
                    {
                        if (WithBackup && bakFile != null && File.Exists(bakFile)) File.Move(bakFile, pak);
                        else if (trash != null && File.Exists(trash)) File.Move(trash, pak);
                    }
                }
                catch { }
                it.State = "failed"; it.Why = L.F("替换失败: {0}", ex.Message); return;
            }

            it.NewSize = newLen;
            it.Saved = it.OrigSize - newLen;
            it.State = "done";
            SaveState();
            Log(L.F("完成 {0}：{1:F0} MB -> {2:F0} MB，省 {3:F0} MB（{4:P0}）",
                it.Name, it.OrigSize / 1048576.0, newLen / 1048576.0, it.Saved / 1048576.0,
                it.OrigSize == 0 ? 0 : (double)it.Saved / it.OrigSize));
        }

        // 解包目录用短名：pakchunk60-WindowsNoEditor.pak -> c60
        // 目的：给 pak 内部的超长路径腾出 MAX_PATH(260) 的余量
        public static string ShortTag(string pakName)
        {
            try
            {
                string s = pakName ?? "";
                int i = s.IndexOf("pakchunk", StringComparison.OrdinalIgnoreCase);
                if (i >= 0) s = s.Substring(i + 8);
                int j = s.IndexOf('-');
                if (j > 0) s = s.Substring(0, j);
                s = s.Trim();
                return s.Length == 0 ? "x" : ("c" + s);
            }
            catch { return "x"; }
        }

        // Windows 长路径开关（0/未设置 = 关闭，路径 >260 时 UnrealPak 会 Unable to create file）
        public static int LongPathState()
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\FileSystem"))
                {
                    if (k == null) return 0;
                    var v = k.GetValue("LongPathsEnabled");
                    return v == null ? 0 : Convert.ToInt32(v);
                }
            }
            catch { return 0; }
        }

        static string Brief(string outp)
        {
            if (string.IsNullOrEmpty(outp)) return "";
            string t = outp.Replace("\r", "").Replace("\n", " ");
            int i = t.IndexOf("Fatal error", StringComparison.OrdinalIgnoreCase);
            if (i < 0) i = t.IndexOf("LogPakFile: Error", StringComparison.OrdinalIgnoreCase);
            if (i < 0) return "";
            string s = t.Substring(i, Math.Min(120, t.Length - i));
            return "（" + s.Trim() + "）";
        }

        // 压缩方法表里是否还有 None（= 仍有未压缩条目）
        static bool InfoHasNone(string info)
        {
            int i = info.IndexOf("CompressionMethods", StringComparison.OrdinalIgnoreCase);
            if (i < 0) return false;
            int j = info.IndexOf("Unreal pak executed", i, StringComparison.OrdinalIgnoreCase);
            string seg = j > i ? info.Substring(i, j - i) : info.Substring(i);
            return seg.IndexOf("None", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // ---------- 主流程 ----------
        const long BigPakBytes = 1610612736;   // ≥1.5 GB 的包串行跑，避免两个巨包互抢磁盘

        // 旧版解包目录用 pak 全名（pakchunk60-WindowsNoEditor.pak），新版改短名（c60）；
        // 旧目录新版不会再读，放后台删，避免 10 GB 级残留一直占着
        void CleanupLegacyEx()
        {
            try
            {
                string exRoot = Path.Combine(WorkRoot, "ex");
                if (!Directory.Exists(exRoot)) return;
                var olds = Directory.GetDirectories(exRoot, "pakchunk*.pak");
                if (olds.Length == 0) return;
                var t = new Thread(delegate ()
                {
                    foreach (var d in olds)
                    {
                        try { Directory.Delete(d, true); Log(L.F("已清理旧版解包残留 {0}", Path.GetFileName(d))); }
                        catch { }
                    }
                });
                t.IsBackground = true;
                t.Start();
            }
            catch { }
        }

        public void RunSync()
        {
            if (!Prepare())
            {
                if (Tick != null) Tick(0, 0, L.T("压缩工具未就绪"));
                return;
            }
            CleanupLegacyEx();

            var pending = new List<PakItem>();
            foreach (var it in ScanCandidates())
                if (!_items.ContainsKey(it.Name)) _items[it.Name] = it;

            foreach (var kv in _items)
            {
                var it = kv.Value;
                string pakPath = Path.Combine(PaksDir, it.Name);
                // 只刷新未完成项；done 的保留 state 里的原始大小
                if (it.State != "done" && File.Exists(pakPath)) it.OrigSize = new FileInfo(pakPath).Length;
                if (it.State == "pending" || it.State == "failed") pending.Add(it);
                else if (it.State == "skipped") _runSkip++;
            }
            // 降序：中断时先把最费空间的包啃掉，省得最多
            pending.Sort(delegate (PakItem a, PakItem b) { return b.OrigSize.CompareTo(a.OrigSize); });

            _totalCnt = pending.Count;
            _doneCnt = 0;
            _runDone = 0; _runFail = 0; _runSaved = 0;

            if (_totalCnt == 0)
            {
                Log("没有需要压缩的 pak（全部已完成或已跳过）。");
                if (Tick != null) Tick(0, 0, L.T("没有待压缩项"));
                Text("压缩汇总", BuildSummary());
                return;
            }

            int jobs = Jobs < 1 ? 1 : Jobs;
            var big = new List<PakItem>();
            var small = new List<PakItem>();
            foreach (var it in pending)
            {
                if (it.OrigSize >= BigPakBytes) big.Add(it);
                else small.Add(it);
            }

            Log(L.F("共 {0} 个待压：大包(≥1.5 GB) {1} 个串行，其余 {2} 个并行 {3} 路。日志: {4}",
                _totalCnt, big.Count, small.Count, jobs, RunLogPath ?? L.T("(未启用)")));
            if (LongPathState() != 1)
                Log("提示：Windows 长路径支持未开启，包内路径超过 260 字符的 pak 会被跳过。需要的话用管理员 CMD 执行：reg add \"HKLM\\SYSTEM\\CurrentControlSet\\Control\\FileSystem\" /v LongPathsEnabled /t REG_DWORD /d 1 /f，然后重启。");

            // 先小后大：小包几分钟就出结果，用户能马上看到节省；10 GB 级大包放最后，不挡视线
            if (small.Count > 0) RunBatch(small, jobs);
            if (!Abort && big.Count > 0) RunBatch(big, 1);

            if (Abort) Log("已取消：剩余 pak 未处理（下次打开可继续，state.txt 已记录进度）。");
            TotalSavedBytes = _runSaved;
            DoneCount = _runDone;
            FailedCount = _runFail;
            SkippedCount = _runSkip;
            string span = L.F("{0:F1} 分钟", (DateTime.Now - _runStart).TotalMinutes);
            Log(L.F("全部完成（耗时 {0}）：成功 {1}，失败 {2}，跳过 {3}，本次节省 {4:F2} GB。",
                span, _runDone, _runFail, _runSkip, _runSaved / 1073741824.0));
            Text("压缩汇总", BuildSummary());
        }

        // 一批 pak 用指定并行度跑完（大包批传 1，其余批传 Jobs）
        void RunBatch(List<PakItem> items, int jobs)
        {
            if (items == null || items.Count == 0) return;
            if (jobs < 1) jobs = 1;
            var pool = new Queue<PakItem>(items);
            var threads = new List<Thread>();
            for (int i = 0; i < jobs; i++)
            {
                var t = new Thread(delegate ()
                {
                    while (!Abort)
                    {
                        PakItem it;
                        lock (_lock)
                        {
                            if (pool.Count == 0) break;
                            it = pool.Dequeue();
                            it.State = "working";
                        }
                        string tag = it.Name;
                        // 解包目录必须短：pak 内部的深层路径 + 长前缀会撞 Windows 260 上限
                        string exDir = Path.Combine(WorkRoot, "ex", ShortTag(it.Name));
                        Directory.CreateDirectory(Path.Combine(WorkRoot, "ex"));
                        string respFile = Path.Combine(WorkRoot, "resp", tag + ".txt");
                        Directory.CreateDirectory(Path.Combine(WorkRoot, "resp"));
                        string logBase = Path.Combine(WorkRoot, "logs", tag);
                        Directory.CreateDirectory(Path.Combine(WorkRoot, "logs"));
                        try
                        {
                            WorkItem(it, exDir, respFile, logBase);
                        }
                        catch (Exception ex)
                        {
                            it.State = "failed"; it.Why = L.F("异常: {0}", ex.Message);
                            try { File.WriteAllText(logBase + ".error.txt", it.Name + "\r\n" + ex, new UTF8Encoding(false)); } catch { }
                        }
                        // 只有成功才清解包目录与断点标记；取消/失败保留，下次可续跑
                        if (it.State == "done")
                        {
                            if (Directory.Exists(exDir)) { try { Directory.Delete(exDir, true); } catch { } }
                            string df = Path.Combine(WorkRoot, "ex", it.Name + ".done");
                            if (File.Exists(df)) { try { File.Delete(df); } catch { } }
                        }
                        if (File.Exists(respFile)) { try { File.Delete(respFile); } catch { } }
                        lock (_lock)
                        {
                            if (it.State == "done") { _runDone++; _runSaved += it.Saved; TotalSavedBytes = _runSaved; }
                            else if (it.State == "skipped") _runSkip++;
                            else if (it.State == "pending") { /* 取消, 不计入 */ }
                            else _runFail++;
                            _doneCnt++;
                            SaveState();
                            string tail;
                            if (it.State == "done") tail = L.F("✓ {0} 省 {1} MB", it.Name, it.Saved / 1048576);
                            else if (it.State == "pending") tail = L.F("⏸ {0} 已取消", it.Name);
                            else tail = L.F("✗ {0} {1}", it.Name, L.T(it.Why));
                            if (Tick != null) Tick(_doneCnt, _totalCnt, tail);
                            // 失败/取消原因必须落盘，否则界面一闪而过，日志里查不到
                            Log(tail);
                        }
                    }
                });
                t.IsBackground = true;
                t.Start();
                threads.Add(t);
            }
            foreach (var t in threads) t.Join();
        }

        public long TotalSavedBytes { get; private set; }
        public int DoneCount { get; private set; }
        public int FailedCount { get; private set; }
        public int SkippedCount { get; private set; }

        // ---------- 汇总 ----------
        public string BuildSummary()
        {
            long doneOrig = 0, doneNew = 0;
            int doneAll = 0, failAll = 0, skipAll = 0;
            var failed = new List<string>();
            var skipped = new List<string>();
            foreach (var it in _items.Values)
            {
                if (it.State == "done") { doneAll++; doneOrig += it.OrigSize; doneNew += it.NewSize; }
                else if (it.State == "failed") { failAll++; failed.Add(it.Name + " —— " + L.T(it.Why)); }
                else if (it.State == "skipped") { skipAll++; skipped.Add(it.Name + " —— " + L.T(it.Why)); }
            }
            var sb = new StringBuilder();
            sb.AppendLine(L.F("时间: {0}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
            sb.AppendLine(L.F("本次: 成功 {0} / 失败 {1} / 跳过 {2}，本次节省 {3:F2} GB",
                _runDone, _runFail, _runSkip, _runSaved / 1073741824.0));
            sb.AppendLine(L.F("累计(含历史): 已压缩 {0} 个包，{1:F2} GB -> {2:F2} GB，共省 {3:F2} GB",
                doneAll, doneOrig / 1073741824.0, doneNew / 1073741824.0, (doneOrig - doneNew) / 1073741824.0));
            sb.AppendLine(L.F("未处理: 失败 {0} 个，跳过 {1} 个", failAll, skipAll));
            if (failed.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine(L.T("失败清单（可重跑续压）:"));
                for (int i = 0; i < failed.Count && i < 15; i++) sb.AppendLine("  ✗ " + failed[i]);
                if (failed.Count > 15) sb.AppendLine(L.F("  … 其余 {0} 条见日志", failed.Count - 15));
            }
            if (skipped.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine(L.T("跳过清单:"));
                for (int i = 0; i < skipped.Count && i < 12; i++) sb.AppendLine("  · " + skipped[i]);
                if (skipped.Count > 12) sb.AppendLine(L.F("  … 其余 {0} 条见日志", skipped.Count - 12));
            }
            bool pathSkipped = false;
            foreach (var it in _items.Values)
                if (it.Why != null && it.Why.IndexOf("路径过长", StringComparison.Ordinal) >= 0) { pathSkipped = true; break; }
            if (pathSkipped && LongPathState() != 1)
            {
                sb.AppendLine();
                sb.AppendLine(L.T("提示: 想压这类包，用「管理员」命令提示符执行下面一行，重启后再点开始："));
                sb.AppendLine("reg add \"HKLM\\SYSTEM\\CurrentControlSet\\Control\\FileSystem\" /v LongPathsEnabled /t REG_DWORD /d 1 /f");
            }

            sb.AppendLine();
            sb.AppendLine(L.F("日志: {0}", RunLogPath ?? L.T("(未启用)")));
            sb.AppendLine(L.F("逐包明细: {0}", Path.Combine(WorkRoot, "logs")));
            return sb.ToString();
        }

        // ---------- 还原 ----------
        public int RestoreCount()
        {
            if (!Directory.Exists(BackupDir)) return 0;
            return Directory.GetFiles(BackupDir, "*.pak").Length;
        }

        public void RestoreSync()
        {
            if (!Directory.Exists(BackupDir))
            {
                Log("没有找到备份目录。");
                return;
            }
            var files = Directory.GetFiles(BackupDir, "*.pak");
            Log(L.F("找到 {0} 个备份, 开始还原。", files.Length));
            foreach (var bak in files)
            {
                string name = Path.GetFileName(bak);
                string cur = Path.Combine(PaksDir, name);
                try
                {
                    if (File.Exists(cur)) File.Delete(cur);
                    File.Move(bak, cur);
                    Log(L.F("还原 {0}", name));
                }
                catch (Exception ex)
                { Log(L.F("还原失败 {0}: {1}", name, ex.Message)); }
            }
            Log("还原完成。提示: 若仍异常可通过 Steam 验证游戏文件完整性恢复原始状态。");
            try
            {
                if (Directory.Exists(BackupDir) && Directory.GetFiles(BackupDir, "*.pak").Length == 0)
                    Directory.Delete(BackupDir, true);
            }
            catch { }
            try { File.Delete(StateFile); } catch { }
            _items.Clear();
            TotalSavedBytes = 0;
        }

        // ---------- state ----------
        // v2 格式: done 段为  name|原始大小|压缩后大小 ；兼容 v1（只有 name）
        void LoadState()
        {
            _items.Clear();
            if (!File.Exists(StateFile)) return;
            try
            {
                string section = "";
                foreach (var raw in File.ReadAllLines(StateFile, Encoding.UTF8))
                {
                    string l = raw.Trim();
                    if (l == "") continue;
                    if (l == "[done]") { section = "done"; continue; }
                    if (l == "[failed]") { section = "failed"; continue; }
                    if (l == "[skipped]") { section = "skipped"; continue; }
                    if (l.StartsWith("#")) continue;
                    if (section == "")
                    {
                        // 备份开关以界面为准，不被 state 覆盖
                        continue;
                    }
                    var parts = l.Split('|');
                    string name = parts[0].Trim();
                    var it = new PakItem { Name = name };
                    if (section == "done")
                    {
                        it.State = "done";
                        if (parts.Length >= 3)
                        {
                            long o, n;
                            if (long.TryParse(parts[1].Trim(), out o)) it.OrigSize = o;
                            if (long.TryParse(parts[2].Trim(), out n)) it.NewSize = n;
                            it.Saved = it.OrigSize - it.NewSize;
                        }
                    }
                    else if (section == "failed")
                    {
                        it.State = "failed";
                        it.Why = parts.Length > 1 ? parts[1] : "失败";
                    }
                    else if (section == "skipped")
                    {
                        it.State = "skipped";
                        it.Why = parts.Length > 1 ? parts[1] : "跳过";
                    }
                    _items[name] = it;
                }
            }
            catch { }
        }

        void SaveState()
        {
            lock (_lock)
            {
                try
                {
                    var sb = new StringBuilder();
                    sb.AppendLine("# Squad44 Compression state v2");
                    sb.AppendLine("withbackup=" + (WithBackup ? "1" : "0"));
                    sb.AppendLine("[done]");
                    foreach (var it in _items.Values)
                        if (it.State == "done") sb.AppendLine(it.Name + "|" + it.OrigSize + "|" + it.NewSize);
                    sb.AppendLine("[failed]");
                    foreach (var it in _items.Values)
                        if (it.State == "failed") sb.AppendLine(it.Name + "|" + it.Why);
                    sb.AppendLine("[skipped]");
                    foreach (var it in _items.Values)
                        if (it.State == "skipped") sb.AppendLine(it.Name + "|" + it.Why);
                    Directory.CreateDirectory(WorkRoot);
                    File.WriteAllText(StateFile, sb.ToString(), new UTF8Encoding(false));
                }
                catch { }
            }
        }
    }
}
