using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ForceTerminate;

internal static class Program
{
    const int WH_KEYBOARD_LL = 13;
    const int WM_KEYDOWN = 0x0100, WM_KEYUP = 0x0101, WM_SYSKEYDOWN = 0x0104, WM_SYSKEYUP = 0x0105;
    const int VK_F4 = 0x73, VK_MENU = 0x12 /*Alt*/, VK_CONTROL = 0x11;

    static IntPtr _hookId;
    static bool _f4WasDown;
    static readonly LowLevelHookProc _hookProc = HookProc; // keep delegate alive for the native hook

    [STAThread]
    static void Main()
    {
        _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _hookProc, GetModuleHandle(null), 0);
        if (_hookId == IntPtr.Zero)
        {
            MessageBox.Show("Failed to install keyboard hook. Try restarting ForceTerminate.",
                "ForceTerminate");
            return;
        }

        EnsureAutoStart();

        using var icon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Alt+F4 force-terminates the active app",
            Visible = true,
            ContextMenuStrip = new ContextMenuStrip(),
        };
        icon.ContextMenuStrip.Items.Add("Exit", null, (_, _) => Application.Exit());

        Application.Run();
        UnhookWindowsHookEx(_hookId);
    }

    delegate IntPtr LowLevelHookProc(int code, IntPtr wParam, IntPtr lParam);

    static IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code == 0)
        {
            int msg = wParam.ToInt32();
            if (Marshal.ReadInt32(lParam) == VK_F4) // KBDLLHOOKSTRUCT.vkCode is the first field
            {
                if (msg == WM_KEYUP || msg == WM_SYSKEYUP)
                {
                    _f4WasDown = false;
                }
                else if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
                {
                    bool first = !_f4WasDown; // ignore auto-repeat: holding Alt+F4 must not cascade-kill
                    _f4WasDown = true;
                    if (first && Pressed(VK_MENU) && !Pressed(VK_CONTROL) && KillForeground())
                        return 1; // swallow: the app must not see a close it can block
                }
            }
        }
        return CallNextHookEx(_hookId, code, wParam, lParam);
    }

    static void EnsureAutoStart()
    {
        // rewrite on every run so the path stays current if the folder moves
        var exe = Environment.ProcessPath;
        if (exe == null) return;
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        key.SetValue("ForceTerminate", $"\"{exe}\"");
    }

    static bool Pressed(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    static bool KillForeground()
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero || GetWindowThreadProcessId(hwnd, out uint pid) == 0)
            return false;

        try
        {
            using var p = Process.GetProcessById((int)pid);
            // shortcut: killing explorer.exe takes the taskbar with it; let it close normally instead
            if (p.ProcessName.Equals("explorer", StringComparison.OrdinalIgnoreCase))
                return false;
            p.Kill(entireProcessTree: true);
            return true;
        }
        catch (InvalidOperationException) { return true; } // process already gone
        catch { return false; }                            // access denied etc: let Alt+F4 pass through
    }

    [DllImport("user32.dll")]
    static extern IntPtr SetWindowsHookEx(int idHook, LowLevelHookProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll")]
    static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    static extern IntPtr CallNextHookEx(IntPtr hhk, int code, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("kernel32.dll")]
    static extern IntPtr GetModuleHandle(string? lpModuleName);
}
