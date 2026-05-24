using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GameCompanion.UI;

public sealed class HotkeyManager : IDisposable
{
    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private const uint MOD_CTRL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint VK_G = 0x47;
    private const int HOTKEY_ID = 1;

    private readonly MessageWindow _window;
    public event Action? HotkeyPressed;

    public HotkeyManager()
    {
        _window = new MessageWindow(this);
    }

    public void Register()
    {
        RegisterHotKey(_window.Handle, HOTKEY_ID, MOD_CTRL | MOD_SHIFT, VK_G);
    }

    public void Dispose()
    {
        UnregisterHotKey(_window.Handle, HOTKEY_ID);
        _window.Dispose();
    }

    internal void OnHotkey()
    {
        HotkeyPressed?.Invoke();
    }

    private class MessageWindow : NativeWindow, IDisposable
    {
        private readonly HotkeyManager _manager;
        private const int WM_HOTKEY = 0x0312;

        public MessageWindow(HotkeyManager manager)
        {
            _manager = manager;
            CreateHandle(new CreateParams());
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
                _manager.OnHotkey();
            base.WndProc(ref m);
        }

        public void Dispose() => DestroyHandle();
    }
}
