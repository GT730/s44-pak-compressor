// ============================================================================
// ResourceStore.cs - 读取追加在 exe 尾部的 CNPDATA2 资源段
//
// 与安装器 v5.0 的资源表 v2 完全同格式：
//   "CNPDATA2" + count(u32)
//   每项: nameLen(u32) + name(utf8) + stored(i64) + raw(i64) + data
//   stored < raw 表示 deflate 压缩，否则原样存储
//
// 单文件 exe 把 UnrealPak 工具链放在这个段里，运行时按名取出。
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;

namespace S44PakCompressor
{
    public static class ResourceStore
    {
        const string Magic = "CNPDATA2";

        static byte[] _exe;
        static readonly object _exeLock = new object();
        static readonly Dictionary<string, byte[]> _cache = new Dictionary<string, byte[]>(StringComparer.Ordinal);

        public static byte[] Get(string name)
        {
            lock (_cache)
            {
                byte[] hit;
                if (_cache.TryGetValue(name, out hit)) return hit;
            }

            byte[] exe = ExeBytes();
            byte[] magic = Encoding.ASCII.GetBytes(Magic);
            int m = FindLast(exe, magic);
            if (m < 0) throw new FileNotFoundException("resource table missing (CNPDATA2)");

            int off = m + magic.Length;
            if (off + 4 > exe.Length) throw new InvalidDataException("resource table truncated");
            int cnt = BitConverter.ToInt32(exe, off); off += 4;

            for (int i = 0; i < cnt; i++)
            {
                if (off + 4 > exe.Length) throw new InvalidDataException("resource table truncated");
                int nlen = BitConverter.ToInt32(exe, off); off += 4;
                if (nlen < 0 || off + nlen > exe.Length) throw new InvalidDataException("resource name out of range");
                string nm = Encoding.UTF8.GetString(exe, off, nlen); off += nlen;

                if (off + 16 > exe.Length) throw new InvalidDataException("resource header truncated");
                long stored = BitConverter.ToInt64(exe, off); off += 8;
                long raw = BitConverter.ToInt64(exe, off); off += 8;
                if (stored < 0 || raw < 0 || off + stored > exe.Length)
                    throw new InvalidDataException("resource payload out of range: " + nm);

                if (string.Equals(nm, name, StringComparison.Ordinal))
                {
                    byte[] data;
                    if (stored == raw)
                    {
                        data = new byte[stored];
                        Array.Copy(exe, off, data, 0, (int)stored);
                    }
                    else
                    {
                        using (var ms = new MemoryStream(exe, off, (int)stored, false))
                        using (var ds = new DeflateStream(ms, CompressionMode.Decompress))
                        using (var outMs = new MemoryStream((int)raw))
                        {
                            ds.CopyTo(outMs);
                            data = outMs.ToArray();
                        }
                    }
                    lock (_cache) { _cache[name] = data; }
                    return data;
                }
                off += (int)stored;
            }
            throw new FileNotFoundException("resource not found: " + name);
        }

        public static bool Has(string name)
        {
            try { Get(name); return true; }
            catch { return false; }
        }

        static byte[] ExeBytes()
        {
            if (_exe != null) return _exe;
            lock (_exeLock)
            {
                if (_exe == null)
                {
                    string path = Assembly.GetExecutingAssembly().Location;
                    if (string.IsNullOrEmpty(path)) path = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
                    _exe = File.ReadAllBytes(path);
                }
            }
            return _exe;
        }

        static int FindLast(byte[] arr, byte[] pat)
        {
            for (int i = arr.Length - pat.Length; i >= 0; i--)
            {
                bool ok = true;
                for (int j = 0; j < pat.Length; j++)
                {
                    if (arr[i + j] != pat[j]) { ok = false; break; }
                }
                if (ok) return i;
            }
            return -1;
        }
    }
}
