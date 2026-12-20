using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Forms;
using Mechrevo.Hardware.Core;

namespace Mechrevo.TrayOsd;

/// <summary>
/// 锁键提示（CapsLock / NumLock / ScrollLock）配置。
/// 独立于 console-state.json 存放，避免与主控台状态写入竞争；
/// 但受 General.OsdEnabled 总开关约束。
/// </summary>
internal sealed class LockKeyOsdSettings
{
    private const string FileName = "lockkey-osd.json";

    public bool LockKeyEnabled { get; init; } = true;

    public static string FilePath => Path.Combine(ConsolePaths.ConfigDirectory, FileName);

    /// <summary>主控台 OSD 总开关。</summary>
    public static bool ReadMasterEnabled()
    {
        try
        {
            var statePath = ConsolePaths.StateFilePath;
            if (!File.Exists(statePath)) return true;
            using var doc = JsonDocument.Parse(File.ReadAllText(statePath));
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return true;
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (!prop.Name.Equals("general", StringComparison.OrdinalIgnoreCase)) continue;
                if (prop.Value.ValueKind != JsonValueKind.Object) return true;
                foreach (var inner in prop.Value.EnumerateObject())
                {
                    if (!inner.Name.Equals("osdEnabled", StringComparison.OrdinalIgnoreCase)) continue;
                    return inner.Value.ValueKind != JsonValueKind.False;
                }
            }
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[LockKeyOsd] read master switch failed: " + ex.Message);
            return true;
        }
    }

    public static LockKeyOsdSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new LockKeyOsdSettings();
            using var doc = JsonDocument.Parse(File.ReadAllText(FilePath));
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return new LockKeyOsdSettings();
            bool enabled = true;
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (prop.Name.Equals("lockKeyEnabled", StringComparison.OrdinalIgnoreCase))
                    enabled = prop.Value.ValueKind != JsonValueKind.False;
            }
            return new LockKeyOsdSettings { LockKeyEnabled = enabled };
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[LockKeyOsd] load settings failed: " + ex.Message);
            return new LockKeyOsdSettings();
        }
    }

    public static void SetLockKeyEnabled(bool enabled)
    {
        try
        {
            Directory.CreateDirectory(ConsolePaths.ConfigDirectory);
            var payload = JsonSerializer.Serialize(new { lockKeyEnabled = enabled });
            File.WriteAllText(FilePath, payload);
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[LockKeyOsd] save settings failed: " + ex.Message);
        }
    }

    public bool EffectiveEnabled => LockKeyEnabled && ReadMasterEnabled();
}

/// <summary>
/// 锁键提示服务：低级键盘钩子只做观察，不拦截按键。
/// </summary>
internal static class LockKeyOsdService
{
    private static readonly string OsdLogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "MechrevoConsole", "logs", "lockkey-osd.log");

    internal static void OsdLog(string message)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(OsdLogPath)!);
            File.AppendAllText(OsdLogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + message + Environment.NewLine);
        }
        catch { }
    }

    private const int VkCapital = 0x14;
    private const int VkNumLock = 0x90;
    private const int VkScrollLock = 0x91;
    private const int StateDelayMs = 45;

    private static LockKeyOsdWindow? _window;
    private static LockKeyOsdHook? _hook;
    private static System.Windows.Forms.Timer? _delay;
    private static System.Windows.Forms.Timer? _watch;
    private static int _pendingVk;
    private static bool _enabled = true;
    private static bool _started;

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int nVirtKey);

    public static bool Enabled
    {
        get => _enabled;
        set
        {
            _enabled = value;
            if (_enabled) return;
            _delay?.Stop();
        }
    }

    public static void Start()
    {
        if (_started) return;
        _started = true;
        try
        {
            _enabled = LockKeyOsdSettings.Load().EffectiveEnabled;
            OsdLog("[start] enabled=" + _enabled);
            _window = new LockKeyOsdWindow();

            _delay = new System.Windows.Forms.Timer { Interval = StateDelayMs };
            _delay.Tick += (_, __) =>
            {
                _delay!.Stop();
                Emit(_pendingVk);
            };

            _hook = new LockKeyOsdHook(vk =>
            {
                _pendingVk = vk;
                if (_delay == null) return;
                _delay.Stop();
                _delay.Start();
            });
            _hook.Install();

            _watch = new System.Windows.Forms.Timer { Interval = 3000 };
            _watch.Tick += (_, __) => _enabled = LockKeyOsdSettings.Load().EffectiveEnabled;
            _watch.Start();

            OsdLog("[start] service started");
        }
        catch (Exception ex)
        {
            OsdLog("[start] failed: " + ex);
        }
    }

    public static void Stop()
    {
        try
        {
            _watch?.Stop();
            _watch?.Dispose();
            _watch = null;
            _delay?.Stop();
            _delay?.Dispose();
            _delay = null;
            _hook?.Dispose();
            _hook = null;
            _window?.Close();
            _window?.Dispose();
            _window = null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[LockKeyOsd] stop failed: " + ex.Message);
        }
        finally
        {
            _started = false;
        }
    }

    private static void Emit(int vk)
    {
        try
        {
            if (!_enabled) { OsdLog("[emit] skipped vk=" + vk + " disabled"); return; }
            if (vk != VkCapital && vk != VkNumLock && vk != VkScrollLock) return;
            bool on = (GetKeyState(vk) & 0x0001) != 0;
            OsdLog("[emit] vk=" + vk + " on=" + on);
            _window?.ShowState(TitleFor(vk), on);
            LockKeyOsdService.OsdLog("[emit] show title=" + TitleFor(vk) + " on=" + on + " win=" + (_window is not null));
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[LockKeyOsd] emit failed: " + ex.Message);
        }
    }

    private static string TitleFor(int vk) => vk switch
    {
        VkCapital => "大写锁定",
        VkNumLock => "数字键盘",
        VkScrollLock => "滚动锁定",
        _ => "锁键状态"
    };
}

