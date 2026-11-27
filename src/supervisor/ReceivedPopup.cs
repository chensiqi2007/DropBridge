using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed class ReceivedBatchItem
{
    public string Path;
    public string Name;
    public long Bytes;
    public bool IsPhoto;
}

internal static class ReceivedHelpers
{
    private static readonly HashSet<string> PhotoExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".tif", ".tiff", ".heic", ".heif", ".webp", ".dng"
    };

    private static readonly HashSet<string> BlockedExecutableExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".bat", ".cmd", ".ps1", ".psm1", ".vbs", ".vbe", ".js", ".jse",
        ".wsf", ".wsh", ".lnk", ".msi", ".msp", ".com", ".scr", ".hta", ".reg", ".dll"
    };

    public static bool IsPhotoFile(string fileNameOrPath)
    {
        if (string.IsNullOrEmpty(fileNameOrPath)) return false;
        string ext = Path.GetExtension(fileNameOrPath);
        return !string.IsNullOrEmpty(ext) && PhotoExts.Contains(ext);
    }

    public static bool IsBlockedExecutable(string fileNameOrPath)
    {
        if (string.IsNullOrEmpty(fileNameOrPath)) return true;
        string ext = Path.GetExtension(fileNameOrPath);
        return string.IsNullOrEmpty(ext) ? false : BlockedExecutableExts.Contains(ext);
    }

    public static bool OpenFileSafe(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
        if (IsBlockedExecutable(path)) return false;
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static void OpenFolderSelect(string path)
    {
        try
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                Process.Start("explorer.exe", "/select,\"" + path + "\"");
            }
            else if (!string.IsNullOrEmpty(path))
            {
                string dir = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    Process.Start("explorer.exe", "\"" + dir + "\"");
            }
        }
        catch (Exception)
        {
        }
    }

    public static bool AppsUseDarkTheme()
    {
        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                if (key != null)
                {
                    object val = key.GetValue("AppsUseLightTheme");
                    if (val is int) return ((int)val) == 0;
                }
            }
        }
        catch (Exception) { }
        return false;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    public static void ApplyDwmCornerRadius(IntPtr hwnd, bool dark)
    {
        try
        {
            int pref = 2; // DWMWCP_ROUND
            DwmSetWindowAttribute(hwnd, 33, ref pref, sizeof(int));
            int isDark = dark ? 1 : 0;
            DwmSetWindowAttribute(hwnd, 20, ref isDark, sizeof(int));
        }
        catch (Exception) { }
    }
}

internal sealed class ReceivedPopupForm : Form
{
    private readonly List<ReceivedBatchItem> _items = new List<ReceivedBatchItem>();
    private readonly Action<string> _copyAction;
    private readonly System.Windows.Forms.Timer _autoCloseTimer;
    private readonly bool _dark;
    private int _remainingMs = 8000;
    private bool _hovered;

