// ============================================================================
// MainForm.cs - 主界面（Win11 风格，Win10 降级）
// ============================================================================
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace S44PakCompressor
{
    public class MainForm : Form
    {
        public static string ForceLang;
        string _paksDir;
        CompressEngine _eng;
        Thread _worker;

        TitleBar _bar;
        Label _lblTitle, _lblVer, _lblPathCap, _lblStatus, _lblStage, _lblDetail;
        TextBox _txtPath, _txtLog;
        FlatButton _btnPick, _btnOpen, _btnStart, _btnCancel, _btnRestore, _btnMin, _btnClose;
        FlatCheck _chkBackup;
        FlatCombo _cmbLang;
        ProgressBarEx _progress;
        CardPanel _cardPath, _cardLog;

        public MainForm()
        {
            Theme.Init();
            Settings.Load();
            L.SetLang(!string.IsNullOrEmpty(ForceLang) ? ForceLang
                : (string.IsNullOrEmpty(Settings.Language) ? L.DetectSystem() : Settings.Language));

            Text = L.T("S44 仓库压缩器");
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(820, 560);
            MinimumSize = new Size(760, 560);
            BackColor = Theme.Bg;
            AutoScaleMode = AutoScaleMode.Dpi;
            KeyPreview = true;
            DoubleBuffered = true;

            BuildUi();
            _cmbLang.SelectedIndex = Math.Max(0, Array.IndexOf(L.Codes, L.Current));
            _cmbLang.SelectedIndexChanged += delegate { OnLanguageChanged(); };
            ApplyLanguage();
            DetectGame();
            RefreshRestore();
        }

        // ---------------- 布局 ----------------
        void BuildUi()
        {
            _bar = new TitleBar();
            _bar.Bounds = new Rectangle(0, 0, 820, 48);
            _bar.BackColor = Theme.Bg;
            _bar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_bar);

            _lblTitle = new Label();
            _lblTitle.Font = Theme.FB(11f);
            _lblTitle.ForeColor = Theme.Text;
            _lblTitle.AutoSize = true;
            _lblTitle.Location = new Point(20, 13);
            _bar.Controls.Add(_lblTitle);

            _lblVer = new Label();
            _lblVer.Font = Theme.F(8.5f);
            _lblVer.ForeColor = Theme.Sub;
            _lblVer.AutoSize = true;
            _lblVer.Location = new Point(20, 536);
            Controls.Add(_lblVer);

            _cmbLang = new FlatCombo();
            _cmbLang.Font = Theme.F(9f);
            _cmbLang.Bounds = new Rectangle(560, 10, 170, 28);
            _cmbLang.SetItems(L.NativeNames);
            _bar.Controls.Add(_cmbLang);

            _btnMin = MakeBarButton("—", 736, 10);
            _btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };
            _btnClose = MakeBarButton("✕", 768, 10);
            _btnClose.Click += delegate { Close(); };

            _cardPath = new CardPanel();
            _cardPath.Bounds = new Rectangle(20, 60, 780, 88);
            _cardPath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_cardPath);

            _lblPathCap = new Label();
            _lblPathCap.Font = Theme.F(9f);
            _lblPathCap.ForeColor = Theme.Sub;
            _lblPathCap.AutoSize = true;
            _lblPathCap.Location = new Point(16, 10);
            _cardPath.Controls.Add(_lblPathCap);

            _txtPath = new TextBox();
            _txtPath.BorderStyle = BorderStyle.None;
            _txtPath.ReadOnly = true;
            _txtPath.Font = Theme.F(9.5f);
            _txtPath.BackColor = Theme.Card;
            _txtPath.ForeColor = Theme.Text;
            _txtPath.Bounds = new Rectangle(16, 36, 580, 24);
            _txtPath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _cardPath.Controls.Add(_txtPath);

            _btnPick = new FlatButton();
            _btnPick.Bounds = new Rectangle(620, 28, 140, 34);
            _btnPick.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnPick.Click += delegate { PickFolder(); };
            _cardPath.Controls.Add(_btnPick);

            _lblStatus = new Label();
            _lblStatus.Font = Theme.F(9f);
            _lblStatus.ForeColor = Theme.Sub;
            _lblStatus.AutoSize = true;
            _lblStatus.Location = new Point(20, 158);
            Controls.Add(_lblStatus);

            _chkBackup = new FlatCheck();
            _chkBackup.Font = Theme.F(9f);
            _chkBackup.Bounds = new Rectangle(20, 182, 500, 24);
            _chkBackup.Checked = Settings.Backup;
            _chkBackup.CheckedChanged += delegate { Settings.Backup = _chkBackup.Checked; Settings.Save(); };
            Controls.Add(_chkBackup);

            _btnStart = new FlatButton();
            _btnStart.Accent = true;
            _btnStart.Bounds = new Rectangle(20, 216, 180, 42);
            _btnStart.Font = Theme.FB(9f);
            _btnStart.Click += delegate { StartCompress(); };
            Controls.Add(_btnStart);

            _btnCancel = new FlatButton();
            _btnCancel.Bounds = new Rectangle(210, 216, 105, 42);
            _btnCancel.Enabled = false;
            _btnCancel.Click += delegate { CancelCompress(); };
            Controls.Add(_btnCancel);

            _btnRestore = new FlatButton();
            _btnRestore.Bounds = new Rectangle(325, 216, 130, 42);
            _btnRestore.Click += delegate { RestoreCompress(); };
            Controls.Add(_btnRestore);

            _btnOpen = new FlatButton();
            _btnOpen.Bounds = new Rectangle(465, 216, 130, 42);
            _btnOpen.Click += delegate
            {
                try { if (!string.IsNullOrEmpty(_paksDir)) Process.Start("explorer.exe", _paksDir); } catch { }
            };
            Controls.Add(_btnOpen);

            _progress = new ProgressBarEx();
            _progress.Bounds = new Rectangle(20, 272, 780, 8);
            _progress.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_progress);

            _lblStage = new Label();
            _lblStage.Font = Theme.FB(9f);
            _lblStage.ForeColor = Theme.Text;
            _lblStage.AutoSize = true;
            _lblStage.Location = new Point(20, 286);
            Controls.Add(_lblStage);

            _lblDetail = new Label();
            _lblDetail.Font = Theme.F(9f);
            _lblDetail.ForeColor = Theme.Sub;
            _lblDetail.AutoSize = false;
            _lblDetail.Bounds = new Rectangle(20, 306, 780, 18);
            _lblDetail.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_lblDetail);

            _cardLog = new CardPanel();
            _cardLog.Bounds = new Rectangle(20, 330, 780, 190);
            _cardLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_cardLog);

            _txtLog = new TextBox();
            _txtLog.Multiline = true;
            _txtLog.ReadOnly = true;
            _txtLog.ScrollBars = ScrollBars.Vertical;
            _txtLog.BorderStyle = BorderStyle.None;
            _txtLog.BackColor = Theme.LogBg;
            _txtLog.ForeColor = Theme.Text;
            _txtLog.Font = new Font("Consolas", 9f);
            _txtLog.Bounds = new Rectangle(12, 12, 756, 164);
            _txtLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _cardLog.Controls.Add(_txtLog);
        }

        FlatButton MakeBarButton(string glyph, int x, int y)
        {
            var b = new FlatButton();
            b.Text = glyph;
            b.Font = Theme.F(10f);
            b.Bounds = new Rectangle(x, y, 30, 28);
            b.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _bar.Controls.Add(b);
            return b;
        }

        // ---------------- 语言 ----------------
        void OnLanguageChanged()
        {
            int i = _cmbLang.SelectedIndex;
            if (i < 0 || i >= L.Codes.Length) return;
            L.SetLang(L.Codes[i]);
            Settings.Language = L.Codes[i];
            Settings.Save();
            ApplyLanguage();
            DetectGame();
        }

        /// <summary>供外部（测试/命令行）切换语言，效果与手动选择一致。</summary>
        public void SetLanguage(string code)
        {
            int i = Array.IndexOf(L.Codes, L.Normalize(code));
            if (i < 0) i = 1;
            if (_cmbLang.SelectedIndex == i) { L.SetLang(L.Codes[i]); ApplyLanguage(); }
            else _cmbLang.SelectedIndex = i;
        }

        void ApplyLanguage()
        {
            Text = L.T("S44 仓库压缩器");
            _lblTitle.Text = L.T("S44 仓库压缩器");
            _lblVer.Text = L.F("版本 {0}", Program.AppVersion) + "  ·  By GT730";
            _lblPathCap.Text = L.T("游戏目录");
            _btnPick.Text = L.T("选择目录");
            _btnOpen.Text = L.T("打开目录");
            _chkBackup.Text = L.T("备份原 pak（建议开启）");
            _btnStart.Text = L.T("开始压缩");
            _btnCancel.Text = L.T("取消");
            _btnRestore.Text = L.T("还原压缩");
            _lblStage.Text = L.T("就绪");
            _lblDetail.Text = "";
        }

        // ---------------- 游戏目录 ----------------
        void DetectGame()
        {
            string dir = GameLocator.FindPaksDir(string.IsNullOrEmpty(Settings.LastDir) ? null : Settings.LastDir);
            if (dir == null) dir = GameLocator.FindPaksDir(null);
            SetPaksDir(dir);
        }

        void SetPaksDir(string dir)
        {
            _paksDir = dir;
            _txtPath.Text = dir ?? "";
            RefreshStatus();
            RefreshRestore();
        }

        void RefreshStatus()
        {
            if (string.IsNullOrEmpty(_paksDir) || !Directory.Exists(_paksDir))
            {
                _lblStatus.Text = L.T("未找到 Squad 44，请点「选择目录」");
                _lblStatus.ForeColor = Color.IndianRed;
                _btnStart.Enabled = false;
                return;
            }
            int n = 0;
            try { n = Directory.GetFiles(_paksDir, "pakchunk*.pak").Length; } catch { }
            _lblStatus.Text = L.F("已找到游戏目录，共 {0} 个 pak", n);
            _lblStatus.ForeColor = Theme.Sub;
            _btnStart.Enabled = _worker == null;
        }

        void PickFolder()
        {
            using (var d = new FolderBrowserDialog())
            {
                d.Description = L.T("请选择 Squad 44 游戏目录（游戏根 / PostScriptum / Content / Paks 任一层）");
                d.ShowNewFolderButton = false;
                if (!string.IsNullOrEmpty(_paksDir)) d.SelectedPath = _paksDir;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string norm = GameLocator.NormalizeToPaks(d.SelectedPath);
                if (norm == null)
                {
                    MessageBox.Show(this, L.T("该目录不是有效的 Squad 44 路径。"), L.T("目录不正确"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                Settings.LastDir = norm;
                Settings.Save();
                SetPaksDir(norm);
            }
        }

        void RefreshRestore()
        {
            bool ok = !string.IsNullOrEmpty(_paksDir) && Directory.Exists(_paksDir);
            int n = 0;
            if (ok)
            {
                string b = WorkPaths.BackupDir(_paksDir);
                try { if (Directory.Exists(b)) n = Directory.GetFiles(b, "*.pak").Length; }
                catch { }
            }
            _btnRestore.Enabled = ok && n > 0 && _worker == null;
            _btnOpen.Enabled = ok;
        }

        // ---------------- 压缩 ----------------
        void StartCompress()
        {
            if (_worker != null) return;
            if (string.IsNullOrEmpty(_paksDir) || !Directory.Exists(_paksDir))
            {
                MessageBox.Show(this, L.T("未找到 Squad 44，请点「选择目录」"), L.T("提示"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (GameLocator.IsGameRunning())
            {
                MessageBox.Show(this, L.T("检测到游戏正在运行，请先退出游戏。"), L.T("游戏运行中"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var eng = new CompressEngine();
            eng.PaksDir = _paksDir;
            eng.WorkRoot = WorkPaths.WorkRoot(_paksDir);
            eng.BackupDir = WorkPaths.BackupDir(_paksDir);
            eng.WithBackup = _chkBackup.Checked;
            eng.Jobs = 2;
            eng.RunLogPath = WorkPaths.LogPath(_paksDir);

            string plan;
            long need;
            bool spaceOk = eng.DiskPlan(out plan, out need);
            string title = L.T("开始压缩？");
            DialogResult r = MessageBox.Show(this, plan, title, MessageBoxButtons.OKCancel,
                spaceOk ? MessageBoxIcon.Question : MessageBoxIcon.Warning);
            if (r != DialogResult.OK) return;

            BeginRun(eng, false);
        }

        void RestoreCompress()
        {
            if (_worker != null) return;
            if (string.IsNullOrEmpty(_paksDir) || !Directory.Exists(_paksDir)) return;
            if (GameLocator.IsGameRunning())
            {
                MessageBox.Show(this, L.T("检测到游戏正在运行，请先退出游戏。"), L.T("游戏运行中"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string backup = WorkPaths.BackupDir(_paksDir);
            int n = 0;
            try { if (Directory.Exists(backup)) n = Directory.GetFiles(backup, "*.pak").Length; }
            catch { }
            if (n == 0)
            {
                MessageBox.Show(this, L.T("没有找到压缩备份。"), L.T("提示"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show(this, L.F("将还原 {0} 个备份 pak，继续？", n), L.T("还原压缩"),
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;

            var eng = new CompressEngine();
            eng.PaksDir = _paksDir;
            eng.WorkRoot = WorkPaths.WorkRoot(_paksDir);
            eng.BackupDir = backup;
            eng.RunLogPath = WorkPaths.LogPath(_paksDir);
            BeginRun(eng, true);
        }

        void BeginRun(CompressEngine eng, bool restore)
        {
            _eng = eng;
            _worker = new Thread(delegate ()
            {
                try
                {
                    if (restore) eng.RestoreSync();
                    else eng.RunSync();
                }
                catch (Exception ex)
                {
                    Ui(delegate { AppendLog(L.F("异常: {0}", ex.Message)); });
                }
                Ui(delegate { FinishRun(eng, restore); });
            });
            _worker.IsBackground = true;

            _btnStart.Enabled = false;
            _btnPick.Enabled = false;
            _btnRestore.Enabled = false;
            _btnCancel.Enabled = true;
            _progress.Value = 0;
            _lblStage.Text = L.T(restore ? "正在还原…" : "准备中…");
            _lblDetail.Text = "";

            int max = 100;
            ProgressBarEx pb = _progress;
            pb.Maximum = max;
            pb.Value = 0;

            eng.Line += delegate (string s) { Ui(delegate { AppendLog(s); }); };
            eng.Tick += delegate (int done, int total, string tail)
            {
                Ui(delegate
                {
                    if (total > 0) { pb.Maximum = total; pb.Value = done; }
                    _lblDetail.Text = tail;
                });
            };
            eng.Stage += delegate (int pct, string stageName)
            {
                Ui(delegate
                {
                    if (_lblStage.Text != L.T(stageName)) _lblStage.Text = L.T(stageName);
                    _lblDetail.Text = pct + "%";
                });
            };

            AppendLog("=== " + DateTime.Now.ToString("HH:mm:ss") + " ===");
            _worker.Start();
        }

        void CancelCompress()
        {
            if (_eng == null) return;
            _eng.Abort = true;
            _btnCancel.Enabled = false;
            _lblStage.Text = L.T("正在取消…");
        }

        void FinishRun(CompressEngine eng, bool restore)
        {
            _eng = null;
            _worker = null;
            _btnPick.Enabled = true;
            _btnCancel.Enabled = false;
            _lblStage.Text = L.T(restore ? "还原完成。" : "完成");

            if (restore)
            {
                MessageBox.Show(this, L.T("还原完成。"), L.T("完成"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                string sum = eng.BuildSummary();
                AppendLog(sum);
                MessageBox.Show(this, sum, eng.FailedCount > 0 ? L.T("压缩异常") : L.T("压缩完成"),
                    MessageBoxButtons.OK, eng.FailedCount > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
            RefreshStatus();
            RefreshRestore();
        }

        // ---------------- 工具 ----------------
        void AppendLog(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            if (_txtLog.TextLength > 200000) _txtLog.Text = "";
            _txtLog.AppendText(s.Replace("\n", "\r\n") + "\r\n");
        }

        void Ui(Action a)
        {
            try
            {
                if (IsDisposed) return;
                if (InvokeRequired) BeginInvoke(a);
                else a();
            }
            catch { }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyWin11Chrome(Handle);
            if (Theme.Dark) Theme.SetWindowTheme(_txtLog.Handle, "DarkMode_Explorer", null);
            if (Environment.OSVersion.Version.Build < 22000)
            {
                using (var p = Theme.Round(new Rectangle(0, 0, Width, Height), 10))
                    Region = new Region(p);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_worker != null)
            {
                DialogResult r = MessageBox.Show(this,
                    L.T("压缩进行中，关闭会中断本次运行。已完成的部分会保留，下次可继续。确定关闭？"),
                    L.T("压缩进行中"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (r != DialogResult.Yes) { e.Cancel = true; return; }
                if (_eng != null) _eng.Abort = true;
            }
            Settings.Backup = _chkBackup.Checked;
            Settings.Save();
            base.OnFormClosing(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape && _worker == null) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