/// <summary>
/// WH_KEYBOARD_LL 低级键盘钩子：仅监听锁定键按下，始终 CallNextHookEx 放行。
/// </summary>
internal sealed class LockKeyOsdHook : NativeWindow, IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_LOCKKEY_SINK = 0x8000 + 0x51;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct KbdLlHookStruct
    {
        public uint VkCode;
        public uint ScanCode;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    private readonly Action<int> _onKeyDown;
    private LowLevelKeyboardProc? _proc;
    private IntPtr _hook;

    public LockKeyOsdHook(Action<int> onKeyDown)
    {
        _onKeyDown = onKeyDown;
    }

    public void Install()
    {
        if (_hook != IntPtr.Zero) return;
        CreateHandle(new CreateParams { Caption = "Mechrevo.LockKeyOsd.Sink" });
        _proc = HookCallback;
        _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);
        LockKeyOsdService.OsdLog("[install] hwnd=" + Handle + " hook=" + _hook);
        if (_hook == IntPtr.Zero)
            LockKeyOsdService.OsdLog("[install] SetWindowsHookEx failed err=" + Marshal.GetLastWin32Error());
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
                {
                    var data = Marshal.PtrToStructure<KbdLlHookStruct>(lParam);
                    int vk = (int)data.VkCode;
                    if (vk == 0x14 || vk == 0x90 || vk == 0x91)
                        LockKeyOsdService.OsdLog("[hook] hit vk=" + vk);
                        PostMessage(Handle, WM_LOCKKEY_SINK, (IntPtr)vk, IntPtr.Zero);
                }
            }
        }
        catch (Exception ex)
        {
            LockKeyOsdService.OsdLog("[hook] callback failed: " + ex.Message);
        }
        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_LOCKKEY_SINK)
        {
            _onKeyDown(m.WParam.ToInt32());
            return;
        }
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
        if (Handle != IntPtr.Zero) DestroyHandle();
        _proc = null;
    }
}

/// <summary>
/// 无焦点轻量 OSD：墨黑底、金线描边、"玄"字印章，1.2 秒后淡出。
/// </summary>
internal sealed class LockKeyOsdWindow : Form
{
    private const int BaseWidth = 322;
    private const int BaseHeight = 76;
    private const int HoldMs = 1200;
    private const int FadeStepMs = 16;
    private const double FadeStep = 0.085;

    private static readonly Color InkBackground = Color.FromArgb(16, 15, 14);
    private static readonly Color InkBackgroundSoft = Color.FromArgb(244, 20, 19, 17);
    private static readonly Color GoldLine = Color.FromArgb(214, 198, 160, 96);
    private static readonly Color GoldSoft = Color.FromArgb(120, 198, 160, 96);
    private static readonly Color GoldText = Color.FromArgb(238, 226, 196);
    private static readonly Color DimText = Color.FromArgb(198, 178, 160, 138);

    private string _title = string.Empty;
    private bool _isOn = true;
    private float _scale = 1f;
    private System.Windows.Forms.Timer? _hold;
    private System.Windows.Forms.Timer? _fade;

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    private const uint SwpNoActivate = 0x0010;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoSize = 0x0001;
    private static readonly IntPtr HwndTopmost = new(-1);

