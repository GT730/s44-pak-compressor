// ============================================================================
// UiControls.cs - 自绘控件（Win11 观感）
//   全部继承 Control，避免原生 Button/CheckBox/ComboBox 的主题描边
// ============================================================================
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace S44PakCompressor
{
    /// <summary>圆角卡片：填充 + 1px 边框。</summary>
    public class CardPanel : Panel
    {
        public int Radius = 10;

        public CardPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            using (var p = Theme.Round(new Rectangle(0, 0, Width, Height), Radius))
                Region = new Region(p);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var p = Theme.Round(r, Radius))
            {
                using (var b = new SolidBrush(Theme.Card)) e.Graphics.FillPath(b, p);
                using (var pen = new Pen(Theme.Border)) e.Graphics.DrawPath(pen, p);
            }
        }
    }

    /// <summary>扁平按钮：完全自绘，无原生主题描边。</summary>
    public class FlatButton : Control
    {
        public bool Accent;
        bool _hover;
        bool _down;

        public FlatButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Font = Theme.F(9f);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (Enabled && e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (Enabled && e.Button == MouseButtons.Left && _down)
            {
                _down = false;
                Invalidate();
                if (ClientRectangle.Contains(e.Location)) OnClick(EventArgs.Empty);
            }
            base.OnMouseUp(e);
        }
        protected override void OnEnabledChanged(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Space || keyData == Keys.Enter) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color back;
            Color fore;
            if (!Enabled) { back = Theme.ButtonBg; fore = Theme.Sub; }
            else if (Accent) { back = _down ? ControlPaint.Dark(Theme.Accent, 0.05f) : (_hover ? ControlPaint.Light(Theme.Accent, 0.08f) : Theme.Accent); fore = Theme.AccentText; }
            else { back = _down ? Theme.Border : (_hover ? Theme.Hover : Theme.ButtonBg); fore = Theme.Text; }

            using (var p = Theme.Round(r, 6))
            using (var b = new SolidBrush(back))
                e.Graphics.FillPath(b, p);

            TextRenderer.DrawText(e.Graphics, Text, Font, r, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>复选框：自绘方框 + 勾，适配深浅色。</summary>
    public class FlatCheck : Control
    {
        bool _checked;

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set { if (_checked != value) { _checked = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
        }

        public FlatCheck()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Font = Theme.F(9f);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (Enabled && e.Button == MouseButtons.Left)
            {
                Checked = !Checked;
                Focus();
            }
            base.OnMouseUp(e);
        }

        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && e.KeyCode == Keys.Space) { Checked = !Checked; e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int box = 18;
            int top = (Height - box) / 2;
            var r = new Rectangle(1, top, box, box);
            using (var p = Theme.Round(r, 4))
            {
                using (var b = new SolidBrush(Checked ? Theme.Accent : Theme.Card)) e.Graphics.FillPath(b, p);
                using (var pen = new Pen(Checked ? Theme.Accent : Theme.Sub)) e.Graphics.DrawPath(pen, p);
            }
            if (Checked)
            {
                using (var pen = new Pen(Theme.AccentText, 2f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    e.Graphics.DrawLines(pen, new[] {
                        new Point(r.Left + 4, r.Top + 9),
                        new Point(r.Left + 7, r.Top + 12),
                        new Point(r.Left + 13, r.Top + 5)
                    });
                }
            }
            var tr = new Rectangle(box + 10, 0, Width - box - 12, Height);
            TextRenderer.DrawText(e.Graphics, Text, Font, tr, Enabled ? Theme.Text : Theme.Sub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>圆角进度条。</summary>
    public class ProgressBarEx : Control
    {
        int _value;
        public int Maximum = 100;

        public int Value
        {
            get { return _value; }
            set { _value = Math.Max(0, Math.Min(Maximum, value)); Invalidate(); }
        }

        public ProgressBarEx()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int h = Math.Max(4, Height);
            var track = new Rectangle(0, 0, Width, h);
            using (var p = Theme.Round(track, h / 2))
            using (var b = new SolidBrush(Theme.Border))
                e.Graphics.FillPath(b, p);

            if (_value > 0)
            {
                int w = (int)((long)Width * _value / Math.Max(1, Maximum));
                if (w < 4) w = 4;
                var fill = new Rectangle(0, 0, w, h);
                using (var p = Theme.Round(fill, h / 2))
                using (var b = new SolidBrush(Theme.Accent))
                    e.Graphics.FillPath(b, p);
            }
        }
    }

    /// <summary>语言选择器：自绘扁平框 + 自绘下拉菜单。</summary>
    public class FlatCombo : Control
    {
        string[] _items = new string[0];
        int _index = -1;
        bool _hover, _open;

        public event EventHandler SelectedIndexChanged;

        public FlatCombo()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Font = Theme.F(9f);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public void SetItems(string[] items)
        {
            _items = items ?? new string[0];
            Invalidate();
        }

        public int SelectedIndex
        {
            get { return _index; }
            set
            {
                if (value == _index || value < 0 || value >= _items.Length) return;
                _index = value;
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        public string SelectedText
        {
            get { return (_index >= 0 && _index < _items.Length) ? _items[_index] : ""; }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (Enabled && e.Button == MouseButtons.Left) ShowMenu();
            base.OnMouseDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter || e.KeyCode == Keys.Down))
            {
                ShowMenu();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        void ShowMenu()
        {
            if (_items.Length == 0) return;
            _open = true; Invalidate();
            var menu = new ContextMenuStrip();
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = false;
            menu.BackColor = Theme.Card;
            menu.ForeColor = Theme.Text;
            menu.Font = Theme.F(9f);
            menu.Renderer = new FlatMenuRenderer();
            menu.Closed += delegate { _open = false; Invalidate(); };

            for (int i = 0; i < _items.Length; i++)
            {
                int idx = i;
                string label = (i == _index ? "\u2713  " : "    ") + _items[i];
                var item = new ToolStripMenuItem(label);
                item.BackColor = Theme.Card;
                item.ForeColor = Theme.Text;
                item.Font = Theme.F(9f);
                item.Padding = new Padding(6, 3, 10, 3);
                item.Click += delegate
                {
                    SelectedIndex = idx;
                    Invalidate();
                };
                menu.Items.Add(item);
            }

            // 让菜单宽度与控件一致
            menu.MinimumSize = new Size(Width, 0);
            menu.Show(this, new Point(0, Height + 4));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color bg = (_hover || _open) ? Theme.Hover : Theme.ButtonBg;
            using (var p = Theme.Round(r, 6))
            {
                using (var b = new SolidBrush(bg)) e.Graphics.FillPath(b, p);
                using (var pen = new Pen(Theme.Border)) e.Graphics.DrawPath(pen, p);
            }
            var tr = new Rectangle(10, 0, Width - 34, Height);
            TextRenderer.DrawText(e.Graphics, SelectedText, Font, tr, Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            // 下箭头
            int cx = Width - 16;
            int cy = Height / 2;
            using (var pen = new Pen(Theme.Sub, 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                e.Graphics.DrawLines(pen, new[] {
                    new Point(cx - 4, cy - 2),
                    new Point(cx, cy + 2),
                    new Point(cx + 4, cy - 2)
                });
            }
        }
    }

    /// <summary>下拉菜单配色（跟随深浅色）。</summary>
    class FlatMenuRenderer : ToolStripProfessionalRenderer
    {
        public FlatMenuRenderer() : base(new FlatMenuColors()) { }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Selected ? Theme.Text : Theme.Text;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (var pen = new Pen(Theme.Border))
                e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }
    }

    class FlatMenuColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Theme.Card; } }
        public override Color ImageMarginGradientBegin { get { return Theme.Card; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.Card; } }
        public override Color ImageMarginGradientEnd { get { return Theme.Card; } }
        public override Color MenuItemSelected { get { return Theme.Hover; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.Hover; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.Hover; } }
        public override Color MenuItemBorder { get { return Theme.Hover; } }
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.Border; } }
    }

    /// <summary>可拖动的无边框窗口标题栏。</summary>
    public class TitleBar : Panel
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool ReleaseCapture();
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        public TitleBar()
        {
            DoubleBuffered = true;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(FindForm().Handle, 0xA1, 0x2, 0);
            }
        }
    }
}
