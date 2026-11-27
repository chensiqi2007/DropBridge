using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class Program
{
    private const string AppName = "DropBridge";
    private const string AppVersion = "1.1.0";
    private const string Publisher = "DropBridge";
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string UninstallKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\DropBridge";

    [DllImport("user32.dll")]
    private static extern bool SetProcessDPIAware();

    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private static void EnableDpiAwareness()
    {
        try
        {
            if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return;
        }
        catch (Exception) { }
        try { SetProcessDPIAware(); }
        catch (Exception) { }
    }

    internal static bool AppsUseDarkTheme()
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

    internal static void ApplyDwm(IntPtr hwnd, bool dark)
    {
        try
        {
            int pref = 2;
            DwmSetWindowAttribute(hwnd, 33, ref pref, sizeof(int));
            int isDark = dark ? 1 : 0;
            DwmSetWindowAttribute(hwnd, 20, ref isDark, sizeof(int));
        }
        catch (Exception) { }
    }

    [STAThread]
    private static int Main(string[] args)
    {
        EnableDpiAwareness();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        if (args.Length > 0 && args[0] == "--check")
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
            {
                return s != null ? 0 : 2;
            }
        }
        if (args.Length > 0 && args[0] == "--uninstall")
        {
            return RunUninstall(args.Length > 1 ? args[1] : Path.GetDirectoryName(Application.ExecutablePath));
        }
        if (args.Length > 1 && args[0] == "--silent-install")
        {
            string err;
            return PerformInstall(args[1], true, true, false, null, out err) ? 0 : 1;
        }

        using (var form = new SetupForm())
        {
            Application.Run(form);
        }
        return 0;
    }

    internal static string DefaultInstallDir()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(local, "Programs", AppName);
    }

    internal static bool PerformInstall(
        string installDir,
        bool desktopShortcut,
        bool startMenuShortcut,
        bool autostart,
        Action<int, string> onProgress,
        out string error)
    {
        error = null;
        try
        {
            installDir = Path.GetFullPath(installDir.Trim().Trim('"'));
            if (onProgress != null) onProgress(5, "正在准备安装目录…");
            StopRunningInstances();
            Directory.CreateDirectory(installDir);

            using (Stream res = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
            {
                if (res == null)
                {
                    error = "安装包内缺少应用载荷 (payload.zip)";
                    return false;
                }
                using (var archive = new ZipArchive(res, ZipArchiveMode.Read))
                {
                    int total = Math.Max(1, archive.Entries.Count);
                    int done = 0;
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        string rel = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                        if (rel.StartsWith("DropBridge" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                        {
                            rel = rel.Substring("DropBridge".Length + 1);
                        }
                        if (string.IsNullOrEmpty(rel))
                        {
                            done++;
                            continue;
                        }
                        string destPath = Path.GetFullPath(Path.Combine(installDir, rel));
                        if (!destPath.StartsWith(installDir, StringComparison.OrdinalIgnoreCase))
                        {
                            done++;
                            continue;
                        }
                        if (string.IsNullOrEmpty(entry.Name))
                        {
                            Directory.CreateDirectory(destPath);
                        }
                        else
                        {
                            Directory.CreateDirectory(Path.GetDirectoryName(destPath));
                            entry.ExtractToFile(destPath, true);
                        }
                        done++;
                        if (onProgress != null && (done % 10 == 0 || done == total))
                        {
                            int pct = 10 + (done * 75 / total);
                            onProgress(pct, "正在解压文件 (" + done + "/" + total + ")…");
                        }
                    }
                }
            }

            if (onProgress != null) onProgress(88, "正在配置快捷方式与卸载信息…");
            string uninstaller = Path.Combine(installDir, "Uninstall.exe");
            File.Copy(Application.ExecutablePath, uninstaller, true);

            string uiExe = Path.Combine(installDir, "DropBridgeUI.exe");
            string supExe = Path.Combine(installDir, "DropBridge.exe");
            string targetExe = File.Exists(uiExe) ? uiExe : supExe;

            if (desktopShortcut)
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                CreateShortcut(Path.Combine(desktop, AppName + ".lnk"), targetExe, "", installDir, supExe);
            }
            if (startMenuShortcut)
            {
                string programs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName);
                Directory.CreateDirectory(programs);
                CreateShortcut(Path.Combine(programs, AppName + ".lnk"), targetExe, "", installDir, supExe);
                CreateShortcut(Path.Combine(programs, "卸载 " + AppName + ".lnk"), uninstaller, "--uninstall", installDir, supExe);
            }
            if (autostart && File.Exists(supExe))
            {
                using (var runKey = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (runKey != null) runKey.SetValue(AppName, "\"" + supExe + "\" --silent");
                }
            }

            WriteUninstallRegistry(installDir, uninstaller, supExe);
            if (onProgress != null) onProgress(100, "安装完成！");
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static void WriteUninstallRegistry(string installDir, string uninstaller, string iconExe)
    {
        using (var key = Registry.CurrentUser.CreateSubKey(UninstallKeyPath))
        {
            if (key == null) return;
            key.SetValue("DisplayName", AppName);
            key.SetValue("DisplayVersion", AppVersion);
            key.SetValue("Publisher", Publisher);
            key.SetValue("InstallLocation", installDir);
            key.SetValue("DisplayIcon", iconExe);
            key.SetValue("UninstallString", "\"" + uninstaller + "\" --uninstall");
            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            key.SetValue("EstimatedSize", 48000, RegistryValueKind.DWord);
        }
    }

    private static void CreateShortcut(string lnkPath, string target, string args, string workDir, string iconPath)
    {
        Type shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType == null) return;
        object shell = Activator.CreateInstance(shellType);
        object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
        Type scType = shortcut.GetType();
        scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { target });
        scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { args ?? "" });
        scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workDir });
        if (File.Exists(iconPath))
            scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { iconPath + ",0" });
        scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
    }

    private static void StopRunningInstances()
    {
        foreach (string name in new[] { "DropBridgeUI", "DropBridge", "awdld", "awdl_netd", "airbridge_radio", "radio_pipe_bridge" })
        {
            try
            {
                foreach (Process p in Process.GetProcessesByName(name))
                {
                    if (p.Id == Process.GetCurrentProcess().Id) continue;
                    try { p.Kill(); p.WaitForExit(1500); }
                    catch (Exception) { }
                }
            }
            catch (Exception) { }
        }
        Thread.Sleep(300);
    }

    private static int RunUninstall(string installDir)
    {
        DialogResult confirm = MessageBox.Show(
            "确定要卸载 DropBridge 吗？\n\n（如果您曾在「安装与驱动」中将网卡绑定为 WinUSB，建议先在软件内恢复原厂 Wi-Fi 驱动，或之后运行 setup\\Restore-WiFi.cmd。）",
            "卸载 DropBridge",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return 0;

        bool deleteData = MessageBox.Show(
            "是否同时删除个人配置与已接收的文件（data 文件夹）？\n选择「否」将保留您收到过的文件。",
            "卸载选项",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;

        StopRunningInstances();

        try
        {
            string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk");
            if (File.Exists(desktopLnk)) File.Delete(desktopLnk);

            string startPrograms = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName);
            if (Directory.Exists(startPrograms)) Directory.Delete(startPrograms, true);

            using (var runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
            {
                if (runKey != null) runKey.DeleteValue(AppName, false);
            }
            Registry.CurrentUser.DeleteSubKeyTree(UninstallKeyPath, false);
        }
        catch (Exception) { }

        if (!string.IsNullOrEmpty(installDir) && Directory.Exists(installDir))
        {
            foreach (string sub in Directory.GetDirectories(installDir))
            {
                string dirName = Path.GetFileName(sub);
                if (!deleteData && string.Equals(dirName, "data", StringComparison.OrdinalIgnoreCase)) continue;
                try { Directory.Delete(sub, true); }
                catch (Exception) { }
            }
            foreach (string file in Directory.GetFiles(installDir))
            {
                if (string.Equals(Path.GetFullPath(file), Path.GetFullPath(Application.ExecutablePath), StringComparison.OrdinalIgnoreCase))
                    continue;
                try { File.Delete(file); }
                catch (Exception) { }
            }
            // Schedule self-deletion after process exits
            try
            {
                string self = Application.ExecutablePath;
                string cmd = deleteData
                    ? "/c ping -n 2 127.0.0.1 >nul & del /f /q \"" + self + "\" & rd /q \"" + installDir + "\""
                    : "/c ping -n 2 127.0.0.1 >nul & del /f /q \"" + self + "\"";
                Process.Start(new ProcessStartInfo("cmd.exe", cmd)
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden,
                });
            }
            catch (Exception) { }
        }

        MessageBox.Show("DropBridge 已卸载完成。", "卸载完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
        return 0;
    }
}

internal sealed class SetupForm : Form
{
    private readonly TextBox _dirBox;
    private readonly CheckBox _desktopCb;
    private readonly CheckBox _startMenuCb;
    private readonly CheckBox _autostartCb;
    private readonly CheckBox _launchCb;
    private readonly ProgressBar _progress;
    private readonly Label _statusLabel;
    private readonly Button _installBtn;
    private readonly Button _browseBtn;
    private readonly Button _closeBtn;
    private bool _done;

    public SetupForm()
    {
        bool dark = Program.AppsUseDarkTheme();
        Color bg = dark ? Color.FromArgb(28, 28, 30) : Color.FromArgb(245, 245, 247);
        Color card = dark ? Color.FromArgb(44, 44, 46) : Color.White;
        Color fg = dark ? Color.FromArgb(242, 242, 247) : Color.FromArgb(29, 29, 31);
        Color muted = dark ? Color.FromArgb(152, 152, 159) : Color.FromArgb(110, 110, 115);
        Color accent = dark ? Color.FromArgb(10, 132, 255) : Color.FromArgb(0, 122, 255);
        Color secBg = dark ? Color.FromArgb(58, 58, 60) : Color.FromArgb(229, 229, 234);

        Text = "安装 DropBridge v1.1.0";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Microsoft YaHei UI", 9.5f);
        BackColor = bg;
        ForeColor = fg;
        ClientSize = new Size(540, 390);
        Program.ApplyDwm(Handle, dark);

        Controls.Add(new Label
        {
            Text = "DropBridge 安装向导",
            Font = new Font("Microsoft YaHei UI", 14.5f, FontStyle.Bold),
            Location = new Point(24, 18),
            Size = new Size(492, 30),
        });
        Controls.Add(new Label
        {
            Text = "Windows 与 iPhone 原生双向隔空投送（AirDrop）",
            ForeColor = muted,
            Location = new Point(24, 52),
            Size = new Size(492, 22),
        });

        var cardPanel = new Panel
        {
            Location = new Point(24, 86),
            Size = new Size(492, 194),
            BackColor = card,
        };
        cardPanel.Controls.Add(new Label
        {
            Text = "安装位置：",
            Location = new Point(16, 16),
            Size = new Size(120, 20),
        });
        _dirBox = new TextBox
        {
            Text = Program.DefaultInstallDir(),
            Location = new Point(16, 40),
            Size = new Size(368, 26),
            BackColor = bg,
            ForeColor = fg,
        };
        _browseBtn = MakeBtn("浏览…", new Point(392, 39), new Size(84, 28), secBg, fg);
        _browseBtn.Click += delegate
        {
            using (var fbd = new FolderBrowserDialog { SelectedPath = _dirBox.Text })
            {
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    _dirBox.Text = Path.Combine(fbd.SelectedPath, "DropBridge");
                }
            }
        };

        _desktopCb = new CheckBox { Text = "创建桌面快捷方式", Checked = true, Location = new Point(16, 82), Size = new Size(220, 24) };
        _startMenuCb = new CheckBox { Text = "创建开始菜单快捷方式", Checked = true, Location = new Point(250, 82), Size = new Size(220, 24) };
        _autostartCb = new CheckBox { Text = "开机静默自启（后台托盘待命）", Checked = false, Location = new Point(16, 114), Size = new Size(260, 24) };
        _launchCb = new CheckBox { Text = "安装完成后立即启动 DropBridge", Checked = true, Location = new Point(16, 146), Size = new Size(260, 24) };

        cardPanel.Controls.Add(_dirBox);
        cardPanel.Controls.Add(_browseBtn);
        cardPanel.Controls.Add(_desktopCb);
        cardPanel.Controls.Add(_startMenuCb);
        cardPanel.Controls.Add(_autostartCb);
        cardPanel.Controls.Add(_launchCb);
        Controls.Add(cardPanel);

        _statusLabel = new Label
        {
            Text = "准备就绪，点击「立即安装」继续。",
            ForeColor = muted,
            Location = new Point(24, 292),
            Size = new Size(492, 22),
        };
        _progress = new ProgressBar
        {
            Location = new Point(24, 318),
            Size = new Size(492, 12),
            Minimum = 0,
            Maximum = 100,
        };
        _installBtn = MakeBtn("立即安装", new Point(296, 342), new Size(124, 34), accent, Color.White);
        _closeBtn = MakeBtn("取消", new Point(428, 342), new Size(88, 34), secBg, fg);

        _installBtn.Click += delegate { StartInstall(); };
        _closeBtn.Click += delegate { Close(); };

        Controls.Add(_statusLabel);
        Controls.Add(_progress);
        Controls.Add(_installBtn);
        Controls.Add(_closeBtn);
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

    private void StartInstall()
    {
        if (_done)
        {
            LaunchInstalled();
            Close();
            return;
        }
        string dir = _dirBox.Text.Trim();
        if (string.IsNullOrEmpty(dir)) return;
        bool desktop = _desktopCb.Checked;
        bool startMenu = _startMenuCb.Checked;
        bool autostart = _autostartCb.Checked;

        _installBtn.Enabled = false;
        _browseBtn.Enabled = false;
        _dirBox.Enabled = false;
        _closeBtn.Enabled = false;

        var t = new Thread(delegate()
        {
            string err;
            bool ok = Program.PerformInstall(dir, desktop, startMenu, autostart, delegate(int pct, string msg)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    _progress.Value = Math.Min(100, Math.Max(0, pct));
                    _statusLabel.Text = msg;
                });
            }, out err);

            BeginInvoke((MethodInvoker)delegate
            {
                if (ok)
                {
                    _done = true;
                    _installBtn.Text = _launchCb.Checked ? "完成并启动" : "完成";
                    _installBtn.Enabled = true;
                    _closeBtn.Text = "关闭";
                    _closeBtn.Enabled = true;
                }
                else
                {
                    _statusLabel.Text = "安装失败：" + err;
                    _installBtn.Enabled = true;
                    _browseBtn.Enabled = true;
                    _dirBox.Enabled = true;
                    _closeBtn.Enabled = true;
                }
            });
        });
        t.IsBackground = true;
        t.Start();
    }

    private void LaunchInstalled()
    {
        if (!_launchCb.Checked) return;
        string dir = _dirBox.Text.Trim();
        string ui = Path.Combine(dir, "DropBridgeUI.exe");
        string sup = Path.Combine(dir, "DropBridge.exe");
        string exe = File.Exists(ui) ? ui : sup;
        if (File.Exists(exe))
        {
            try
            {
                Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = dir });
            }
            catch (Exception) { }
        }
    }
}
