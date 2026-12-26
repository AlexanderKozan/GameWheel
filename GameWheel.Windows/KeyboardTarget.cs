using System.Runtime.InteropServices;
using GameWheel.Core;

namespace GameWheel.Windows;

// Each instance is tied to one captured HWND, process and thread. WinEvents
// are delivered out of process on the registering UI thread. Remember even
// a temporary switch away between timer checks.
public sealed class KeyboardTarget : IInputTarget, IDisposable
{
    private readonly Target target;
    private readonly WinEventCallback callback;
    private nint hook;
    private bool switched;
    private const uint EventSystemForeground = 3;

    public KeyboardTarget(Target target, Diagnostics log)
    {
        this.target = target;
        callback = OnForeground;
        hook = SetWinEventHook(EventSystemForeground, EventSystemForeground, 0, callback, 0, 0, 0);
        if (hook == 0) log.Record(PanelEvent.WatchUnavailable);
    }

    private void OnForeground(nint registration, uint eventType, nint hwnd, int objectId,
        int childId, uint threadId, uint time)
    {
        if (hwnd != target.Handle) switched = true;
    }

    public bool IsForeground => !switched && target.IsForeground;

    public bool IsHeld(ushort key) =>
        GetAsyncKeyState(key) < 0 || GetAsyncKeyState(0x10) < 0 || GetAsyncKeyState(0x11) < 0 ||
        GetAsyncKeyState(0x12) < 0 || GetAsyncKeyState(0x5B) < 0 || GetAsyncKeyState(0x5C) < 0;

    public ushort MapScanCode(ushort key)
    {
        var layout = GetKeyboardLayout(target.Thread);
        if (layout == 0) return 0;
        var scan = MapVirtualKeyExW(key, 4, layout); // MAPVK_VK_TO_VSC_EX
        return scan is > 0 and <= 0xFF or >= 0xE001 and <= 0xE0FF ? (ushort)scan : (ushort)0;
    }

    public uint Send(KeyStroke key, KeyAction action)
    {
        Input[] inputs = action switch
        {
            KeyAction.Pair => [new(key, false), new(key, true)],
            KeyAction.Down => [new(key, false)],
            KeyAction.Up => [new(key, true)],
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
        if (action != KeyAction.Up && !IsForeground) return 0;
        return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>());
    }

    public void Dispose()
    {
        if (hook != 0)
        {
            UnhookWinEvent(hook);
            hook = 0;
        }
        GC.KeepAlive(callback);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input(KeyStroke key, bool up)
    {
        public uint Type = 1;
        public InputData Data = new()
        {
            Key = key.ScanCode == 0 ? key.VirtualKey : (ushort)0,
            Scan = (ushort)(key.ScanCode & 0xff),
            Flags = (up ? 2u : 0u) | (key.ScanCode == 0 ? 0u : 8u) | (key.ScanCode > 0xff ? 1u : 0u)
        };
    }

    // The native INPUT union must accommodate MOUSEINPUT on x86 and x64.
    [StructLayout(LayoutKind.Explicit)]
    private struct InputData
    {
        [FieldOffset(0)] public ushort Key;
        [FieldOffset(2)] public ushort Scan;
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

    private delegate void WinEventCallback(nint hook, uint eventType, nint window, int objectId, int childId, uint thread, uint time);
    [DllImport("user32")] private static extern nint SetWinEventHook(uint min, uint max, nint module, WinEventCallback callback, uint process, uint thread, uint flags);
    [DllImport("user32")] private static extern bool UnhookWinEvent(nint hook);
    [DllImport("user32")] private static extern nint GetKeyboardLayout(uint thread);
    [DllImport("user32", ExactSpelling = true)] private static extern uint MapVirtualKeyExW(uint key, uint type, nint layout);
    [DllImport("user32")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] private static extern uint SendInput(uint count, Input[] inputs, int size);
}
