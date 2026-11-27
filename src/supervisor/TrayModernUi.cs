using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;

internal sealed class TransferRecord
{
    public string Direction; // "收" or "发"
    public string Name;
    public string Path;
    public long Bytes;
    public string TimeText;
}

internal static class TransferHistoryStore
{
    private static readonly object Gate = new object();
    private static readonly List<TransferRecord> Items = new List<TransferRecord>();

    public static void Add(string direction, string name, string path, long bytes)
    {
        lock (Gate)
        {
            Items.Insert(0, new TransferRecord
            {
                Direction = direction,
                Name = name ?? "",
                Path = path ?? "",
                Bytes = bytes,
                TimeText = DateTime.Now.ToString("HH:mm"),
            });
            if (Items.Count > 10) Items.RemoveRange(10, Items.Count - 10);
        }
    }

    public static List<TransferRecord> Snapshot()
    {
        lock (Gate)
        {
            return new List<TransferRecord>(Items);
        }
    }

    public static string ToJsonArray()
    {
        var list = Snapshot();
        var sb = new StringBuilder("[");
        for (int i = 0; i < list.Count; i++)
        {
            if (i > 0) sb.Append(",");
            TransferRecord r = list[i];
            sb.Append("{");
            sb.Append("\"dir\":\"").Append(SendHelpers.JsonEscape(r.Direction)).Append("\",");
            sb.Append("\"name\":\"").Append(SendHelpers.JsonEscape(r.Name)).Append("\",");
            sb.Append("\"path\":\"").Append(SendHelpers.JsonEscape(r.Path)).Append("\",");
            sb.Append("\"bytes\":").Append(r.Bytes).Append(",");
            sb.Append("\"time\":\"").Append(SendHelpers.JsonEscape(r.TimeText)).Append("\"");
            sb.Append("}");
        }
        sb.Append("]");
        return sb.ToString();
    }
}

internal sealed class ModernMenuColorTable : ProfessionalColorTable
{
    private readonly bool _dark;
    public ModernMenuColorTable(bool dark) { _dark = dark; }

    public override Color MenuItemSelected
    {
        get { return _dark ? Color.FromArgb(58, 63, 72) : Color.FromArgb(228, 236, 248); }
    }
    public override Color MenuItemBorder
    {
        get { return _dark ? Color.FromArgb(78, 84, 96) : Color.FromArgb(180, 206, 238); }
    }
    public override Color MenuBorder
    {
        get { return _dark ? Color.FromArgb(62, 66, 74) : Color.FromArgb(210, 215, 224); }
    }
    public override Color ToolStripDropDownBackground
    {
        get { return _dark ? Color.FromArgb(34, 36, 42) : Color.FromArgb(250, 251, 253); }
    }
    public override Color ImageMarginGradientBegin { get { return ToolStripDropDownBackground; } }
    public override Color ImageMarginGradientMiddle { get { return ToolStripDropDownBackground; } }
    public override Color ImageMarginGradientEnd { get { return ToolStripDropDownBackground; } }
    public override Color SeparatorDark
    {
        get { return _dark ? Color.FromArgb(58, 62, 70) : Color.FromArgb(224, 228, 235); }
    }
}

internal sealed class ModernMenuRenderer : ToolStripProfessionalRenderer
{
    private readonly bool _dark;
    public ModernMenuRenderer(bool dark) : base(new ModernMenuColorTable(dark)) { _dark = dark; }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Enabled
            ? (_dark ? Color.FromArgb(238, 240, 245) : Color.FromArgb(24, 26, 32))
            : (_dark ? Color.FromArgb(128, 134, 146) : Color.FromArgb(148, 154, 165));
        base.OnRenderItemText(e);
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected || !e.Item.Enabled)
        {
            base.OnRenderMenuItemBackground(e);
            return;
        }
        Rectangle rect = new Rectangle(4, 2, e.Item.Width - 8, e.Item.Height - 4);
        using (var path = new GraphicsPath())
        using (var brush = new SolidBrush(ColorTable.MenuItemSelected))
        {
            int r = 6;
            path.AddArc(rect.X, rect.Y, r, r, 180, 90);
            path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90);
            path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90);
            path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90);
            path.CloseAllFigures();
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.FillPath(brush, path);
        }
    }
}

internal sealed class TrayFlyoutForm : Form
{
    private readonly bool _dark;

