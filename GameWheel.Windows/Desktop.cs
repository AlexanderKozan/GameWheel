using System.Runtime.InteropServices;

namespace GameWheel.Windows;

public readonly record struct Target(nint Handle, uint Process, uint Thread)
{
    public bool IsForeground => Handle != 0 && Desktop.Capture() == this;
}

public static class Desktop
{
    public const int HotkeyMessage = 0x0312;
    public const int HotkeyId = 1;

    public static bool Register(nint window, ushort key) =>
        RegisterHotKey(window, HotkeyId, 0x4000, key); // MOD_NOREPEAT

    public static void Unregister(nint window) => UnregisterHotKey(window, HotkeyId);

    public static Target Capture()
    {
        var window = GetForegroundWindow();
        var thread = GetWindowThreadProcessId(window, out var process);
        return thread == 0 || process == 0 ? default : new(window, process, thread);
    }

    public static bool Center(Target target, nint panel)
    {
        if (!target.IsForeground || !GetWindowRect(target.Handle, out var bounds) ||
            !GetWindowRect(panel, out var size)) return false;

        int x = bounds.Left + (bounds.Width - size.Width) / 2;
        int y = bounds.Top + (bounds.Height - size.Height) / 2;
        return SetWindowPos(panel, 0, x, y, 0, 0, 0x0015); // NOSIZE | NOZORDER | NOACTIVATE
    }

    public static bool SendTap(Target target, ushort key)
    {
        if (!ReleasePending() || !target.IsForeground) return false;
        SetForegroundWindow(target.Handle);
        Input[] pair = [new(key, false), new(key, true)];
        // Avoid converting an ordinary tap into a shortcut.
        foreach (int modifier in new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C, (int)key })
            if (GetAsyncKeyState(modifier) < 0) return false;

        if (!target.IsForeground) return false;
        uint sent = SendInput(2, pair, Marshal.SizeOf<Input>());
        if (sent == 1)
        {
            pendingRelease = key;
            ReleasePending();
        }
        return sent == 2;
    }

    // Called synchronously on the UI thread, including on cancellation and exit.
    private static ushort pendingRelease;

    public static bool ReleasePending()
    {
        if (pendingRelease == 0) return true;
        if (SendInput(1, [new(pendingRelease, true)], Marshal.SizeOf<Input>()) != 1)
            return false;
        pendingRelease = 0;
        return true;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
        public readonly int Width => Right - Left;
        public readonly int Height => Bottom - Top;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input(ushort key, bool up)
    {
        public uint Type = 1;
        public InputData Data = new() { Key = key, Flags = up ? 2u : 0u };
    }

    // INPUT's union must also accommodate MOUSEINPUT on both x86 and x64.
    [StructLayout(LayoutKind.Explicit)]
    private struct InputData
    {
        [FieldOffset(0)] public ushort Key;
        [FieldOffset(4)] public uint Flags;
        [FieldOffset(0)] public MouseInput Mouse;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int X, Y;
        public uint Data, Flags, Time;
        public nuint Extra;
    }

    [DllImport("user32")] private static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);
    [DllImport("user32")] private static extern bool UnregisterHotKey(nint hwnd, int id);
    [DllImport("user32")] private static extern nint GetForegroundWindow();
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint process);
    [DllImport("user32")] private static extern bool SetForegroundWindow(nint hwnd);
    [DllImport("user32")] private static extern bool GetWindowRect(nint hwnd, out Rect rect);
    [DllImport("user32")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int w, int h, uint flags);
    [DllImport("user32")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] private static extern uint SendInput(uint count, Input[] inputs, int size);
}