    public LockKeyOsdWindow()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        BackColor = InkBackground;
        Text = "Mechrevo.LockKeyOsd";
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        ApplyScale();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
            cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
            return cp;
        }
    }

    private void ApplyScale()
    {
        int dpi = Math.Max(96, DeviceDpi);
        _scale = dpi / 96f;
        int w = (int)Math.Round(BaseWidth * _scale);
        int h = (int)Math.Round(BaseHeight * _scale);
        if (Width != w || Height != h) ClientSize = new Size(w, h);
        using var path = BuildPath(new Rectangle(0, 0, w, h), (int)Math.Round(18 * _scale));
        Region = new Region(path);
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        ApplyScale();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyScale();
    }

    public void ShowState(string title, bool isOn)
    {
        try
        {
            _title = title;
            _isOn = isOn;
            StopTimers();
            ApplyScale();
            PositionOnScreen();
            Opacity = 1d;
            Invalidate();
            if (!Visible) Show();
            SetWindowPos(Handle, HwndTopmost, 0, 0, 0, 0, SwpNoActivate | SwpNoZOrder | SwpNoMove | SwpNoSize);
            Invalidate();

            _hold = new System.Windows.Forms.Timer { Interval = HoldMs };
            _hold.Tick += (_, __) =>
            {
                _hold!.Stop();
                _hold.Dispose();
                _hold = null;
                StartFade();
            };
            _hold.Start();
        }
        catch (Exception ex)
        {
            LockKeyOsdService.OsdLog("[show] failed: " + ex.Message);
        }
    }

    private void StartFade()
    {
        if (_fade != null) return;
        _fade = new System.Windows.Forms.Timer { Interval = FadeStepMs };
        _fade.Tick += (_, __) =>
        {
            double next = Opacity - FadeStep;
            if (next <= 0.02)
            {
                _fade!.Stop();
                _fade.Dispose();
                _fade = null;
                Opacity = 0d;
                Hide();
                return;
            }
            Opacity = next;
        };
        _fade.Start();
    }

    private void StopTimers()
    {
        if (_hold != null)
        {
            _hold.Stop();
            _hold.Dispose();
            _hold = null;
        }
        if (_fade != null)
        {
            _fade.Stop();
            _fade.Dispose();
            _fade = null;
        }
    }

    private void PositionOnScreen()
    {
        var screen = Screen.FromPoint(Cursor.Position) ?? Screen.PrimaryScreen;
        var wa = screen?.WorkingArea ?? SystemInformation.WorkingArea;
        int x = wa.Left + (wa.Width - Width) / 2;
        int y = wa.Top + (int)Math.Round(wa.Height * 0.80) - Height / 2;
        if (y + Height > wa.Bottom) y = wa.Bottom - Height - (int)Math.Round(24 * _scale);
        if (y < wa.Top) y = wa.Top;
        Location = new Point(x, y);
    }

    private static GraphicsPath BuildPath(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        int d = Math.Max(2, radius * 2);
        var arc = new Rectangle(rect.X, rect.Y, d, d);
        path.AddArc(arc, 180, 90);
        arc.X = rect.Right - d - 1;
        path.AddArc(arc, 270, 90);
        arc.Y = rect.Bottom - d - 1;
        path.AddArc(arc, 0, 90);
        arc.X = rect.X;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var bounds = new Rectangle(0, 0, Width, Height);
        using (var path = BuildPath(bounds, (int)Math.Round(18 * _scale)))
        {
            Region = new Region(path);
            using var bg = new LinearGradientBrush(bounds, InkBackgroundSoft, InkBackground, 90f);
            g.FillPath(bg, path);
            using var pen = new Pen(GoldLine, Math.Max(1f, 1.5f * _scale));
            g.DrawPath(pen, path);
            using var inner = new Pen(GoldSoft, Math.Max(1f, 0.8f * _scale));
            var innerRect = Rectangle.Inflate(bounds, -(int)Math.Round(4 * _scale), -(int)Math.Round(4 * _scale));
            using var innerPath = BuildPath(innerRect, (int)Math.Round(15 * _scale));
            g.DrawPath(inner, innerPath);
        }

        // 左侧"玄"字印章
        int seal = (int)Math.Round(40 * _scale);
        var sealRect = new Rectangle((int)Math.Round(20 * _scale), (Height - seal) / 2, seal, seal);
        using (var sealPen = new Pen(GoldLine, Math.Max(1f, 1.3f * _scale)))
        {
            using var sealPath = BuildPath(sealRect, (int)Math.Round(8 * _scale));
            g.DrawPath(sealPen, sealPath);
        }
        using (var sealFont = new Font("Microsoft YaHei UI", 15f * _scale, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var sealBrush = new SolidBrush(GoldText))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("玄", sealFont, sealBrush, sealRect, sf);
        }

        // 标题
        int textLeft = sealRect.Right + (int)Math.Round(18 * _scale);
        var titleRect = new Rectangle(textLeft, (int)Math.Round(14 * _scale), Width - textLeft - (int)Math.Round(18 * _scale), (int)Math.Round(26 * _scale));
        using (var titleFont = new Font("Microsoft YaHei UI", 15.5f * _scale, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var titleBrush = new SolidBrush(GoldText))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
            g.DrawString(_title, titleFont, titleBrush, titleRect, sf);
        }

        // 状态
        var stateRect = new Rectangle(textLeft, (int)Math.Round(42 * _scale), Width - textLeft - (int)Math.Round(18 * _scale), (int)Math.Round(22 * _scale));
        using (var stateFont = new Font("Microsoft YaHei UI", 12.5f * _scale, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var stateBrush = new SolidBrush(_isOn ? GoldText : DimText))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
            g.DrawString(_isOn ? "已开启" : "已关闭", stateFont, stateBrush, stateRect, sf);
        }

        // 金色分隔点缀
        using (var dot = new SolidBrush(GoldLine))
        {
            int cy = (int)Math.Round(53 * _scale);
            g.FillEllipse(dot, Width - (int)Math.Round(30 * _scale), cy - (int)Math.Round(2 * _scale), (int)Math.Round(4 * _scale), (int)Math.Round(4 * _scale));
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) StopTimers();
        base.Dispose(disposing);
    }
}
