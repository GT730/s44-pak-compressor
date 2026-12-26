// ============================================================================
// WorkPaths.cs - 压缩工作区 / 备份目录 / 日志路径
//
// 与安装器 v5.0 保持一致：
//   · 工作区优先放盘根 <盘符:>\.s44c（前缀最短，给 pak 内超长路径留余量）
//   · 盘根不可写时退回 Paks 上一级的 .s44c
//   · 备份固定 Paks\_original_uncompressed
//   · 兼容旧版 .squad44_compress_work 与 Content\.s44c 并自动迁移
// ============================================================================
using System;
using System.IO;

namespace S44PakCompressor
{
    public static class WorkPaths
    {
        public const string WorkDirName = ".s44c";
        public const string LegacyWorkDirName = ".squad44_compress_work";
        public const string BackupDirName = "_original_uncompressed";

        /// <summary>压缩工作区。</summary>
        public static string WorkRoot(string paksDir)
        {
            if (string.IsNullOrEmpty(paksDir))
                return Path.Combine(Path.GetTempPath(), WorkDirName);

            string root = Path.GetPathRoot(paksDir);
            if (!string.IsNullOrEmpty(root))
            {
                string a = Path.Combine(root, WorkDirName);
                if (CanUseDir(a)) return a;
            }

            string parent = Path.GetDirectoryName(paksDir.TrimEnd('\\'));
            if (string.IsNullOrEmpty(parent)) parent = root;
            return Path.Combine(parent ?? "C:\\", WorkDirName);
        }

        /// <summary>旧版工作区位置（v5.0.1 之前），用于迁移检测。</summary>
        public static string LegacyWorkRoot(string paksDir)
        {
            try
            {
                if (!string.IsNullOrEmpty(paksDir))
                {
                    string parent = Path.GetDirectoryName(paksDir.TrimEnd('\\'));
                    if (!string.IsNullOrEmpty(parent))
                    {
                        string a = Path.Combine(parent, WorkDirName);
                        if (Directory.Exists(a)) return a;
                        string b = Path.Combine(parent, LegacyWorkDirName);
                        if (Directory.Exists(b)) return b;
                    }
                }
                string root = Path.GetPathRoot(paksDir ?? "C:\\");
                if (string.IsNullOrEmpty(root)) return null;
                return Path.Combine(root, LegacyWorkDirName);
            }
            catch { return null; }
        }

        /// <summary>把旧工作区搬到新位置；失败静默忽略。</summary>
        public static void Migrate(string paksDir)
        {
            try
            {
                if (string.IsNullOrEmpty(paksDir)) return;
                string neu = WorkRoot(paksDir);
                string old = LegacyWorkRoot(paksDir);
                if (string.IsNullOrEmpty(neu) || string.IsNullOrEmpty(old)) return;
                if (string.Equals(neu.TrimEnd('\\'), old.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return;
                if (!Directory.Exists(old)) return;

                // WorkRoot() 探测盘根可写时可能建出空目录，先清掉再搬
                if (Directory.Exists(neu))
                {
                    try
                    {
                        if (Directory.GetFileSystemEntries(neu).Length > 0) return;
                        Directory.Delete(neu, true);
                    }
                    catch { return; }
                }
                Directory.CreateDirectory(Path.GetDirectoryName(neu));
                Directory.Move(old, neu);
            }
            catch { }
        }

        /// <summary>压缩前备份目录。</summary>
        public static string BackupDir(string paksDir)
        {
            return Path.Combine(paksDir ?? "C:\\", BackupDirName);
        }

        /// <summary>压缩总日志：优先 exe 同目录，不可写则退到工作区 logs。</summary>
        public static string LogPath(string paksDir)
        {
            try
            {
                string dir = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
                string p = Path.Combine(dir, "s44packc.log");
                using (var fs = new FileStream(p, FileMode.Append, FileAccess.Write, FileShare.ReadWrite)) { }
                return p;
            }
            catch
            {
                try
                {
                    string d = Path.Combine(WorkRoot(paksDir), "logs");
                    Directory.CreateDirectory(d);
                    return Path.Combine(d, "run-" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".log");
                }
                catch { return null; }
            }
        }

        static bool CanUseDir(string dir)
        {
            try
            {
                if (Directory.Exists(dir)) return true;
                Directory.CreateDirectory(dir);
                return true;
            }
            catch { return false; }
        }
    }
}