    public TrayFlyoutForm(
        string deviceName,
        string statusText,
        bool running,
        bool beaconOn,
        bool soundOn,
        bool popupOn,
        bool autostartOn,
        Action toggleBeacon,
        Action toggleSound,
        Action togglePopup,
        Action toggleAutostart,
        Action pulseBeacon,
        Action sendFiles,
        Action openReceived,
        Action openMainUi)
    {
        _dark = ReceivedHelpers.AppsUseDarkTheme();
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.Dpi;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        Size = new Size(340, 396);
        Font = new Font("Microsoft YaHei UI", 9.5f);
        BackColor = _dark ? Color.FromArgb(30, 32, 36) : Color.FromArgb(248, 250, 253);
        ForeColor = _dark ? Color.FromArgb(242, 244, 248) : Color.FromArgb(24, 26, 30);

        Color cardBg = _dark ? Color.FromArgb(40, 43, 49) : Color.White;
        Color muted = _dark ? Color.FromArgb(158, 165, 178) : Color.FromArgb(95, 102, 114);
        Color accent = Color.FromArgb(0, 120, 212);

        // Top header
        var titleLbl = new Label
        {
            Text = deviceName,
            Font = new Font("Microsoft YaHei UI", 11.5f, FontStyle.Bold),
            Location = new Point(16, 14),
            Size = new Size(240, 24),
        };
        var statusLbl = new Label
        {
            Text = (running ? "● " : "○ ") + statusText,
            ForeColor = running ? Color.FromArgb(34, 197, 94) : Color.FromArgb(234, 179, 8),
            Location = new Point(16, 40),
            Size = new Size(308, 20),
            AutoEllipsis = true,
        };
        Controls.Add(titleLbl);
        Controls.Add(statusLbl);

        // Quick toggles grid
        var toggleCard = new Panel
        {
            Location = new Point(14, 68),
            Size = new Size(312, 112),
            BackColor = cardBg,
        };
        AddQuickCheck(toggleCard, "蓝牙 Beacon", beaconOn, new Point(12, 10), toggleBeacon);
        AddQuickCheck(toggleCard, "接收提示音", soundOn, new Point(162, 10), toggleSound);
        AddQuickCheck(toggleCard, "中央弹窗提示", popupOn, new Point(12, 40), togglePopup);
        AddQuickCheck(toggleCard, "开机静默自启", autostartOn, new Point(162, 40), toggleAutostart);

        var pulseBtn = MakeBtn("唤醒附近 iPhone（BLE 脉冲）", new Point(12, 72), new Size(288, 30),
            _dark ? Color.FromArgb(52, 56, 65) : Color.FromArgb(234, 240, 248), ForeColor);
        pulseBtn.Click += delegate
        {
            if (pulseBeacon != null) pulseBeacon();
            Close();
        };
        toggleCard.Controls.Add(pulseBtn);
        Controls.Add(toggleCard);

        // Recent transfers (max 3)
        var histLabel = new Label
        {
            Text = "最近传输",
            ForeColor = muted,
            Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold),
            Location = new Point(16, 190),
            Size = new Size(120, 18),
        };
        Controls.Add(histLabel);

        var recent = TransferHistoryStore.Snapshot();
        int y = 212;
        if (recent.Count == 0)
        {
            Controls.Add(new Label
            {
                Text = "暂无收发记录",
                ForeColor = muted,
                Location = new Point(16, y + 8),
                Size = new Size(308, 22),
            });
        }
        else
        {
            int show = Math.Min(3, recent.Count);
            for (int i = 0; i < show; i++)
            {
                TransferRecord rec = recent[i];
                var row = new Button
                {
                    Text = string.Format("[{0}] {1}  ({2})", rec.Direction, rec.Name, rec.TimeText),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Location = new Point(14, y),
                    Size = new Size(312, 30),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = cardBg,
                    ForeColor = ForeColor,
                    Cursor = Cursors.Hand,
                };
                row.FlatAppearance.BorderSize = 0;
                string targetPath = rec.Path;
                row.Click += delegate
                {
                    if (!ReceivedHelpers.OpenFileSafe(targetPath))
                        ReceivedHelpers.OpenFolderSelect(targetPath);
                    Close();
                };
                Controls.Add(row);
                y += 34;
            }
        }

        // Bottom actions
        var sendBtn = MakeBtn("发送文件…", new Point(14, 344), new Size(98, 34), accent, Color.White);
        var dirBtn = MakeBtn("接收目录", new Point(120, 344), new Size(98, 34), cardBg, ForeColor);
        var uiBtn = MakeBtn("主界面", new Point(226, 344), new Size(100, 34), cardBg, ForeColor);

        sendBtn.Click += delegate { Close(); if (sendFiles != null) sendFiles(); };
        dirBtn.Click += delegate { Close(); if (openReceived != null) openReceived(); };
        uiBtn.Click += delegate { Close(); if (openMainUi != null) openMainUi(); };

        Controls.Add(sendBtn);
        Controls.Add(dirBtn);
        Controls.Add(uiBtn);

        Deactivate += delegate { Close(); };
        PositionNearTray();
    }

    private void AddQuickCheck(Panel parent, string text, bool initial, Point loc, Action onToggle)
    {
        var cb = new CheckBox
        {
            Text = text,
            Checked = initial,
            Location = loc,
            Size = new Size(142, 24),
            ForeColor = ForeColor,
        };
        cb.CheckedChanged += delegate { if (onToggle != null) onToggle(); };
        parent.Controls.Add(cb);
    }

    private static Button MakeBtn(string text, Point loc, Size sz, Color bg, Color fg)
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

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ReceivedHelpers.ApplyDwmCornerRadius(Handle, _dark);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Color border = _dark ? Color.FromArgb(62, 66, 74) : Color.FromArgb(212, 218, 228);
        using (var pen = new Pen(border, 1.2f))
        {
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }

    private void PositionNearTray()
    {
        Screen scr = Screen.FromPoint(Cursor.Position);
        Rectangle wa = scr.WorkingArea;
        int x = Math.Max(wa.Left + 8, Math.Min(Cursor.Position.X - Width / 2, wa.Right - Width - 12));
        int y = wa.Bottom - Height - 12;
        if (Cursor.Position.Y < wa.Top + 120) y = wa.Top + 12;
        Location = new Point(x, y);
    }
}