    private Label _titleLabel;
    private Label _detailLabel;
    private FlowLayoutPanel _thumbPanel;
    private Button _openBtn;
    private Button _folderBtn;
    private Button _copyBtn;
    private Button _closeBtn;

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
            cp.ExStyle |= 0x00000008; // WS_EX_TOPMOST
            return cp;
        }
    }

    public ReceivedPopupForm(ReceivedBatchItem first, Action<string> copyAction)
    {
        _copyAction = copyAction;
        _dark = ReceivedHelpers.AppsUseDarkTheme();
        _items.Add(first);

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.Dpi;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        Size = new Size(420, 210);
        Font = new Font("Microsoft YaHei UI", 9.5f);
        BackColor = _dark ? Color.FromArgb(32, 34, 38) : Color.FromArgb(250, 251, 253);
        ForeColor = _dark ? Color.FromArgb(242, 244, 248) : Color.FromArgb(24, 26, 30);

        BuildUi();
        RefreshContent();
        PositionCenter();

        _autoCloseTimer = new System.Windows.Forms.Timer { Interval = 250 };
        _autoCloseTimer.Tick += delegate
        {
            if (_hovered) return;
            _remainingMs -= 250;
            if (_remainingMs <= 0)
            {
                _autoCloseTimer.Stop();
                Close();
            }
        };
        _autoCloseTimer.Start();

        HookHover(this);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ReceivedHelpers.ApplyDwmCornerRadius(Handle, _dark);
        UpdateRegion();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Color border = _dark ? Color.FromArgb(64, 68, 76) : Color.FromArgb(215, 220, 228);
        using (var pen = new Pen(border, 1.5f))
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }

    private void UpdateRegion()
    {
        using (var path = new GraphicsPath())
        {
            int r = 14;
            path.AddArc(0, 0, r, r, 180, 90);
            path.AddArc(Width - r, 0, r, r, 270, 90);
            path.AddArc(Width - r, Height - r, r, r, 0, 90);
            path.AddArc(0, Height - r, r, r, 90, 90);
            path.CloseAllFigures();
            Region = new Region(path);
        }
    }

    private void HookHover(Control c)
    {
        c.MouseEnter += delegate { _hovered = true; };
        c.MouseLeave += delegate
        {
            Point pt = PointToClient(Cursor.Position);
            _hovered = ClientRectangle.Contains(pt);
        };
        foreach (Control child in c.Controls) HookHover(child);
    }

    private void BuildUi()
    {
        Color muted = _dark ? Color.FromArgb(165, 172, 184) : Color.FromArgb(95, 102, 114);
        Color btnBg = _dark ? Color.FromArgb(48, 52, 58) : Color.FromArgb(238, 241, 246);
        Color accent = Color.FromArgb(0, 120, 212);

        _titleLabel = new Label
        {
            Location = new Point(18, 14),
            Size = new Size(350, 24),
            Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold),
            ForeColor = ForeColor,
        };

        var xBtn = new Button
        {
            Text = "✕",
            FlatStyle = FlatStyle.Flat,
            Location = new Point(Width - 40, 10),
            Size = new Size(28, 26),
            ForeColor = muted,
            BackColor = BackColor,
            Cursor = Cursors.Hand,
        };
        xBtn.FlatAppearance.BorderSize = 0;
        xBtn.Click += delegate { Close(); };

        _detailLabel = new Label
        {
            Location = new Point(18, 42),
            Size = new Size(384, 22),
            ForeColor = muted,
            AutoEllipsis = true,
        };

        _thumbPanel = new FlowLayoutPanel
        {
            Location = new Point(18, 70),
            Size = new Size(384, 82),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
        };

        _openBtn = MakeButton("打开", new Point(18, 164), new Size(78, 32), accent, Color.White);
        _folderBtn = MakeButton("打开文件夹", new Point(104, 164), new Size(102, 32), btnBg, ForeColor);
        _copyBtn = MakeButton("复制图片", new Point(214, 164), new Size(92, 32), btnBg, ForeColor);
        _closeBtn = MakeButton("关闭", new Point(314, 164), new Size(88, 32), btnBg, ForeColor);

        _openBtn.Click += delegate
        {
            if (_items.Count > 0) ReceivedHelpers.OpenFileSafe(_items[0].Path);
            Close();
        };
        _folderBtn.Click += delegate
        {
            if (_items.Count > 0) ReceivedHelpers.OpenFolderSelect(_items[0].Path);
            Close();
        };
        _copyBtn.Click += delegate
        {
            if (_items.Count > 0 && _copyAction != null) _copyAction(_items[0].Path);
            Close();
        };
        _closeBtn.Click += delegate { Close(); };

        Controls.Add(_titleLabel);
        Controls.Add(xBtn);
        Controls.Add(_detailLabel);
        Controls.Add(_thumbPanel);
        Controls.Add(_openBtn);
        Controls.Add(_folderBtn);
        Controls.Add(_copyBtn);
        Controls.Add(_closeBtn);
    }

    private Button MakeButton(string text, Point loc, Size sz, Color bg, Color fg)
    {
        var b = new Button
        {
            Text = text,
            Location = loc,
            Size = sz,
            BackColor = bg,
            ForeColor = fg,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    public void AddBatchItem(ReceivedBatchItem item)
    {
        _items.Add(item);
        _remainingMs = 8000;
        RefreshContent();
    }

    private void RefreshContent()
    {
        if (_items.Count == 1)
        {
            var it = _items[0];
            _titleLabel.Text = it.IsPhoto ? "收到照片" : "收到文件";
            _detailLabel.Text = it.Name + "  (" + FormatBytes(it.Bytes) + ")";
            _copyBtn.Visible = it.IsPhoto;
            _openBtn.Enabled = !ReceivedHelpers.IsBlockedExecutable(it.Path);
        }
        else
        {
            long sum = 0;
            bool anyPhoto = false;
            for (int i = 0; i < _items.Count; i++)
            {
                sum += _items[i].Bytes;
                if (_items[i].IsPhoto) anyPhoto = true;
            }
            _titleLabel.Text = "收到 " + _items.Count + " 个文件";
            _detailLabel.Text = _items[0].Name + " 等，共 " + FormatBytes(sum);
            _copyBtn.Visible = anyPhoto && _items[0].IsPhoto;
            _openBtn.Enabled = !ReceivedHelpers.IsBlockedExecutable(_items[0].Path);
        }

        _thumbPanel.Controls.Clear();
        int showCount = Math.Min(4, _items.Count);
        for (int i = 0; i < showCount; i++)
        {
            var box = new PictureBox
            {
                Size = new Size(78, 78),
                SizeMode = PictureBoxSizeMode.Zoom,
                Margin = new Padding(0, 0, 10, 0),
                BackColor = _dark ? Color.FromArgb(44, 47, 54) : Color.FromArgb(236, 239, 245),
            };
            box.Image = LoadThumbnailOrIcon(_items[i].Path, _items[i].IsPhoto);
            _thumbPanel.Controls.Add(box);
        }
        HookHover(_thumbPanel);
    }

    private static Image LoadThumbnailOrIcon(string path, bool isPhoto)
    {
        if (isPhoto)
        {
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var img = Image.FromStream(fs, false, false))
                {
                    return new Bitmap(img, new Size(78, 78));
                }
            }
            catch (Exception) { }
        }
        try
        {
            using (var icon = Icon.ExtractAssociatedIcon(path))
            {
                if (icon != null) return icon.ToBitmap();
            }
        }
        catch (Exception) { }
        return null;
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes >= 1048576) return string.Format("{0:0.0} MB", bytes / 1048576.0);
        if (bytes >= 1024) return string.Format("{0:0} KB", bytes / 1024.0);
        return bytes + " B";
    }

    private void PositionCenter()
    {
        Screen scr = Screen.FromPoint(Cursor.Position);
        Rectangle area = scr.WorkingArea;
        Location = new Point(
            area.Left + (area.Width - Width) / 2,
            area.Top + (area.Height - Height) / 2);
    }
}
